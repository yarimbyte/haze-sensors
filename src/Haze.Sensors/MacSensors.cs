#if !WINDOWS
using System.Diagnostics;
using System.Runtime.Versioning;

namespace Haze.Sensors;

/// <summary>Reads a Mac with Apple silicon, without administrator rights.</summary>
/// <remarks>Load and disk rates are averages since the previous <see cref="Read"/>. A call that follows within 250 ms
/// waits, because an average over a shorter time says little.</remarks>
[SupportedOSPlatform("macos")]
public sealed class MacSensors : ISensorSource
{
    private static readonly TimeSpan Shortest = TimeSpan.FromMilliseconds(250);
    private static readonly char[] Digits = "0123456789".ToCharArray();
    private readonly object gate = new();
    private readonly string chip = MacNative.SystemText("machdep.cpu.brand_string") ?? "Apple";
    private readonly long? memory = MacNative.SystemNumber("hw.memsize");
    private readonly MacNative.Thermometers? thermometers;
    private readonly MacNative.Fans fans = new();
    private uint[]? ticks = MacNative.CpuTicks();
    private (string? Model, long? Read, long? Written) disk = MacNative.InternalDisk();
    private long measured = Stopwatch.GetTimestamp();
    private bool disposed;

    public MacSensors()
    {
        try { thermometers = new MacNative.Thermometers(); }
        catch (EntryPointNotFoundException)
        {
            // This macOS no longer has the undocumented calls. Everything but temperature still works.
        }
    }

    public Snapshot Read()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            var wait = Shortest - Stopwatch.GetElapsedTime(measured);
            if (wait > TimeSpan.Zero) Thread.Sleep(wait);

            // macOS lists the sensors in a different order each time the app starts.
            // "tcal" is a calibration value: it stays the same however warm the chip gets.
            var temperatures = (thermometers?.Read() ?? [])
                .Where(t => !t.Name.EndsWith("tcal", StringComparison.Ordinal))
                .OrderBy(t => t.Name.TrimEnd(Digits), StringComparer.Ordinal).ThenBy(t => t.Name.Length)
                .ThenBy(t => t.Name, StringComparer.Ordinal)
                .Select(t => new Reading(t.Name, "Temperature", Celsius(t.Value), "°C"))
                .ToLookup(t => Place(t.Name));
            var devices = new List<Device>
            {
                Cpu(temperatures["Cpu"].ToArray()), Gpu(), Memory(), Disk(temperatures["Storage"])
            };
            if (temperatures["Battery"].ToArray() is { Length: > 0 } battery)
                devices.Add(new Device("Mac", "Battery", battery, false));
            var speeds = fans.Read();
            if (speeds.Length > 0)
                devices.Add(new Device("Mac", "Fan",
                    speeds.Select((speed, i) => new Reading($"Fan {i + 1}", "Fan", speed, "RPM")).ToArray(), false));
            return new Snapshot(DateTimeOffset.UtcNow, devices);
        }
    }

    private Device Cpu(Reading[] temperatures)
    {
        var now = MacNative.CpuTicks();
        var loads = Loads(ticks, now);
        ticks = now;
        // Which sensor sits on which core is not documented, so the hottest one stands for the whole chip.
        double? hottest = temperatures.Where(t => t.Name.Contains("tdie", StringComparison.Ordinal)).Max(t => t.Value);
        return new Device(chip, "Cpu",
        [
            new Reading("CPU Total", "Load", loads.Length > 0 ? loads.Average() : null, "%"),
            new Reading("SoC Max", "Temperature", hottest, "°C"),
            .. loads.Select((load, i) => new Reading($"CPU Core #{i + 1}", "Load", load, "%")),
            .. temperatures
        ], loads.Length == 0);
    }

    private Device Gpu()
    {
        var (load, used) = MacNative.Gpu();
        return new Device(chip, "GpuApple",
        [
            new Reading("GPU Core", "Load", load, "%"),
            new Reading("GPU Memory Used", "SmallData", used / 1048576d, "MiB")
        ], load == null);
    }

    private Device Memory()
    {
        long? used = MacNative.MemoryUsed();
        const double gib = 1073741824;
        return new Device("Total Memory", "Memory",
        [
            new Reading("Memory", "Load", 100d * used / memory, "%"),
            new Reading("Memory Used", "Data", used / gib, "GiB"),
            new Reading("Memory Available", "Data", (memory - used) / gib, "GiB")
        ], used == null);
    }

    private Device Disk(IEnumerable<Reading> temperatures)
    {
        var before = disk;
        double seconds = Stopwatch.GetElapsedTime(measured).TotalSeconds;
        disk = MacNative.InternalDisk();
        measured = Stopwatch.GetTimestamp();
        // All APFS volumes of a disk share its free space, so the root volume speaks for the disk.
        var root = new DriveInfo("/");
        return new Device(disk.Model ?? "SSD", "Storage",
        [
            new Reading("Used Space", "Load", 100d * (root.TotalSize - root.TotalFreeSpace) / root.TotalSize, "%"),
            new Reading("Read Rate", "Throughput", Rate(before.Read, disk.Read, seconds), "B/s"),
            new Reading("Write Rate", "Throughput", Rate(before.Written, disk.Written, seconds), "B/s"),
            .. temperatures
        ], disk.Read == null);
    }

    /// <summary>The device type a temperature sensor belongs to, from the name macOS gives it.</summary>
    internal static string Place(string sensor) =>
        sensor.StartsWith("NAND", StringComparison.Ordinal) ? "Storage" :
        sensor.Contains("battery", StringComparison.OrdinalIgnoreCase) ? "Battery" : "Cpu";

    /// <summary>A sensor without a measurement gives values such as -9200 or 0, which are not temperatures.</summary>
    internal static double? Celsius(double? value) => value is > 0 and < 150 ? value : null;

    internal static double? Rate(long? before, long? after, double seconds) =>
        after >= before && seconds > 0 ? (after - before) / seconds : null;

    /// <summary>Busy percent of each processor between two tick counts; empty when they cannot be compared.</summary>
    internal static double?[] Loads(uint[]? before, uint[]? after)
    {
        const int states = 4, idle = 2;
        if (before == null || after == null || before.Length != after.Length) return [];
        return Enumerable.Range(0, after.Length / states).Select(cpu =>
        {
            // The counters wrap around at 32 bits; unchecked subtraction still gives the difference.
            var spent = Enumerable.Range(cpu * states, states).Select(i => unchecked(after[i] - before[i])).ToArray();
            double total = spent.Sum(x => (double)x);
            return total > 0 ? 100 * (total - spent[idle]) / total : (double?)null;
        }).ToArray();
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            thermometers?.Dispose();
            fans.Dispose();
        }
    }
}
#endif
