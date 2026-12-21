# Haze Sensors

[Türkçe](docs/README.tr.md)

A read-only terminal dashboard by YarımByte for Windows x64 and Macs with Apple silicon. It shows live CPU, GPU, memory, fan and storage readings. No account or internet connection is needed at runtime.

Use **Tab** for details, **PgUp / PgDn** for pages and **Q** to exit. Add `--once` to print a single snapshot. Interface language is Turkish.

A dash indicates a missing measurement. The app does not change fan settings.

The dashboard on a Windows PC:

![The terminal dashboard with the load of the processor, two graphics cards and the memory, in Turkish](docs/images/dashboard.png)

## Windows

Open **HazeSensors.exe** from [GitHub Releases](https://github.com/yarimbyte/haze-sensors/releases). A separate .NET installation is not needed. Available readings depend on hardware, permissions and drivers. Some channels require [PawnIO](https://pawnio.eu/), which is not included. The file is not signed, so Windows may ask before it opens it the first time.

To build it yourself with the .NET 9 SDK:

```powershell
dotnet test tests/Haze.Sensors.Tests.csproj -c Release
dotnet publish src/Terminal/Terminal.csproj -c Release -p:PublishProfile=Windows -o out/release
```

## Mac

Run in the terminal. It downloads the app into the folder `haze-sensors` and opens it:

```sh
curl -fL https://github.com/yarimbyte/haze-sensors/releases/latest/download/HazeSensors-mac.tar.gz | tar xz && ./haze-sensors/HazeSensors
```

After that, `./haze-sensors/HazeSensors` opens it again. A separate .NET installation is not needed.

The app is not signed by Apple. If you download it with a browser instead, macOS blocks the first start: allow it once under System Settings, Privacy & Security, Open Anyway.

To build it yourself with the .NET 9 SDK:

```sh
git clone https://github.com/yarimbyte/haze-sensors.git
cd haze-sensors
dotnet publish src/Terminal/Terminal.csproj -c Release -p:PublishProfile=Mac -o out/release
./out/release/HazeSensors
```

It needs no administrator password. Tested on an M4 MacBook Pro; Intel Macs are not supported.

- Apple has no documented way to read temperatures. The app uses undocumented system calls, so a macOS update can turn them into dashes.
- "SoC Max" is the hottest sensor on the chip. macOS does not say which sensor belongs to which core.

## Library

The reusable library is in [src/Haze.Sensors](src/Haze.Sensors): `WindowsSensors` and `MacSensors` give the same `Snapshot`. Each release has its NuGet package, `Haze.Sensors.<version>.nupkg`, with its hash in `SHA256SUMS.txt`. See [LICENSE](LICENSE) and the release notices for third-party licenses.
