#if WINDOWS
using System.Management;
using System.Runtime.InteropServices;

namespace Haze.Sensors;

/// <summary>What the PC is made of, from WMI. Serial numbers are left out on purpose.</summary>
public static class WindowsInventory
{
    public static IReadOnlyList<Property> Read()
    {
        var result = new List<Property>();
        Query("Win32_BIOS", "BIOS", "Manufacturer", "SMBIOSBIOSVersion", "ReleaseDate");
        Query("Win32_BaseBoard", "Board", "Manufacturer", "Product", "Version");
        Query("Win32_Processor", "CPU", "Name", "NumberOfCores", "NumberOfLogicalProcessors", "MaxClockSpeed");
        Query("Win32_PhysicalMemory", "RAM", "DeviceLocator", "Manufacturer", "PartNumber", "Capacity", "Speed", "ConfiguredClockSpeed");
        Query("Win32_DiskDrive", "Disk", "Model", "Size", "InterfaceType", "FirmwareRevision", "Status");
        return result;

        void Query(string table, string group, params string[] fields)
        {
            try
            {
                // A broken WMI repository can hang for minutes; one table must not hold up the others.
                var timeout = TimeSpan.FromSeconds(4);
                var scope = new ManagementScope(@"\\.\root\cimv2", new ConnectionOptions { Timeout = timeout });
                using var search = new ManagementObjectSearcher(scope,
                    new ObjectQuery($"SELECT {string.Join(",", fields)} FROM {table}"),
                    new System.Management.EnumerationOptions { Timeout = timeout, Rewindable = false, ReturnImmediately = true });
                using var rows = search.Get();
                int index = 0;
                foreach (ManagementBaseObject row in rows)
                {
                    using (row)
                    {
                        index++;
                        foreach (string field in fields)
                        {
                            string? value = row[field]?.ToString()?.Trim();
                            if (!string.IsNullOrEmpty(value))
                                result.Add(new Property($"{group} {index}", field, Format(field, value)));
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException or System.Security.SecurityException or TimeoutException)
            {
                // The type only: a WMI message can hold the computer or user name.
                result.Add(new Property(group, "WMI", ex.GetType().Name));
            }
        }
    }

    private static string Format(string field, string value) => field switch
    {
        "Capacity" or "Size" when ulong.TryParse(value, out var bytes) => $"{bytes / 1073741824d:N2} GiB",
        // WMI writes dates as yyyymmddHHMMSS.ffffff+zone.
        "ReleaseDate" when value.Length >= 8 => $"{value[..4]}-{value[4..6]}-{value[6..8]}",
        "MaxClockSpeed" => value + " MHz",
        _ => value
    };
}
#endif
