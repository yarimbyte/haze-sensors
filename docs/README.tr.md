# Haze Sensors

[English](../README.md)

YarımByte ile Windows x64 üzerinde işlemci, ekran kartı, bellek, fan ve disk ölçümlerini terminalde canlı izleyebilirsiniz. [GitHub Releases](https://github.com/yarimbyte/haze-sensors/releases) sayfasından **HazeSensors.exe** dosyasını indirip açın. Uygulama çevrimdışı çalışır. Hesap veya ayrı .NET kurulumu gerekmez.

**Tab** ile ayrıntılara geçin, **PgUp / PgDn** ile sayfaları değiştirin, **Q** ile çıkın. Tek ölçüm almak için `HazeSensors.exe --once` çalıştırın.

Ölçümler donanıma, izinlere ve sürücülere bağlıdır. Bazı sensörler ayrıca [PawnIO](https://pawnio.eu/) gerektirir. Sürücü pakete dahil değildir. Okunamayan değerler çizgiyle gösterilir. Uygulama fan ayarlarını değiştirmez.

## Windows üzerinde derleme

.NET 9 SDK ile aşağıdaki komutları çalıştırın.

```powershell
dotnet test tests/Haze.Sensors.Tests.csproj -c Release
dotnet publish src/Terminal/Terminal.csproj -c Release -p:PublishProfile=Windows -o out/release
```

Kütüphane [src/Haze.Sensors](../src/Haze.Sensors) klasöründedir. Lisans koşulları için [LICENSE](../LICENSE) dosyasına ve sürümdeki üçüncü taraf bildirimlerine bakın.
