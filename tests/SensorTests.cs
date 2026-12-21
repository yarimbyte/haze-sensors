using Haze.Sensors;
using LibreHardwareMonitor.Hardware;
using Xunit;

public class SensorTests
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
    public void NoTruncationOrTerminalEscape()
    {
        var readings = Enumerable.Range(0, 201).Select(i => new Reading($"Core {i}", "Load", i, "%")).ToArray();
        var device = new Device("Device\u001b[2J", "Cpu", readings, false);
        var rows = Display.Rows(new Snapshot(DateTimeOffset.UtcNow, [device, device]), []);
        Assert.Equal(404, rows.Count);
        Assert.DoesNotContain('\u001b', rows[0]);
        Assert.Contains("Core 200", rows[^1]);
    }

    [Fact]
    public void CompactLoadsKeepSixteenThreadsSeparateFromEightClocks()
    {
        var loads = Enumerable.Range(1, 16).Select(i => new Reading($"CPU Core #{i}", "Load", 100, "%"));
        var clocks = Enumerable.Range(1, 8).Select(i => new Reading($"Core #{i}", "Clock", null, "MHz"));
        var cpu = new Device("Test", "Cpu", [new("CPU Total", "Load", 50, "%"), .. loads, .. clocks], false);
        var snapshot = new Snapshot(DateTimeOffset.UtcNow, [cpu]);
        var home = Display.Screen(snapshot, [], 79, false);
        Assert.Equal(4, home.Count);
        Assert.Contains("#16", home[^1]);
        Assert.DoesNotContain(home, row => row.Contains("Clock"));
        var detail = string.Join("\n", Display.Screen(snapshot, [], 79, true));
        Assert.Contains("· Clock", detail);
        Assert.Equal(24, detail.Count(c => c == '#'));
        Assert.Contains("-", detail);
    }

    [Theory]
    [InlineData(24)]
    [InlineData(79)]
    [InlineData(119)]
    public void DetailKeepsBothCardsAndInventoryWithinWidth(int width)
    {
        var gpu = new Device("Test", "GpuAmd", [new("GPU Core", "Temperature", 43, "°C")], false);
        var snapshot = new Snapshot(DateTimeOffset.UtcNow, [gpu, gpu]);
        var rows = Display.Screen(snapshot, [new("BIOS", "Version", "test\u001b[2J")], width, true);
        Assert.Contains("◆ GPU 1  Test", rows);
        Assert.Contains("◆ GPU 2  Test", rows);
        Assert.Contains("◆ BIOS", rows);
        Assert.All(rows, row => { Assert.True(row.Length <= width); Assert.DoesNotContain((char)27, row); });
    }

    [Fact]
    public void SummaryDistinguishesThreadsAndSpecificTemperatureChannels()
    {
        var cpu = new Device("Test", "Cpu", [
            new("CPU Core #1 Thread #1", "Load", 40, "%"),
            new("CPU Core #1 Thread #2", "Load", 20, "%")], false);
        var gpu = new Device("Test", "GpuAmd", [new("GPU Memory", "Temperature", 62, "°C")], false);
        var rows = Display.Screen(new Snapshot(DateTimeOffset.UtcNow, [cpu, gpu]), [], 79, false);
        Assert.Contains("· Load Thread #1", rows);
        Assert.Contains("· Load Thread #2", rows);
        Assert.Contains("GPU Memory 62 °C", rows);
    }

    [Fact]
    public void CoolingIncludesEveryChannelEvenWhenStopped()
    {
        var fans = Enumerable.Range(1, 7).Select(i => new Reading($"Fan {i}", "Fan", i * 100, "RPM"));
        var board = new Device("Test", "Motherboard", [.. fans, new("Pump", "Fan", 0, "RPM")], false);
        var rows = Display.Screen(new Snapshot(DateTimeOffset.UtcNow, [board]), [], 79, false);
        Assert.Equal(8, string.Join(" ", rows).Split("RPM").Length - 1);
        Assert.Contains(rows, line => line.Contains("Pump 0 RPM"));
    }

    [Fact]
    public void OverviewKeepsGpuThermalsFanAndMemorySeparate()
    {
        var card = new Device("Test", "GpuAmd", [
            new("GPU Core", "Temperature", 50, "°C"), new("GPU Hot Spot", "Temperature", 78, "°C"),
            new("GPU Memory", "Temperature", 66, "°C"), new("GPU Memory Total", "SmallData", 8192, "MiB"),
            new("GPU Fan", "Fan", 802, "RPM"), new("GPU Fan", "Control", 35, "%")], false);
        var screen = string.Join("\n", Display.Screen(new Snapshot(DateTimeOffset.UtcNow, [card]), [], 79, false));
        foreach (string label in new[] { "50 °C", "78 °C", "66 °C", "8192 MiB", "802 RPM", "35 %" })
            Assert.Contains(label, screen);
    }
    [Theory]
    [InlineData(39, 15)]
    [InlineData(79, 23)]
    [InlineData(120, 29)]
    public void LayoutFitsAndKeepsBothDevices(int width, int height)
    {
        var cpu = new Device("Test CPU", "Cpu", [new("CPU Total", "Load", 45, "%")], false);
        var gpu = new Device("Test GPU", "GpuAmd", [new("GPU Fan", "Fan", 1200, "RPM")], false);
        var frame = Display.Layout(new Snapshot(DateTimeOffset.UtcNow, [cpu, gpu]), [], false, width, height, 0);
        Assert.Equal(height, frame.Header.Length + frame.Rows.Count + 2);
        Assert.Equal(width >= 63 ? 4 : 1, frame.Header.Length);
        Assert.All(frame.Header, line => Assert.True(line.Length <= width));
        Assert.Contains(frame.Rows, row => row.Left.Contains("Test CPU"));
        Assert.Contains(frame.Rows, row => (width >= 103 ? row.Right : row.Left).Contains("Test GPU"));
        Assert.All(frame.Rows, row => Assert.True(row.Left.Length <= frame.ColumnWidth && row.Right.Length <= frame.ColumnWidth));
        Assert.Contains("YarımByte", Display.Title);
    }
    [Fact]
    public void MonitorRepeatsDeviceNameAcrossPages()
    {
        var readings = Enumerable.Range(1, 30).Select(n => new Reading($"Fan {n}", "Fan", n, "RPM")).ToArray();
        var snapshot = new Snapshot(DateTimeOffset.UtcNow, [new Device("Test", "GpuAmd", readings, false)]);
        var next = Display.Layout(snapshot, [], false, 40, 12, 1);
        Assert.True(next.Pages > 1);
        Assert.Equal("◆ GPU 1  Test", next.Rows[0].Left);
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
