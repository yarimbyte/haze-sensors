# Changelog

Versions follow semantic versioning. The version is in `VERSION` and in the git tag.

## Unreleased

## 0.3.0

- Runs on .NET 10, which gets security fixes until November 2028. Support for .NET 9, which is inside the earlier
  downloads, ended in November 2026.
- The library needs .NET 10. The readings are unchanged.
- The README explains how to use the library in your own program.

## 0.2.0

- `WindowsSensors.ProjectReading` reads one sensor of an updated device with the same rules as `ProjectDevice`.
- Each release has the library's NuGet package, `Haze.Sensors.<version>.nupkg`, built by the release workflow and listed in `SHA256SUMS.txt`.

## 0.1.0

- Runs on Macs with Apple silicon: CPU, memory, GPU, disk, temperatures and fans, without an administrator password.
- `HazeSensors-mac.tar.gz` is the Mac download, `HazeSensors.exe` the Windows one. Neither needs .NET installed.
- The library has `MacSensors` and `MacInventory` next to the Windows classes.

## 0.1.0-preview.1

First preview, for Windows x64.
