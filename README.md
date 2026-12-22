# 🌡️ haze-sensors

[🇹🇷 Türkçe](docs/README.tr.md)

Shows the temperature, load, memory, fan and disk readings of a Windows PC or a Mac with an Apple chip in the terminal.

![The terminal dashboard with the load of the processor, two graphics cards and the memory, in Turkish](docs/images/dashboard.png)

It only reads: it changes no fan or other setting, needs no account and opens no internet connection. The screen is in
Turkish.

## Is it for you?

- You want to see how hot your computer gets while you play or work
- You want the numbers in a terminal, without a large monitoring program
- You are writing your own program and need the readings in it

## Windows

Download [HazeSensors.exe](https://github.com/yarimbyte/haze-sensors/releases/latest/download/HazeSensors.exe) and open it.
Nothing is installed. The file is not signed, so Windows may ask before it opens the first time.

Which readings you see depends on the computer. Many temperatures and fan speeds need the [PawnIO](https://pawnio.eu/)
driver, which is not included, and the program opened as administrator.

## Mac

For Macs with an Apple chip (M1 or newer). This downloads the app into the folder `haze-sensors` and opens it:

```sh
curl -fL https://github.com/yarimbyte/haze-sensors/releases/latest/download/HazeSensors-mac.tar.gz | tar xz && ./haze-sensors/HazeSensors
```

After that, `./haze-sensors/HazeSensors` opens it again. It needs no administrator password.

The app is not signed by Apple. If you download it with a browser instead, macOS blocks the first start: allow it once
under System Settings, Privacy & Security, Open Anyway.

## Use

| Key | What it does |
|---|---|
| **Tab** | Shows all readings |
| **PgUp / PgDn** | Changes the page |
| **Q** | Closes it |

`HazeSensors --once` prints one measurement and ends. A dash means that the reading is not available.

## In your own program

For .NET 10. Download `Haze.Sensors.0.3.0.nupkg` from the
[release](https://github.com/yarimbyte/haze-sensors/releases/latest) into a folder `packages` next to your project file,
and add this to the project. On a Mac the target is `net10.0`:

```xml
<PropertyGroup>
  <TargetFramework>net10.0-windows</TargetFramework>
  <RestoreAdditionalProjectSources>$(MSBuildProjectDirectory)/packages</RestoreAdditionalProjectSources>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="Haze.Sensors" Version="0.3.0" />
</ItemGroup>
```

```csharp
using Haze.Sensors;

using ISensorSource source = new WindowsSensors(); // on a Mac: new MacSensors()
foreach (var device in source.Read().Devices)
    foreach (var reading in device.Sensors)
        Console.WriteLine($"{device.Name} {reading.Name}: {reading.Value} {reading.Unit}");
```

`Value` is `null` when a reading is not available. Our own assistant reads its computer with this library.

## Build it yourself

With the .NET 10 SDK. On a Mac write `Mac` instead of `Windows`:

```sh
git clone https://github.com/yarimbyte/haze-sensors.git
cd haze-sensors
dotnet test tests/Haze.Sensors.Tests.csproj -c Release
dotnet publish src/Terminal/Terminal.csproj -c Release -p:PublishProfile=Windows -o out/release
```

## Good to know

- Tried on a Windows 11 PC and an M4 MacBook Pro. Intel Macs are not supported.
- Apple has no documented way to read temperatures. The app uses undocumented system calls, so a macOS update can turn
  them into dashes.
- "SoC Max" is the hottest sensor on the chip. macOS does not say which sensor belongs to which core.

## Taking part

Found a bug or have an idea? Open an issue, in English or Turkish. [CHANGELOG.md](CHANGELOG.md) lists what changed.
Licensed under the [Apache License 2.0](LICENSE). On Windows the readings come from
[LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (MPL-2.0). Each release lists the
licenses of everything inside.

More projects and videos: [yarimbyte](https://github.com/yarimbyte) · [YouTube](https://www.youtube.com/@yarimbyte) · [Instagram](https://www.instagram.com/yarimbyte)
