#if WINDOWS
using LibreHardwareMonitor.Hardware;

namespace Haze.Sensors;

/// <summary>Reads a Windows PC through LibreHardwareMonitor. Some channels need administrator rights or PawnIO.</summary>
public sealed class WindowsSensors : ISensorSource
{
    // LibreHardwareMonitor is not safe to update from two threads.
    private readonly object gate = new();
    private readonly Computer computer = new()
    {
        IsCpuEnabled = true, IsGpuEnabled = true, IsMemoryEnabled = true,
        IsMotherboardEnabled = true, IsControllerEnabled = true, IsStorageEnabled = true,
        IsPsuEnabled = true, IsPowerMonitorEnabled = true, IsBatteryEnabled = true
    };
    private bool disposed;

    public WindowsSensors()
    {
        try { computer.Open(); }
        catch
        {
            computer.Close();
            throw;
        }
    }

    public Snapshot Read()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            var devices = new List<Device>();
            foreach (var root in computer.Hardware) Visit(root, devices);
            return new Snapshot(DateTimeOffset.UtcNow, devices);
        }
    }

    private static void Visit(IHardware hardware, List<Device> devices)
    {
        bool failed = false;
        try { hardware.Update(); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // LibreHardwareMonitor retains stale readings on failed updates.
            failed = true;
        }
        devices.Add(ProjectDevice(hardware, failed));
        foreach (var child in hardware.SubHardware) Visit(child, devices);
    }

    // An existing owner can project each updated device under its own lock without polling twice.
    public static Device ProjectDevice(IHardware hardware, bool failed)
    {
        var sensors = hardware.Sensors.Where(s => s is not null)
            .Select(s => ProjectReading(hardware, s, failed))
            .ToArray();
        return new Device(hardware.Name, hardware.HardwareType.ToString(), sensors, failed);
    }

    // One sensor of an updated device, for an owner that reads single sensors under its own lock.
    // A failed device keeps stale values, so its sensors read null without touching Value.
    public static Reading ProjectReading(IHardware hardware, ISensor sensor, bool failed)
        => Project(hardware.HardwareType, sensor.Name, sensor.SensorType, failed ? null : sensor.Value);

    internal static Reading Project(HardwareType hardware, string name, SensorType type, float? raw)
    {
        // Without its driver the library reports zero for these CPU channels, which would read as a real value.
        double? value = raw is float v && float.IsFinite(v) ? v : null;
        if (hardware == HardwareType.Cpu && type is SensorType.Temperature or SensorType.Power or SensorType.Clock && value <= 0)
            value = null;
        string unit = type switch
        {
            SensorType.Voltage => "V", SensorType.Current => "A", SensorType.Power => "W",
            SensorType.Clock => "MHz", SensorType.Frequency => "Hz", SensorType.Temperature => "°C",
            SensorType.Load or SensorType.Control or SensorType.Level or SensorType.Humidity => "%",
            SensorType.Fan => "RPM", SensorType.Flow => "L/h", SensorType.Factor => "×",
            SensorType.Data => "GiB", SensorType.SmallData => "MiB", SensorType.Throughput => "B/s",
            SensorType.TimeSpan => "s", SensorType.Timing => "ns", SensorType.Energy => "mWh",
            SensorType.Noise => "dBA", SensorType.Conductivity => "µS/cm", _ => ""
        };
        return new Reading(name, type.ToString(), value, unit);
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            computer.Close();
        }
    }
}
#endif
