# 🌡️ haze-sensors

[🇬🇧 English](../README.md)

**Windows bilgisayarın sıcaklık, yük, bellek ve disk değerlerini kendi uygulamanız için okur.**

Kendi uygulamanızda bilgisayarın ne kadar ısındığını göstermek istiyorsunuz ama her sensör ayrı dilden konuşuyor. Bu paket sayıları tek ve düzgün bir biçimde verir.

> 🚧 **Yapım aşamasında: burada henüz kod yok.** İlk hâli kendi evimde çalışıyor, sizin de kurabileceğiniz bir şeye
> dönüştürüyorum.

## Kimin işine yarar?

- Widget, gösterge paneli ya da yayın ekranı yazıyorsanız
- Bilgisayar fazla ısınmadan uyarı almak istiyorsanız
- Birkaç makineden ölçüm topluyorsanız

## Nasıl görünecek

```text
CPU sıcaklığı   62 °C    10:41:07
GPU yükü        % 38     10:41:07
Pompa hızı      sensör yok
```

## Nasıl davranacak

- Her değeri kaynağı, birimi ve zamanıyla verir.
- Sensör yoksa uydurma bir sıfır göstermez, olmadığını söyler.
- Yalnızca okur: fanlara ve ayarlara dokunmaz.

Kullanılan teknoloji: .NET

Kod, lisansı ve kurulum rehberi birlikte gelecek. Şu durumu da kapsasın dediğiniz bir şey varsa issue açın, Türkçe
olur.

Diğer projeler ve videolar: [yarimbyte](https://github.com/yarimbyte) · [YouTube](https://www.youtube.com/@yarimbyte) · [Instagram](https://www.instagram.com/yarimbyte)
