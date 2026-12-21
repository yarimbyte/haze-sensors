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

    [Fact]
    public void OneSensorFollowsTheDeviceRules()
    {
        var cpu = Properties.Create<IHardware>(new() { ["HardwareType"] = HardwareType.Cpu });
        var package = Properties.Create<ISensor>(new()
        {
            ["Name"] = "CPU Package", ["SensorType"] = SensorType.Temperature, ["Value"] = (float?)0,
        });
        var hot = Properties.Create<ISensor>(new()
        {
            ["Name"] = "CPU Package", ["SensorType"] = SensorType.Temperature, ["Value"] = (float?)71.5f,
        });
        // No Value: reading it would throw.
        var stale = Properties.Create<ISensor>(new() { ["Name"] = "CPU Package", ["SensorType"] = SensorType.Temperature });

        Assert.Null(WindowsSensors.ProjectReading(cpu, package, failed: false).Value);
        Assert.Equal(71.5, WindowsSensors.ProjectReading(cpu, hot, failed: false).Value);
        var reading = WindowsSensors.ProjectReading(cpu, stale, failed: true);
        Assert.Null(reading.Value);
        Assert.Equal("°C", reading.Unit);
    }

    // Property-only doubles: any other call on the library's interfaces fails the test.
    public class Properties : System.Reflection.DispatchProxy
    {
        private Dictionary<string, object?> values = [];

        public static T Create<T>(Dictionary<string, object?> values) where T : class
        {
            T proxy = Create<T, Properties>();
            ((Properties)(object)proxy).values = values;
            return proxy;
        }

        protected override object? Invoke(System.Reflection.MethodInfo? method, object?[]? args)
            => method is { IsSpecialName: true } && method.Name.StartsWith("get_", StringComparison.Ordinal)
                ? values[method.Name[4..]]
                : throw new InvalidOperationException(method?.Name);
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
