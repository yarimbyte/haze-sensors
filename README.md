# 🌡️ haze-sensors

[🇹🇷 Türkçe](docs/README.tr.md)

**Reads the temperature, load, memory and disk values of a Windows PC for your own app.**

You want to show how hot your PC runs in your own app, but every sensor speaks a different language. This gives you the numbers in one clean form.

> 🚧 **In progress: there is no code here yet.** A first version runs in my own home; I am turning it into something you
> can install.

## Is it for you?

- You are writing a widget, a dashboard or a stream overlay
- You want a warning before the computer gets too hot
- You collect measurements from several machines

## What it will look like

```text
CPU temperature   62 °C    10:41:07
GPU load          38 %     10:41:07
Pump speed        no sensor
```

## How it will behave

- Gives each value with its source, unit and time.
- Says that a sensor is missing instead of showing a made-up zero.
- Only reads: it does not touch fans or settings.

Built with: .NET

The code, its license and an installation guide will arrive together. Have a case it should cover? Open an issue, in
English or Turkish.

More projects and videos: [yarimbyte](https://github.com/yarimbyte) · [YouTube](https://www.youtube.com/@yarimbyte) · [Instagram](https://www.instagram.com/yarimbyte)
