# Vela Player

**English** · [简体中文](docs/README.zh.md) · [繁體中文](docs/README.zh-Hant.md) · [日本語](docs/README.ja.md) · [한국어](docs/README.ko.md) · [Español](docs/README.es.md) · [Français](docs/README.fr.md) · [Deutsch](docs/README.de.md) · [Português (Brasil)](docs/README.pt-BR.md) · [Русский](docs/README.ru.md)

A media player for Windows, designed after [IINA](https://github.com/iina/iina): libmpv handles playback, and the interface is written in C# / Avalonia. It does not use any IINA source code.

## Installation

Run `VelaSetup-<version>.exe`. Requires 64-bit Windows 10 (2004) or later. Neither .NET nor administrator rights are needed.

- Installs to `%LOCALAPPDATA%\Programs\Vela` by default. Settings and playback history are kept in `%APPDATA%\Vela`; upgrades preserve them, and the uninstaller asks whether to delete them.
- **Default player**: the installer registers all audio and video formats. Leave “Make Vela the default player (opens Settings)” checked on the last page to open the Windows Default apps page, then choose “Set default” or select Vela for each format. Windows does not let a program do this for you. You can return to it later from Settings → General → Default player.
- **Video thumbnails**: after installation, Explorer shows a frame of each video instead of an icon in the Medium icons view and larger. Vela decodes the frames itself, so rmvb, flv and others work too. If nothing changes, make sure “Always show icons, never thumbnails” is unchecked in Folder Options → View.
- **Updates**: Vela checks GitHub for a new version once a day and lets you decide whether to install it. The downloaded installer is verified with SHA-256 and is not run if it does not match. Turn this off in Settings → General → Updates, or check manually with “Check for updates…” in the menu.
- Silent install: `VelaSetup-<version>.exe /S`. Silent uninstall: `Uninstall.exe /S`.
- To play from video sites, put `yt-dlp.exe` from [yt-dlp](https://github.com/yt-dlp/yt-dlp) in the program folder or in PATH.
- A working graphics driver is required: libmpv depends on the driver's `vulkan-1.dll`. Vela tells you at startup if it is missing.
- The program is not code-signed, so SmartScreen may show a warning the first time you run it.

## Features

| Category | Details |
|---|---|
| Opening | Files, folders, URLs, drag and drop, command line, single-window mode, default player |
| Playback | Resume, history, chapters, A-B loop, file/list loop, shuffle, frame stepping, 0.25–4× speed, jump to time |
| Interface | Movable floating or bottom controller, auto-hide, seek bar thumbnails, picture-in-picture, music mode, always on top, full screen |
| Languages | 简体中文, 繁體中文, English, 日本語, 한국어, Español, Français, Deutsch, Português (Brasil), Русский; follows the system by default |
| Video | Hardware decoding, aspect ratio, crop, rotation, mirroring, deinterlacing, brightness/contrast/saturation/gamma/hue, screenshots |
| Audio | Multiple and external tracks, output device, delay, 10-band equalizer with presets |
| Subtitles | Embedded/external, dual subtitles, delay, position, style, encoding, online search (OpenSubtitles, assrt; your own API key required) |
| Advanced | Custom shortcuts, audio/video filters, media information, log, mpv.conf and Lua/JS scripts, system media controls (SMTC) |

Not included, compared with IINA: its JavaScript plugin system, browser extensions, Touch Bar / Force Touch, drag-to-select cropping and HDR passthrough.

## Common shortcuts

`Space` play/pause · `←/→` 5 seconds · `↑/↓` volume · `F`/double-click full screen · `[`/`]` speed · `,`/`.` frame step · `Ctrl+L` A-B loop · `Ctrl+S` screenshot · `Ctrl+P` playlist · `Ctrl+E` video settings · `Ctrl+Shift+P` picture-in-picture · `Ctrl+M` music mode · `Ctrl+,` settings

All of them can be changed in Settings → Key bindings. A command can be a player action starting with `@` or any mpv command.

## Command line

```
Vela.exe [file or URL…] [--append] [--new-window] [--cmd=command]
```

`--cmd` is sent to the window that is already open, for example `Vela.exe "--cmd=cycle pause"`.

## Building

1. Install the .NET SDK 10, NSIS 3 and mingw-w64 (on macOS: `brew install makensis mingw-w64`).
2. Download `mpv-dev-x86_64-*.7z` from [shinchiro/mpv-winbuild-cmake](https://github.com/shinchiro/mpv-winbuild-cmake/releases) and put its `libmpv-2.dll` in `native/win-x64/`.
3. Run `scripts/build-windows.ps1` on Windows or `scripts/build-windows.sh` on macOS/Linux. This creates `dist/VelaSetup-<version>.exe`.

The tests need libmpv and ffmpeg: `dotnet test tests/Vela.Tests`. To develop on macOS, run `brew install mpv ffmpeg`, then `dotnet run --project src/Vela -f net10.0`.

## Code layout

- `src/Vela/Mpv` libmpv bindings
- `src/Vela/Core` playback core, settings, history, thumbnails, online subtitles (independent of the UI)
- `src/Vela/Controls` video rendering and seek bar controls
- `src/Vela/Views` windows and panels
- `shellext` Explorer thumbnail extension (C++)
- `src/Vela/Lang` translations, keyed by the English text; Simplified Chinese and English live in the code as `L.T("中文", "English")`. To add a language, add a JSON file and register it in `Core/L.cs`
- `installer` installer script (NSIS)
- `src/Vela/Platform` single instance, file associations, sleep prevention, system media controls
- `docs` this README in other languages

## License

Vela is released under [GPL-3.0](LICENSE). The bundled `libmpv-2.dll` comes from [shinchiro/mpv-winbuild-cmake](https://github.com/shinchiro/mpv-winbuild-cmake) and is a GPL build; redistributing it must also comply with the GPL, including providing the source code. Icons are from Material Icons (Apache-2.0).
