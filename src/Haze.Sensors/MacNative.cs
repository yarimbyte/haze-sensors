#if !WINDOWS
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace Haze.Sensors;

/// <summary>The macOS system calls behind <see cref="MacSensors"/>. All of them read; none changes a setting.</summary>
[SupportedOSPlatform("macos")]
internal static class MacNative
{
    private const string LibSystem = "/usr/lib/libSystem.dylib";
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string IOKit = "/System/Library/Frameworks/IOKit.framework/IOKit";
    private const uint Utf8 = 0x08000100;
    private const int Int64Number = 4;

    private static readonly uint Host = mach_host_self();
    private static readonly uint Task =
        (uint)Marshal.ReadInt32(NativeLibrary.GetExport(NativeLibrary.Load(LibSystem), "mach_task_self_"));

    [DllImport(LibSystem)] private static extern uint mach_host_self();
    [DllImport(LibSystem)] private static extern int host_processor_info(uint host, int flavor, out uint cpus, out IntPtr info, out uint count);
    [DllImport(LibSystem)] private static extern int host_statistics64(uint host, int flavor, byte[] info, ref uint count);
    [DllImport(LibSystem)] private static extern int vm_deallocate(uint task, IntPtr address, nuint size);
    [DllImport(LibSystem)] private static extern int sysctlbyname(string name, byte[]? value, ref nuint size, IntPtr newValue, nuint newSize);

    [DllImport(CoreFoundation)] private static extern IntPtr CFStringCreateWithCString(IntPtr allocator, string text, uint encoding);
    [DllImport(CoreFoundation)] private static extern byte CFStringGetCString(IntPtr text, byte[] buffer, nint size, uint encoding);
    [DllImport(CoreFoundation)] private static extern IntPtr CFNumberCreate(IntPtr allocator, nint type, in long value);
    [DllImport(CoreFoundation)] private static extern byte CFNumberGetValue(IntPtr number, nint type, out long value);
    [DllImport(CoreFoundation)] private static extern IntPtr CFDictionaryCreateMutable(IntPtr allocator, nint capacity, IntPtr keys, IntPtr values);
    [DllImport(CoreFoundation)] private static extern void CFDictionarySetValue(IntPtr dictionary, IntPtr key, IntPtr value);
    [DllImport(CoreFoundation)] private static extern IntPtr CFDictionaryGetValue(IntPtr dictionary, IntPtr key);
    [DllImport(CoreFoundation)] private static extern nint CFArrayGetCount(IntPtr array);
    [DllImport(CoreFoundation)] private static extern IntPtr CFArrayGetValueAtIndex(IntPtr array, nint index);
    [DllImport(CoreFoundation)] private static extern void CFRelease(IntPtr value);

    [DllImport(IOKit)] private static extern IntPtr IOServiceMatching(string name);
    [DllImport(IOKit)] private static extern uint IOServiceGetMatchingService(uint port, IntPtr matching);
    [DllImport(IOKit)] private static extern int IOServiceGetMatchingServices(uint port, IntPtr matching, out uint iterator);
    [DllImport(IOKit)] private static extern uint IOIteratorNext(uint iterator);
    [DllImport(IOKit)] private static extern int IOObjectRelease(uint value);
    [DllImport(IOKit)] private static extern int IORegistryEntryGetParentEntry(uint entry, string plane, out uint parent);
    [DllImport(IOKit)] private static extern IntPtr IORegistryEntryCreateCFProperty(uint entry, IntPtr key, IntPtr allocator, uint options);
    [DllImport(IOKit)] private static extern int IOServiceOpen(uint service, uint task, uint type, out uint connection);
    [DllImport(IOKit)] private static extern int IOServiceClose(uint connection);
    [DllImport(IOKit)] private static extern int IOConnectCallStructMethod(uint connection, uint selector, byte[] input, nuint inputSize, byte[] output, ref nuint outputSize);

    // Apple does not document these. A macOS update may remove them, so callers expect EntryPointNotFoundException.
    [DllImport(IOKit)] private static extern IntPtr IOHIDEventSystemClientCreate(IntPtr allocator);
    [DllImport(IOKit)] private static extern void IOHIDEventSystemClientSetMatching(IntPtr client, IntPtr matching);
    [DllImport(IOKit)] private static extern IntPtr IOHIDEventSystemClientCopyServices(IntPtr client);
    [DllImport(IOKit)] private static extern IntPtr IOHIDServiceClientCopyProperty(IntPtr service, IntPtr key);
    [DllImport(IOKit)] private static extern IntPtr IOHIDServiceClientCopyEvent(IntPtr service, long type, int options, long timestamp);
    [DllImport(IOKit)] private static extern double IOHIDEventGetFloatValue(IntPtr value, int field);

    /// <summary>User, system, idle and nice ticks of every logical processor, four numbers each.</summary>
    public static uint[]? CpuTicks()
    {
        const int cpuLoadInfo = 2;
        if (host_processor_info(Host, cpuLoadInfo, out _, out IntPtr info, out uint count) != 0) return null;
        var ticks = new int[count];
        Marshal.Copy(info, ticks, 0, ticks.Length);
        // The kernel maps a new block into this process on every call.
        _ = vm_deallocate(Task, info, count * sizeof(int));
        return Array.ConvertAll(ticks, tick => unchecked((uint)tick));
    }

    /// <summary>Bytes in use as Activity Monitor counts them: app memory, wired memory and the compressor.</summary>
    public static long? MemoryUsed()
    {
        const int vmInfo64 = 4;
        // The offsets below are those of vm_statistics64, counted in memory pages.
        var info = new byte[152];
        uint count = (uint)info.Length / sizeof(int);
        if (host_statistics64(Host, vmInfo64, info, ref count) != 0) return null;
        long wired = BitConverter.ToUInt32(info, 12), purgeable = BitConverter.ToUInt32(info, 88);
        long compressor = BitConverter.ToUInt32(info, 128), anonymous = BitConverter.ToUInt32(info, 140);
        return (anonymous - purgeable + wired + compressor) * Environment.SystemPageSize;
    }

    public static long? SystemNumber(string name)
    {
        var value = new byte[8];
        nuint size = (nuint)value.Length;
        // A 4 byte value fills the low half; the rest stays zero.
        return sysctlbyname(name, value, ref size, IntPtr.Zero, 0) == 0 ? BitConverter.ToInt64(value) : null;
    }

    public static string? SystemText(string name)
    {
        nuint size = 0;
        if (sysctlbyname(name, null, ref size, IntPtr.Zero, 0) != 0 || size == 0) return null;
        var value = new byte[size];
        return sysctlbyname(name, value, ref size, IntPtr.Zero, 0) == 0 ? Encoding.UTF8.GetString(value).TrimEnd('\0') : null;
    }

    /// <summary>GPU load in percent and the memory it holds in bytes.</summary>
    public static (long? Load, long? Memory) Gpu()
    {
        foreach (uint service in Services("IOAccelerator"))
        {
            var numbers = Numbers(service, "PerformanceStatistics", "Device Utilization %", "In use system memory");
            if (numbers[0] != null) return (numbers[0], numbers[1]);
        }
        return (null, null);
    }

    /// <summary>The internal disk: its model and the bytes read and written since the Mac started.</summary>
    public static (string? Model, long? Read, long? Written) InternalDisk()
    {
        foreach (uint driver in Services("IOBlockStorageDriver"))
        {
            if (IORegistryEntryGetParentEntry(driver, "IOService", out uint device) != 0) continue;
            try
            {
                // Disk images and external disks have a driver of this class too.
                if (Text(device, "Protocol Characteristics", "Physical Interconnect Location") != "Internal") continue;
                var bytes = Numbers(driver, "Statistics", "Bytes (Read)", "Bytes (Write)");
                // The same dictionary holds the serial number, which is never read.
                return (Text(device, "Device Characteristics", "Product Name")?.Trim(), bytes[0], bytes[1]);
            }
            finally { _ = IOObjectRelease(device); }
        }
        return (null, null, null);
    }

    private static IEnumerable<uint> Services(string className)
    {
        // IOServiceGetMatchingServices releases the matching dictionary itself.
        if (IOServiceGetMatchingServices(0, IOServiceMatching(className), out uint iterator) != 0) yield break;
        try
        {
            while (IOIteratorNext(iterator) is var service and not 0)
            {
                try { yield return service; }
                finally { _ = IOObjectRelease(service); }
            }
        }
        finally { _ = IOObjectRelease(iterator); }
    }

    private static long?[] Numbers(uint entry, string dictionary, params string[] names) =>
        InDictionary(entry, dictionary, values => names.Select(name =>
        {
            IntPtr number = Lookup(values, name);
            return number != 0 && CFNumberGetValue(number, Int64Number, out long value) != 0 ? value : (long?)null;
        }).ToArray()) ?? new long?[names.Length];

    private static string? Text(uint entry, string dictionary, string name) =>
        InDictionary(entry, dictionary, values =>
        {
            IntPtr text = Lookup(values, name);
            return text == 0 ? null : Text(text);
        });

    private static T? InDictionary<T>(uint entry, string name, Func<IntPtr, T?> read) where T : class
    {
        IntPtr key = String(name);
        IntPtr values = IORegistryEntryCreateCFProperty(entry, key, IntPtr.Zero, 0);
        CFRelease(key);
        if (values == 0) return null;
        try { return read(values); }
        finally { CFRelease(values); }
    }

    private static IntPtr Lookup(IntPtr dictionary, string name)
    {
        IntPtr key = String(name);
        try { return CFDictionaryGetValue(dictionary, key); }
        finally { CFRelease(key); }
    }

    private static IntPtr String(string text) => CFStringCreateWithCString(IntPtr.Zero, text, Utf8);

    private static string? Text(IntPtr text)
    {
        var buffer = new byte[256];
        return CFStringGetCString(text, buffer, buffer.Length, Utf8) == 0
            ? null : Encoding.UTF8.GetString(buffer, 0, Array.IndexOf(buffer, (byte)0));
    }

    /// <summary>The temperature sensors of the chip and the SSD. Apple silicon only.</summary>
    public sealed class Thermometers : IDisposable
    {
        private const int TemperatureEvent = 15;
        private readonly IntPtr client;
        private readonly IntPtr services;
        private readonly List<(string Name, IntPtr Service)> sensors = [];

        public Thermometers()
        {
            client = IOHIDEventSystemClientCreate(IntPtr.Zero);
            if (client == 0) return;
            IntPtr cf = NativeLibrary.Load(CoreFoundation);
            IntPtr matching = CFDictionaryCreateMutable(IntPtr.Zero, 0,
                NativeLibrary.GetExport(cf, "kCFTypeDictionaryKeyCallBacks"),
                NativeLibrary.GetExport(cf, "kCFTypeDictionaryValueCallBacks"));
            // Apple's own usage page, and the usage of a temperature sensor on it.
            foreach (var (name, number) in new[] { ("PrimaryUsagePage", 0xff00L), ("PrimaryUsage", 5L) })
            {
                IntPtr key = String(name), value = CFNumberCreate(IntPtr.Zero, Int64Number, number);
                CFDictionarySetValue(matching, key, value);
                CFRelease(key);
                CFRelease(value);
            }
            IOHIDEventSystemClientSetMatching(client, matching);
            CFRelease(matching);
            services = IOHIDEventSystemClientCopyServices(client);
            if (services == 0) return;
            IntPtr product = String("Product");
            for (nint i = 0; i < CFArrayGetCount(services); i++)
            {
                IntPtr service = CFArrayGetValueAtIndex(services, i);
                IntPtr name = IOHIDServiceClientCopyProperty(service, product);
                if (name == 0) continue;
                if (Text(name) is { Length: > 0 } text) sensors.Add((text, service));
                CFRelease(name);
            }
            CFRelease(product);
        }

        /// <summary>The value of each sensor as macOS gives it; null when it gave none.</summary>
        public IEnumerable<(string Name, double? Value)> Read()
        {
            foreach (var (name, service) in sensors)
            {
                IntPtr reading = IOHIDServiceClientCopyEvent(service, TemperatureEvent, 0, 0);
                if (reading == 0)
                {
                    yield return (name, null);
                    continue;
                }
                double value = IOHIDEventGetFloatValue(reading, TemperatureEvent << 16);
                CFRelease(reading);
                yield return (name, value);
            }
        }

        public void Dispose()
        {
            sensors.Clear();
            if (services != 0) CFRelease(services);
            if (client != 0) CFRelease(client);
        }
    }

    /// <summary>Fan speeds from the System Management Controller.</summary>
    public sealed class Fans : IDisposable
    {
        // Offsets in SMCKeyData, the 80 byte block that both directions of the call use.
        private const int Size = 80, DataSize = 28, DataType = 32, Result = 40, Command = 42, Data = 48;
        private const byte ReadValue = 5, ReadInfo = 9;
        private const uint FloatType = 0x666c7420; // "flt "
        private readonly uint connection;

        public Fans()
        {
            uint service = IOServiceGetMatchingService(0, IOServiceMatching("AppleSMC"));
            if (service == 0) return;
            if (IOServiceOpen(service, Task, 0, out connection) != 0) connection = 0;
            _ = IOObjectRelease(service);
        }

        /// <summary>Revolutions per minute of each fan; empty on a Mac without fans.</summary>
        public double?[] Read()
        {
            if (connection == 0 || Value("FNum") is not { } number) return [];
            return Enumerable.Range(0, number.Bytes[0]).Select(fan =>
                Value($"F{fan}Ac") is { Type: FloatType } speed ? BitConverter.ToSingle(speed.Bytes) : (double?)null).ToArray();
        }

        private (uint Type, byte[] Bytes)? Value(string key)
        {
            var request = new byte[Size];
            // The key is four characters in one number, so its bytes are reversed in memory.
            for (int i = 0; i < 4; i++) request[i] = (byte)key[3 - i];
            request[Command] = ReadInfo;
            if (Call(request) is not { } info) return null;
            Array.Copy(info, DataSize, request, DataSize, sizeof(uint));
            request[Command] = ReadValue;
            return Call(request) is { } answer ? (BitConverter.ToUInt32(info, DataType), answer[Data..]) : null;
        }

        private byte[]? Call(byte[] request)
        {
            const uint handleEvent = 2;
            var answer = new byte[Size];
            nuint size = Size;
            int error = IOConnectCallStructMethod(connection, handleEvent, request, Size, answer, ref size);
            return error == 0 && answer[Result] == 0 ? answer : null;
        }

        public void Dispose()
        {
            if (connection != 0) _ = IOServiceClose(connection);
        }
    }
}
#endif
