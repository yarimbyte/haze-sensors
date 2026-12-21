using Haze.Sensors;

/// <summary>Turns a snapshot into text. Only <see cref="Draw"/> touches the console, so the rest can be tested.</summary>
public static class Display
{
    public const string Title = "YarımByte  /  Haze Sensors";
    /// <summary>The value with its unit, or a dash when there is no measurement.</summary>
    public static string Format(Reading reading)
    {
        if (reading.Value is not double value) return "-";
        string unit = reading.Unit;
        if (unit == "B/s")
        {
            foreach (string next in new[] { "KiB/s", "MiB/s", "GiB/s", "TiB/s" })
            {
                if (Math.Abs(value) < 1024) break;
                value /= 1024;
                unit = next;
            }
        }
        return $"{value:0.####} {unit}";
    }

    // Device names come from firmware: a control character in one could move the cursor or change the terminal.
    private static string Clean(string text) =>
        new(text.Select(c => char.IsControl(c) ? ' ' : c).ToArray());

    /// <summary>One line per reading, for <c>--once</c> and for other programs to read.</summary>
    public static List<string> Rows(Snapshot snapshot, IReadOnlyList<Property> inventory)
    {
        var rows = new List<string>();
        int index = 0;
        foreach (var d in snapshot.Devices)
        {
            string group = $"{d.Type} {++index}";
            rows.Add(Clean($"[ {group} ] {d.Name}" + (d.UpdateFailed ? "  (!)" : "")));
            foreach (var s in d.Sensors)
                rows.Add(Clean($"{group,-16} {Format(s),17}  {s.Type,-13} {s.Name}"));
        }
        if (index == 0) rows.Add("LibreHardwareMonitor | -");
        foreach (var p in inventory)
            rows.Add(Clean($"{p.Group,-16} {p.Name,-26} {p.Value}"));
        return rows;
    }

    private static string Short(Reading? s) => s?.Value is double v
        ? s.Unit == "B/s" ? Format(s) : $"{v:0.#} {s.Unit}"
        : "-";

    /// <summary>A bar of ten blocks and the percentage.</summary>
    private static string Meter(Reading load)
    {
        if (load.Value is not double percent) return "          -";
        int lit = (int)Math.Round(Math.Clamp(percent, 0, 100) / 10);
        return new string('█', lit) + new string('░', 10 - lit) + $" {percent,3:0}%";
    }

    // "CPU Core #3 Thread #2": the number becomes the cell, what follows it the group.
    private static readonly System.Text.RegularExpressions.Regex NumberedCore =
        new(@"^(?:CPU )?Core #(?<id>\d+)(?<suffix>.*)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>Puts short texts side by side in columns of equal width.</summary>
    private static IEnumerable<string> Grid(IEnumerable<string> values, int width, int minimum)
    {
        var items = values.ToArray();
        if (items.Length == 0) yield break;
        int size = Math.Min(width, Math.Max(minimum, items.Max(x => x.Length) + 2));
        int columns = Math.Max(1, (width + 2) / size);
        foreach (var row in items.Chunk(columns))
            yield return string.Concat(row.Select(x => x.PadRight(size))).TrimEnd();
    }

    /// <summary>The summary of a device: usage, then the values people look for first, then cooling.</summary>
    private static IEnumerable<string> Overview(Device d, int width)
    {
        Reading? Find(string type, params string[] names) =>
            names.Select(name => d.Sensors.FirstOrDefault(s => s.Type == type && s.Name == name))
                .FirstOrDefault(s => s != null);
        var stats = new List<string>();
        string? usage = null;
        void Add(string label, Reading? s)
        {
            if (s?.Value != null) stats.Add(label + " " + (s.Unit == "V" ? Format(s) : Short(s)));
        }
        bool cpu = d.Type == "Cpu";
        bool gpu = d.Type.StartsWith("Gpu", StringComparison.Ordinal);
        var load = cpu ? Find("Load", "CPU Total") : gpu ? Find("Load", "GPU Core") :
            d.Sensors.FirstOrDefault(s => s.Type == "Load");
        if (load != null)
        {
            string label = cpu || gpu || d.Type == "Memory" ? "Kullanım" : load.Name;
            usage = label.PadRight(13) + Meter(load);
        }
        if (d.Type == "Memory")
        {
            Add("Kullanılan", Find("Data", "Memory Used"));
            Add("Boş", Find("Data", "Memory Available"));
        }
        else
        {
            var temp = cpu ? Find("Temperature", "CPU Package", "Core (Tctl/Tdie)") :
                gpu ? Find("Temperature", "GPU Core") : null;
            var primaryTemperature = temp ?? d.Sensors.FirstOrDefault(s => s.Type == "Temperature");
            if (temp != null) Add("Sıcaklık", temp);
            else if (primaryTemperature is { } other)
                Add(other.Name, other);
            Add("Güç", Find("Power", "Package", "CPU Package", "GPU Package", "GPU Core"));
            Add("Frekans", Find("Clock", "Cores (Average)", "GPU Core"));
            if (cpu)
            {
                Add("En yüksek yük", Find("Load", "CPU Core Max"));
                Add("Etkin saat", Find("Clock", "Cores (Average Effective)"));
            }
            if (gpu)
            {
                Add("Voltaj", Find("Voltage", "GPU Core"));
                foreach (var sensor in d.Sensors.Where(s => s.Type == "Temperature" && !ReferenceEquals(s, primaryTemperature)))
                    Add(sensor.Name == "GPU Hot Spot" ? "En sıcak nokta" : sensor.Name == "GPU Memory" ? "Bellek ısısı" : sensor.Name, sensor);
                Add("VRAM frekansı", Find("Clock", "GPU Memory"));
                Add("VRAM toplam", Find("SmallData", "GPU Memory Total"));
                Add("VRAM yük", Find("Load", "GPU Memory"));
                Add("VRAM kullanılan", Find("SmallData", "GPU Memory Used"));
                Add("D3D ayrılmış", Find("SmallData", "D3D Dedicated Memory Used"));
            }
            if (!cpu && !gpu)
                foreach (var s in d.Sensors.Where(s => s.Type is "Throughput" or "Level"))
                    Add(s.Name, s);
        }
        var cooling = d.Sensors.Where(s => s.Type is "Fan" or "Control" or "Flow").ToArray();
        // A device this summary knows nothing about still shows its first readings.
        if (usage == null && stats.Count == 0 && cooling.Length == 0)
            foreach (var s in d.Sensors.Take(3)) Add(s.Name, s);
        if (usage != null)
        {
            if (width >= 76)
            {
                string row = usage.PadRight(31);
                while (stats.Count > 0 && row.Length + stats[0].Length <= width)
                {
                    row += stats[0].PadRight(24);
                    stats.RemoveAt(0);
                }
                yield return row.TrimEnd();
            }
            else yield return usage;
        }
        foreach (var line in Pack(stats, width)) yield return line;
        if (cooling.Length > 0)
        {
            const string prefix = "› Soğutma  ";
            var channels = cooling.Select(s => $"{(s.Name == "GPU Fan" ? s.Type == "Control" ? "Fan ayarı" : "Fan" : s.Name)} {Short(s)}");
            foreach (var line in Pack(channels, Math.Max(1, width - prefix.Length)))
                yield return prefix + line;
        }
    }

    /// <summary>Fills lines with stats: in columns on a wide screen, one after another on a narrow one.</summary>
    private static IEnumerable<string> Pack(IEnumerable<string> stats, int width)
    {
        if (width >= 48)
        {
            int size = width / Math.Clamp(width / 24, 2, 4);
            string pending = "";
            foreach (var stat in stats)
            {
                int span = stat.Length + 1 <= size ? size : width;
                if (pending.Length + span > width && pending.Length > 0)
                {
                    yield return pending.TrimEnd();
                    pending = "";
                }
                pending += stat.PadRight(span);
            }
            if (pending.Length > 0) yield return pending.TrimEnd();
            yield break;
        }
        string line = "";
        foreach (var stat in stats)
        {
            if (line.Length != 0 && line.Length + 2 + stat.Length > width)
            {
                yield return line;
                line = "";
            }
            line += (line.Length == 0 ? "" : "  ") + stat;
        }
        if (line.Length > 0) yield return line;
    }

    /// <summary>The dashboard as lines no wider than <paramref name="width"/>.</summary>
    public static List<string> Screen(Snapshot snapshot, IReadOnlyList<Property> inventory, int width, bool details)
        => Build(snapshot, inventory, width, details, null);

    // With panels, every device gets its own list of lines, so Layout can place them in two columns.
    private static List<string> Build(Snapshot snapshot, IReadOnlyList<Property> inventory, int width, bool details,
        List<(Device Device, List<string> Lines)>? panels)
    {
        var rows = new List<string>();
        width = Math.Max(width, 1);
        void Line(string text)
        {
            text = Clean(text);
            while (text.Length > width)
            {
                rows.Add(text[..width]);
                text = text[width..];
            }
            if (text.Length > 0) rows.Add(text);
        }
        var counts = new Dictionary<string, int>();
        var devices = snapshot.Devices.OrderBy(d => d.Type switch
        {
            "Cpu" => 0, "Memory" => 2, "Storage" => 3, _ when d.Type.StartsWith("Gpu", StringComparison.Ordinal) => 1, _ => 4
        });
        foreach (var d in devices)
        {
            if (!details && d.Sensors.Count == 0 && !d.UpdateFailed) continue;
            if (panels != null)
            {
                rows = [];
                panels.Add((d, rows));
            }
            string kind = d.Type switch
            {
                "Cpu" => "CPU", "Memory" => "RAM", "Storage" => "DİSK", "Motherboard" => "ANAKART",
                _ when d.Type.StartsWith("Gpu", StringComparison.Ordinal) => "GPU", _ => d.Type.ToUpperInvariant()
            };
            counts[kind] = counts.GetValueOrDefault(kind) + 1;
            string title = kind is "GPU" or "DİSK" || counts[kind] > 1 && kind != "RAM" ? $"{kind} {counts[kind]}" : kind;
            string name = (d.Type, d.Name) switch
            {
                ("Memory", "Total Memory") => "Fiziksel bellek",
                ("Memory", "Virtual Memory") => "Sanal bellek",
                _ => d.Name
            };
            Line($"◆ {title}  {name}" + (d.UpdateFailed ? "  (!)" : ""));
            if (!details)
                foreach (var row in Overview(d, width)) Line(row);

            var rest = new List<Reading>();
            var groups = new Dictionary<string, List<string>>();
            foreach (var s in d.Sensors)
            {
                if (d.Type == "Cpu" && (details || s.Type == "Load") && NumberedCore.Match(s.Name) is { Success: true } match)
                {
                    string label = s.Type + match.Groups["suffix"].Value;
                    if (!groups.TryGetValue(label, out var cells)) groups[label] = cells = [];
                    string value = details ? Format(s) : s.Value is double v ? $"{v:0}%" : "-";
                    cells.Add(details ? $"#{match.Groups["id"].Value,-2} {value,7}" : $"#{match.Groups["id"].Value,-2} {value,4}");
                }
                else if (details) rest.Add(s);
            }
            foreach (var (label, cells) in groups)
            {
                if (details || label != "Load" || groups.Count > 1) Line("· " + label);
                else if (width < 78) Line("· Mantıksal işlemci kullanımı");
                int cellWidth = details ? 13 : width is >= 48 and < 80 ? width / (width >= 78 ? 8 : 4) : 10;
                foreach (var row in Grid(cells, width, cellWidth)) Line(row);
            }
            foreach (var row in Grid(rest.Select(s => $"{s.Name} [{s.Type}]  {Format(s)}"), width, 34)) Line(row);
        }
        if (details)
            foreach (var group in inventory.GroupBy(p => p.Group))
            {
                Line("◆ " + group.Key);
                foreach (var p in group) Line($"{p.Name}  {p.Value}");
            }
        if (rows.Count == 0) Line("Sensör verisi yok");
        return rows;
    }

    private static readonly string[] Logo =
    [
        "██   ██                          ██▀▀▀█▄         ██",
        " ▀█▄█▀   ▀▀▀█▄ ██▄██ ██ ███▄███▄ ██▄▄▄█▀ ██  ██ ▀██▀▀ ▄█▀▀█▄",
        "  ███   ▄█▀▀██ ██    ██ ██ ██ ██ ██   ██ ▀█▄▄██  ██   ██▀▀▀▀",
        "  ▀▀▀    ▀▀▀▀▀ ▀▀    ▀▀ ▀▀ ▀▀ ▀▀ ▀▀▀▀▀▀   ▄▄▄█▀   ▀▀▀  ▀▀▀▀▀",
    ];

    public sealed record Frame(string[] Header, List<(string Left, string Right)> Rows, int ColumnWidth, int Page, int Pages, string Footer);

    /// <summary>Places the lines on one page: two columns when the window is wide enough and there is a graphics card.</summary>
    public static Frame Layout(Snapshot snapshot, IReadOnlyList<Property> inventory, bool details, int width, int height, int page)
    {
        width = Math.Max(width, 1);
        bool split = !details && width >= 103 && snapshot.Devices.Any(d => d.Type.StartsWith("Gpu", StringComparison.Ordinal))
            && snapshot.Devices.Any(d => d.Type is "Cpu" or "Memory");
        int column = split ? (width - 3) / 2 : width;
        var left = new List<string>();
        var right = new List<string>();
        if (details) left.AddRange(Screen(snapshot, inventory, width, true));
        else
        {
            var panels = new List<(Device Device, List<string> Lines)>();
            Build(snapshot, inventory, column, false, panels);
            foreach (var (device, lines) in panels)
            {
                var lane = !split ? left : device.Type switch
                {
                    "Cpu" or "Memory" => left,
                    _ when device.Type.StartsWith("Gpu", StringComparison.Ordinal) => right,
                    _ => left.Count <= right.Count ? left : right
                };
                if (lane.Count > 0 && (split || height >= 31)) lane.Add("");
                lane.AddRange(lines);
            }
            if (left.Count == 0 && right.Count == 0) left.Add("Sensör verisi yok");
        }

        int total = Math.Max(left.Count, right.Count);
        bool pixel = !details && width >= 63 && height >= 19;
        int capacity = Math.Max(1, height - (pixel ? 6 : 3));
        if (capacity >= 3 && total > capacity)
        {
            Paginate(left, capacity);
            Paginate(right, capacity);
            total = Math.Max(left.Count, right.Count);
        }
        int pages = (total + capacity - 1) / capacity;
        page = Math.Clamp(page, 0, pages - 1);
        var body = new List<(string, string)>();
        for (int i = page * capacity; i < (page + 1) * capacity; i++)
            body.Add((left.ElementAtOrDefault(i) ?? "", right.ElementAtOrDefault(i) ?? ""));

        string time = snapshot.Timestamp.ToLocalTime().ToString("HH:mm:ss");
        string status = $"{(details ? "TÜM SENSÖRLER" : "ÖZET")}   {page + 1}/{pages}   {time}";
        string[] info = ["", "HAZE SENSORS", status, ""];
        string[] header = pixel
            ? Logo.Select((line, i) => " " + line + (width >= 88 ? info[i].PadLeft(width - line.Length - 2) : "")).ToArray()
            : [width >= Title.Length + status.Length + 3 ? $"{Title}   {status}" :
               width >= status.Length + 11 ? $"YarımByte  {status}" : "YarımByte"[..Math.Min(9, width)]];
        string footer = details ? "[Tab] Özet" : "[Tab] Tüm sensörler";
        if (pages > 1) footer += $"    [← →] Sayfa {page + 1}/{pages}";
        footer += "    [Q] Çıkış";
        if (pixel && width < 88) footer += "    " + time;
        return new Frame(header, body, column, page, pages, footer);
    }

    // Repeats a device's heading when its lines continue on the next page, and never leaves a heading alone at the end.
    private static void Paginate(List<string> lines, int capacity)
    {
        string? heading = null;
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].StartsWith('◆'))
            {
                heading = lines[i];
                if ((i + 1) % capacity == 0 && i + 1 < lines.Count)
                    lines.Insert(i++, "");
            }
            else if (i % capacity == 0 && heading != null && lines[i].Length != 0)
                lines.Insert(i++, heading);
        }
    }

    /// <summary>Writes the page over the previous one and returns the page that was shown.</summary>
    public static int Draw(Snapshot snapshot, IReadOnlyList<Property> inventory, bool details, int page)
    {
        // The last column stays free: writing into it makes some terminals wrap the line.
        int width = Math.Max(1, Console.WindowWidth - 1);
        var frame = Layout(snapshot, inventory, details, width, Console.WindowHeight - 1, page);
        void Write(string line, int size, ConsoleColor color)
        {
            Console.ForegroundColor = color;
            Console.Write(line.Length > size ? line[..size] : line.PadRight(size));
        }
        void PanelLine(string line, int size)
        {
            if (line.StartsWith('◆'))
            {
                Write(line, size, ConsoleColor.Yellow);
                return;
            }
            int bar = line.IndexOfAny(['█', '░']);
            if (bar >= 0 && bar + 10 <= size && bar + 10 <= line.Length)
            {
                Write(line[..bar], bar, ConsoleColor.Gray);
                Write(line.Substring(bar, 10), 10, ConsoleColor.Cyan);
                Write(line[(bar + 10)..], size - bar - 10, ConsoleColor.White);
                return;
            }
            Write(line, size, line.StartsWith('›') ? ConsoleColor.Green :
                line.StartsWith('·') ? ConsoleColor.Cyan : ConsoleColor.Gray);
        }
        // Overwriting in place avoids the flicker of clearing the screen every second.
        Console.SetCursorPosition(0, 0);
        foreach (var line in frame.Header)
        {
            Write(line, width, ConsoleColor.Cyan);
            Console.WriteLine();
        }
        Write(new string('─', width), width, ConsoleColor.DarkCyan);
        Console.WriteLine();
        foreach (var (left, right) in frame.Rows)
        {
            PanelLine(left, frame.ColumnWidth);
            if (frame.ColumnWidth < width)
            {
                Write(" │ ", 3, ConsoleColor.DarkCyan);
                PanelLine(right, width - frame.ColumnWidth - 3);
            }
            Console.WriteLine();
        }
        Write(frame.Footer, width, ConsoleColor.Cyan);
        Console.ResetColor();
        return frame.Page;
    }
}
