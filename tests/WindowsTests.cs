#if WINDOWS
using Haze.Sensors;
using LibreHardwareMonitor.Hardware;
using Xunit;

public class WindowsTests
{
    [Theory]
    [InlineData(SensorType.Power)]
    [InlineData(SensorType.Temperature)]
    [InlineData(SensorType.Clock)]
    public void MissingCpuValuesAreNotZero(SensorType type)
    {
        Assert.Null(WindowsSensors.Project(HardwareType.Cpu, "Core", type, 0).Value);
        Assert.Null(WindowsSensors.Project(HardwareType.Cpu, "Core", type, -1).Value);
    }

    [Fact]
    public void AllTypesHaveUnitsAndRejectInvalidValues()
    {
        foreach (var type in Enum.GetValues<SensorType>())
        {
            var reading = WindowsSensors.Project(HardwareType.Cpu, "Core", type, float.NaN);
            Assert.NotEmpty(reading.Unit);
            Assert.Null(reading.Value);
            Assert.Null(WindowsSensors.Project(HardwareType.Cpu, "Core", type, float.PositiveInfinity).Value);
            Assert.Equal("-", Display.Format(reading));
        }
        Assert.Equal(0d, WindowsSensors.Project(HardwareType.Cpu, "Core", SensorType.Load, 0).Value);
    }

    [Theory]
    [InlineData(0, "0 B/s")]
    [InlineData(1023, "1023 B/s")]
    [InlineData(1024, "1 KiB/s")]
    [InlineData(1048576, "1 MiB/s")]
    [InlineData(1073741824, "1 GiB/s")]
    public void DiskRatesUseBytes(float value, string expected)
    {
        var reading = WindowsSensors.Project(HardwareType.Storage, "Disk", SensorType.Throughput, value);
        Assert.Equal(expected, Display.Format(reading));
    }

    [Fact]
    public void NewTerminalUsesFixedSizeAndDoesNotLaunchRecursively()
    {
        string path = Path.Combine("Example Folder", "HazeSensors.exe");
        var command = Startup.WindowCommand("wt.exe", path);
        Assert.NotNull(command);
        Assert.Equal(new[] { "-w", "new", "--size", "120,32", "new-tab", "--title", Display.Title, path, "--dashboard" },
            command.ArgumentList.ToArray());
        Assert.Null(Startup.WindowCommand("wt.exe", "dotnet.exe"));
        Assert.Null(Startup.WindowCommand("wt.exe", Path.Combine("a;b", "HazeSensors.exe")));
    }
}
#endif
