#if !WINDOWS
using System.Runtime.Versioning;
using Haze.Sensors;
using Xunit;

[SupportedOSPlatform("macos")]
public class MacTests
{
    [Theory]
    [InlineData(-9201.1)]
    [InlineData(0)]
    [InlineData(150)]
    [InlineData(double.NaN)]
    public void ValuesThatAreNoTemperatureAreMissing(double value) => Assert.Null(MacSensors.Celsius(value));

    [Fact]
    public void ARealTemperatureIsKept() => Assert.Equal(32.8, MacSensors.Celsius(32.8));

    [Theory]
    [InlineData("PMU tdie6", "Cpu")]
    [InlineData("NAND CH0 temp", "Storage")]
    [InlineData("gas gauge battery", "Battery")]
    public void EachTemperatureGoesToItsDevice(string sensor, string device) =>
        Assert.Equal(device, MacSensors.Place(sensor));

    [Fact]
    public void LoadIsTheBusyShareOfEachProcessor()
    {
        uint[] before = [100, 100, 100, 100, 0, 0, 0, 0];
        uint[] after = [120, 105, 175, 100, 0, 0, 50, 0];
        Assert.Equal([25d, 0d], MacSensors.Loads(before, after));
    }

    [Fact]
    public void LoadSurvivesACounterThatWrapsAround() =>
        Assert.Equal([50d], MacSensors.Loads([uint.MaxValue - 9, 0, 0, 0], [40, 0, 50, 0]));

    [Fact]
    public void LoadIsMissingWithoutTwoComparableCounts()
    {
        Assert.Empty(MacSensors.Loads(null, [1, 1, 1, 1]));
        Assert.Empty(MacSensors.Loads([1, 1, 1, 1], new uint[8]));
        Assert.Null(Assert.Single(MacSensors.Loads([1, 1, 1, 1], [1, 1, 1, 1])));
    }

    [Fact]
    public void ARateNeedsTwoCountsThatGrow()
    {
        Assert.Equal(512d, MacSensors.Rate(1000, 2024, 2));
        Assert.Null(MacSensors.Rate(null, 2024, 2));
        Assert.Null(MacSensors.Rate(2024, 1000, 2));
    }

    // Runs on the machine itself. A virtual Mac has no thermometers and no fans, so those are not asked for.
    [Fact]
    public void ThisMacGivesPlausibleValues()
    {
        using var source = new MacSensors();
        source.Read();
        var devices = source.Read().Devices;
        Device Only(string type) => Assert.Single(devices, d => d.Type == type);
        double Value(string type, string name) =>
            Assert.Single(Only(type).Sensors, s => s.Name == name).Value ?? throw new InvalidOperationException($"{name} is missing");
        Assert.InRange(Value("Cpu", "CPU Total"), 0, 100);
        Assert.Equal(Environment.ProcessorCount,
            Only("Cpu").Sensors.Count(s => s.Name.StartsWith("CPU Core #", StringComparison.Ordinal)));
        double used = Value("Memory", "Memory Used"), free = Value("Memory", "Memory Available");
        Assert.InRange(used, 0.1, 4096);
        Assert.Equal(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1073741824d, used + free, 1);
        Assert.InRange(Value("Storage", "Used Space"), 1, 100);
        Assert.All(devices.SelectMany(d => d.Sensors).Where(s => s is { Type: "Temperature", Value: not null }),
            s => Assert.InRange(s.Value!.Value, 1, 149));
        Assert.DoesNotContain(devices.SelectMany(d => d.Sensors), s => s.Name.EndsWith("tcal", StringComparison.Ordinal));
        Assert.Contains(MacInventory.Read(), p => p.Name == "macOS");
    }

    [Fact]
    public void AClosedSourceRefusesToRead()
    {
        var source = new MacSensors();
        source.Dispose();
        source.Dispose();
        Assert.Throws<ObjectDisposedException>(() => source.Read());
    }
}
#endif
