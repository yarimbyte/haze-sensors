using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;
using Haze.Sensors;

Console.OutputEncoding = Encoding.UTF8;
if (args is ["--help"])
{
    string file = OperatingSystem.IsWindows() ? "HazeSensors.exe" : "HazeSensors";
    Console.WriteLine($"{Display.Title} | {file} [--once]   Tab   PgUp/PgDn   Q/Esc");
    return 0;
}
// --dashboard is what OpenWindow passes on, so the new window does not open another one.
if (args.Length > 0 && args is not ["--once"] and not ["--dashboard"]) return 2;
bool live = args is not ["--once"] && !Console.IsOutputRedirected && !Console.IsInputRedirected;
#if WINDOWS
if (live && args.Length == 0 && Startup.OpenWindow()) return 0;
#else
if (!OperatingSystem.IsMacOS())
{
    Console.Error.WriteLine($"{Display.Title} | Windows / macOS");
    return 1;
}
#endif
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
try
{
    // Opening the sensors can take seconds; this line shows that the app is alive.
    if (live) Console.WriteLine($"{Display.Title} | ...");
#if WINDOWS
    using ISensorSource source = new WindowsSensors();
    var inventory = Task.Run(WindowsInventory.Read);
#else
    using ISensorSource source = new MacSensors();
    var inventory = Task.Run(MacInventory.Read);
#endif
    int page = 0;
    bool details = false;
    if (live) { Console.Clear(); Console.CursorVisible = false; }
    do
    {
        var watch = Stopwatch.StartNew();
        var snapshot = source.Read();
        IReadOnlyList<Property> properties = live && !inventory.IsCompleted ? [] : inventory.GetAwaiter().GetResult();
        if (!live)
        {
            Console.WriteLine($"{Display.Title} | {snapshot.Timestamp:O}");
            foreach (string line in Display.Rows(snapshot, properties)) Console.WriteLine(line);
            break;
        }
        page = Display.Draw(snapshot, properties, details, page);
        // Keys are answered at once with the last snapshot; the sensors are read once a second.
        do
        {
            if (Console.KeyAvailable)
            {
                var key = Console.ReadKey(true).Key;
                if (key is ConsoleKey.Q or ConsoleKey.Escape) return 0;
                if (key == ConsoleKey.Tab) { details = !details; page = 0; }
                page = Display.Draw(snapshot, properties, details, key switch
                {
                    ConsoleKey.PageDown or ConsoleKey.RightArrow => page + 1,
                    ConsoleKey.PageUp or ConsoleKey.LeftArrow => page - 1,
                    ConsoleKey.Home => 0, ConsoleKey.End => int.MaxValue, _ => page
                });
            }
            if (watch.ElapsedMilliseconds < 1000) stop.Token.WaitHandle.WaitOne(40);
        } while (watch.ElapsedMilliseconds < 1000 && !stop.IsCancellationRequested);
    } while (!stop.IsCancellationRequested);
    return 0;
}
catch (Exception ex) when (ex is not OutOfMemoryException)
{
    Console.Error.WriteLine($"{Display.Title} | {ex.GetType().Name}");
    return 1;
}
finally
{
    if (live) { Console.ResetColor(); Console.CursorVisible = true; }
}

#if WINDOWS
/// <summary>Opens the dashboard in a window that fits it when the app was started by a double click.</summary>
public static class Startup
{
    public const int Columns = 120;
    public const int Rows = 32;

    [DllImport("kernel32.dll")]
    private static extern uint GetConsoleProcessList([Out] uint[] processes, uint size);

    public static ProcessStartInfo? WindowCommand(string terminal, string executable)
    {
        // Windows Terminal parses semicolons as command separators even in quoted paths.
        if (executable.Contains(';') || !Path.GetFileName(executable).Equals("HazeSensors.exe", StringComparison.OrdinalIgnoreCase))
            return null;
        return new ProcessStartInfo(terminal)
        {
            UseShellExecute = false,
            ArgumentList = { "-w", "new", "--size", $"{Columns},{Rows}", "new-tab",
                "--title", Display.Title, executable, "--dashboard" }
        };
    }

    internal static bool OpenWindow()
    {
        // An interactive shell shares the console. Never resize its window.
        if (GetConsoleProcessList(new uint[2], 2) != 1) return false;
        string terminal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Microsoft", "WindowsApps", "wt.exe");
        try
        {
            if (File.Exists(terminal) && Environment.ProcessPath is string executable &&
                WindowCommand(terminal, executable) is { } command)
            {
                using var launcher = Process.Start(command);
                if (launcher != null && (!launcher.WaitForExit(1500) || launcher.ExitCode == 0)) return true;
            }
            Console.SetWindowSize(Math.Min(Columns, Console.LargestWindowWidth), Math.Min(Rows, Console.LargestWindowHeight));
        }
        catch (Exception ex) when (ex is IOException or ArgumentOutOfRangeException or System.ComponentModel.Win32Exception)
        {
            // Keep the original console when the host cannot create or resize a window.
        }
        return false;
    }
}
#endif
