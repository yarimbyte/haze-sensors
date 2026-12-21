# Haze Sensors

[English](../README.md)

YarımByte ile işlemci, ekran kartı, bellek, fan ve disk ölçümlerini terminalde canlı izleyebilirsiniz. Windows x64 bilgisayarlarda ve Apple işlemcili Mac'lerde çalışır. Hesap ya da internet bağlantısı gerekmez.

**Tab** ile ayrıntılara geçin, **PgUp / PgDn** ile sayfaları değiştirin, **Q** ile çıkın. Tek ölçüm almak için `--once` ekleyin.

Okunamayan değerler çizgiyle gösterilir. Uygulama fan ayarlarını değiştirmez.

Windows bilgisayarda ekran:

![İşlemci, iki ekran kartı ve belleğin ölçümlerini gösteren terminal ekranı](images/dashboard.png)

## Windows

[GitHub Releases](https://github.com/yarimbyte/haze-sensors/releases) sayfasından **HazeSensors.exe** dosyasını indirip açın. Ayrı .NET kurulumu gerekmez. Ölçümler donanıma, izinlere ve sürücülere bağlıdır. Bazı sensörler ayrıca [PawnIO](https://pawnio.eu/) gerektirir. Sürücü pakete dahil değildir. Dosya imzasız olduğu için Windows ilk açılışta onay isteyebilir.

Kendiniz derlemek için .NET 9 SDK ile:

```powershell
dotnet test tests/Haze.Sensors.Tests.csproj -c Release
dotnet publish src/Terminal/Terminal.csproj -c Release -p:PublishProfile=Windows -o out/release
```

## Mac

Terminalde çalıştırın. Uygulamayı `haze-sensors` klasörüne indirir ve açar:

```sh
curl -fL https://github.com/yarimbyte/haze-sensors/releases/latest/download/HazeSensors-mac.tar.gz | tar xz && ./haze-sensors/HazeSensors
```

Sonraki açılışlar için `./haze-sensors/HazeSensors` yeterlidir. Ayrı .NET kurulumu gerekmez.

Uygulamada Apple imzası yoktur. Tarayıcıdan indirirseniz macOS ilk açılışı engeller. Sistem Ayarları, Gizlilik ve Güvenlik bölümünde bir kez "Yine de Aç" deyin.

Kendiniz derlemek için .NET 9 SDK ile:

```sh
git clone https://github.com/yarimbyte/haze-sensors.git
cd haze-sensors
dotnet publish src/Terminal/Terminal.csproj -c Release -p:PublishProfile=Mac -o out/release
./out/release/HazeSensors
```

Yönetici şifresi istemez. M4 MacBook Pro'da denendi, Intel Mac'ler desteklenmez.

- Apple sıcaklık okumak için belgelenmiş bir yol sunmuyor. Uygulama belgesiz sistem çağrıları kullanır, bir macOS güncellemesinden sonra sıcaklıklar çizgiye dönebilir.
- "SoC Max" çipteki en sıcak sensördür. macOS hangi sensörün hangi çekirdeğe ait olduğunu söylemez.

## Kütüphane

Kütüphane [src/Haze.Sensors](../src/Haze.Sensors) klasöründedir: `WindowsSensors` ve `MacSensors` aynı `Snapshot` biçiminde veri verir. Her sürümde NuGet paketi `Haze.Sensors.<sürüm>.nupkg` adıyla bulunur, hash'i `SHA256SUMS.txt` dosyasındadır. Lisans koşulları için [LICENSE](../LICENSE) dosyasına ve sürümdeki üçüncü taraf bildirimlerine bakın.
