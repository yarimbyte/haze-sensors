# Haze Sensors

[Türkçe](docs/README.tr.md)

A read-only Windows x64 terminal dashboard by YarımByte. Open **HazeSensors.exe** from [GitHub Releases](https://github.com/yarimbyte/haze-sensors/releases) to see live CPU, GPU, memory, fan and storage readings. No account, internet connection or separate .NET installation is needed at runtime.

Use **Tab** for details, **PgUp / PgDn** for pages and **Q** to exit. Run `HazeSensors.exe --once` to print a single snapshot. Interface language is Turkish.

Available readings depend on hardware, permissions and drivers. Some channels require [PawnIO](https://pawnio.eu/), which is not included. A dash indicates a missing measurement. The app does not change fan settings.

## Build on Windows

With the .NET 9 SDK, run:

```powershell
dotnet test tests/Haze.Sensors.Tests.csproj -c Release
dotnet publish src/Terminal/Terminal.csproj -c Release -p:PublishProfile=Windows -o out/release
```

The reusable library is in [src/Haze.Sensors](src/Haze.Sensors). See [LICENSE](LICENSE) and the release notices for third-party licenses.
