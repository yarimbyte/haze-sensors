#if !WINDOWS
using System.Runtime.Versioning;

namespace Haze.Sensors;

/// <summary>What the Mac is made of. Serial numbers are left out on purpose.</summary>
[SupportedOSPlatform("macos")]
public static class MacInventory
{
    public static IReadOnlyList<Property> Read()
    {
        var result = new List<Property>();
        Add("Mac", "Model", MacNative.SystemText("hw.model"));
        Add("Mac", "macOS", MacNative.SystemText("kern.osproductversion"));
        Add("CPU", "Name", MacNative.SystemText("machdep.cpu.brand_string"));
        // Level 0 holds the performance cores, level 1 the efficiency cores.
        Add("CPU", "PerformanceCores", MacNative.SystemNumber("hw.perflevel0.physicalcpu")?.ToString());
        Add("CPU", "EfficiencyCores", MacNative.SystemNumber("hw.perflevel1.physicalcpu")?.ToString());
        Add("RAM", "Capacity", MacNative.SystemNumber("hw.memsize") is long bytes ? $"{bytes / 1073741824d:N0} GiB" : null);
        Add("Disk", "Model", MacNative.InternalDisk().Model);
        return result;

        void Add(string group, string name, string? value)
        {
            if (!string.IsNullOrEmpty(value)) result.Add(new Property(group, name, value));
        }
    }
}
#endif
