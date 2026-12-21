namespace Haze.Sensors;

public interface ISensorSource : IDisposable
{
    Snapshot Read();
}

public sealed record Snapshot(DateTimeOffset Timestamp, IReadOnlyList<Device> Devices);
public sealed record Device(string Name, string Type, IReadOnlyList<Reading> Sensors, bool UpdateFailed);
public sealed record Reading(string Name, string Type, double? Value, string Unit);
public sealed record Property(string Group, string Name, string Value);
