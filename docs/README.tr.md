# 🌡️ haze-sensors

[🇬🇧 English](../README.md)

Windows bilgisayarın ya da Apple işlemcili Mac'in sıcaklık, yük, bellek, fan ve disk değerlerini terminalde gösterir.

![İşlemci, iki ekran kartı ve belleğin ölçümlerini gösteren terminal ekranı](images/dashboard.png)

Yalnızca okur: fan ya da başka bir ayarı değiştirmez, hesap istemez, internete bağlanmaz.

## Kimin işine yarar?

- Oyun oynarken ya da çalışırken bilgisayarının ne kadar ısındığını görmek isteyenler
- Büyük bir izleme programı kurmadan değerleri terminalde görmek isteyenler
- Kendi programını yazan ve bu değerlere ihtiyaç duyanlar

## Windows

[HazeSensors.exe](https://github.com/yarimbyte/haze-sensors/releases/latest/download/HazeSensors.exe) dosyasını indirip açın.
Kurulum yoktur. Dosya imzasız olduğu için Windows ilk açılışta onay isteyebilir.

Hangi değerlerin göründüğü bilgisayara bağlıdır. Birçok sıcaklık ve fan hızı için [PawnIO](https://pawnio.eu/) sürücüsü ve
programın yönetici olarak açılması gerekir. Sürücü pakete dahil değildir.

## Mac

Apple işlemcili Mac'ler içindir (M1 ve sonrası). Bu komut uygulamayı `haze-sensors` klasörüne indirir ve açar:

```sh
curl -fL https://github.com/yarimbyte/haze-sensors/releases/latest/download/HazeSensors-mac.tar.gz | tar xz && ./haze-sensors/HazeSensors
```

Sonraki açılışlar için `./haze-sensors/HazeSensors` yeterlidir. Yönetici şifresi istemez.

Uygulamada Apple imzası yoktur. Tarayıcıdan indirirseniz macOS ilk açılışı engeller. Sistem Ayarları, Gizlilik ve
Güvenlik bölümünde bir kez "Yine de Aç" deyin.

## Kullanım

| Tuş | Ne yapar |
|---|---|
| **Tab** | Bütün değerleri gösterir |
| **PgUp / PgDn** | Sayfayı değiştirir |
| **Q** | Kapatır |

`HazeSensors --once` tek ölçüm yazar ve kapanır. Okunamayan değer çizgiyle gösterilir.

## Kendi programınızda

.NET 10 içindir. [Sürüm sayfasından](https://github.com/yarimbyte/haze-sensors/releases/latest) `Haze.Sensors.0.3.0.nupkg`
dosyasını proje dosyanızın yanındaki `packages` klasörüne indirin ve projeye şunu ekleyin. Mac'te hedef `net10.0` olur:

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

using ISensorSource source = new WindowsSensors(); // Mac'te: new MacSensors()
foreach (var device in source.Read().Devices)
    foreach (var reading in device.Sensors)
        Console.WriteLine($"{device.Name} {reading.Name}: {reading.Value} {reading.Unit}");
```

Okunamayan değerde `Value` `null` olur. Kendi asistanımız da bilgisayarını bu kütüphaneyle okuyor.

## Kendiniz derleyin

.NET 10 SDK ile. Mac'te `Windows` yerine `Mac` yazın:

```sh
git clone https://github.com/yarimbyte/haze-sensors.git
cd haze-sensors
dotnet test tests/Haze.Sensors.Tests.csproj -c Release
dotnet publish src/Terminal/Terminal.csproj -c Release -p:PublishProfile=Windows -o out/release
```

## Bilmekte fayda var

- Windows 11 bilgisayarda ve M4 MacBook Pro'da denendi. Intel işlemcili Mac'ler desteklenmez.
- Apple sıcaklık okumak için belgelenmiş bir yol sunmuyor. Uygulama belgesiz sistem çağrıları kullanır, bir macOS
  güncellemesinden sonra sıcaklıklar çizgiye dönebilir.
- "SoC Max" çipteki en sıcak sensördür. macOS hangi sensörün hangi çekirdeğe ait olduğunu söylemez.

## Katılım

Hata bulduysanız ya da fikriniz varsa Türkçe ya da İngilizce issue açın. Değişenler [CHANGELOG.md](../CHANGELOG.md)
dosyasında. Lisans [Apache License 2.0](../LICENSE). Windows'taki değerler
[LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) ile okunur (MPL-2.0). İçindeki her
parçanın lisansı sürüm sayfasındadır.

Diğer projeler ve videolar: [yarimbyte](https://github.com/yarimbyte) · [YouTube](https://www.youtube.com/@yarimbyte) · [Instagram](https://www.instagram.com/yarimbyte)
