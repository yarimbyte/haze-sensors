namespace Haze.Sensors;

/// <summary>Measures the computer it runs on. Dispose it to release the drivers and system handles.</summary>
public interface ISensorSource : IDisposable
{
    /// <summary>Takes a new measurement of every device.</summary>
    Snapshot Read();
}

/// <summary>All devices at one moment.</summary>
public sealed record Snapshot(DateTimeOffset Timestamp, IReadOnlyList<Device> Devices);
/// <summary>A piece of hardware. After a failed update its readings are not from this moment, or are missing.</summary>
public sealed record Device(string Name, string Type, IReadOnlyList<Reading> Sensors, bool UpdateFailed);
/// <summary>One sensor. <c>Value</c> is null when there is no measurement; it is never replaced by zero.</summary>
public sealed record Reading(string Name, string Type, double? Value, string Unit);
/// <summary>A fact about the hardware that does not change while it runs, such as a model name.</summary>
public sealed record Property(string Group, string Name, string Value);
