# Vela Player

[简体中文](../README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Español](README.es.md) · [Français](README.fr.md) · **Deutsch** · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md)

Ein Mediaplayer für Windows nach dem Vorbild von [IINA](https://github.com/iina/iina): libmpv übernimmt die Wiedergabe, die Oberfläche ist in C# / Avalonia geschrieben. Quellcode von IINA wird nicht verwendet.

## Installation

Führen Sie `VelaSetup-<Version>.exe` aus. Benötigt Windows 10 (2004) 64 Bit oder neuer. Weder .NET noch Administratorrechte sind erforderlich.

- Wird standardmäßig unter `%LOCALAPPDATA%\Programs\Vela` installiert. Einstellungen und Wiedergabeverlauf liegen in `%APPDATA%\Vela`; sie bleiben bei Updates erhalten, und bei der Deinstallation können Sie wählen, ob sie gelöscht werden.
- **Standardplayer**: Das Installationsprogramm registriert alle Audio- und Videoformate. Lassen Sie auf der letzten Seite „Vela als Standardplayer verwenden (öffnet die Einstellungen)“ aktiviert, um die Windows-Seite „Standard-Apps“ zu öffnen, und wählen Sie dort „Als Standard festlegen“ oder Vela für jedes Format. Windows erlaubt Programmen diesen Schritt nicht. Später erreichen Sie die Seite über Einstellungen → Allgemein → Standardplayer.
- **Videominiaturen**: Nach der Installation zeigt der Explorer ab der Ansicht „Mittelgroße Symbole“ ein Bild aus jedem Video statt eines Symbols. Vela dekodiert die Bilder selbst, daher funktionieren auch rmvb, flv und andere. Falls sich nichts ändert, prüfen Sie, ob unter Ordneroptionen → Ansicht „Immer Symbole statt Miniaturansichten anzeigen“ deaktiviert ist.
- **Updates**: Vela fragt einmal täglich bei GitHub nach neuen Versionen, und Sie entscheiden über die Installation. Das heruntergeladene Installationsprogramm wird per SHA-256 geprüft und bei Abweichungen nicht ausgeführt. Abschalten lässt sich das unter Einstellungen → Allgemein → Updates; manuell suchen Sie im Menü mit „Nach Updates suchen…“.
- Unbeaufsichtigte Installation: `VelaSetup-<Version>.exe /S`. Unbeaufsichtigte Deinstallation: `Uninstall.exe /S`.
- Für Videoseiten legen Sie die `yt-dlp.exe` von [yt-dlp](https://github.com/yt-dlp/yt-dlp) in den Programmordner oder in PATH.
- Ein installierter Grafiktreiber ist nötig: libmpv benötigt dessen `vulkan-1.dll`. Fehlt sie, meldet Vela das beim Start.
- Das Programm ist nicht signiert, daher kann SmartScreen beim ersten Start warnen.

## Funktionen

| Kategorie | Details |
|---|---|
| Öffnen | Dateien, Ordner, URLs, Drag-and-drop, Befehlszeile, Einzelfenstermodus, Standardplayer |
| Wiedergabe | Fortsetzen, Verlauf, Kapitel, A-B-Schleife, Datei/Liste wiederholen, Zufallswiedergabe, Einzelbilder, Tempo 0,25–4×, zu Zeitpunkt springen |
| Oberfläche | Verschiebbare schwebende oder untere Steuerleiste, automatisches Ausblenden, Miniaturvorschau auf der Zeitleiste, Bild im Bild, Musikmodus, immer im Vordergrund, Vollbild |
| Sprachen | 简体中文, 繁體中文, English, 日本語, 한국어, Español, Français, Deutsch, Português (Brasil), Русский; standardmäßig wie das System |
| Video | Hardware-Dekodierung, Seitenverhältnis, Zuschneiden, Drehen, Spiegeln, Deinterlacing, Helligkeit/Kontrast/Sättigung/Gamma/Farbton, Screenshots |
| Audio | Mehrere und externe Spuren, Ausgabegerät, Verzögerung, 10-Band-Equalizer mit Vorgaben |
| Untertitel | Eingebettet/extern, zwei gleichzeitig, Verzögerung, Position, Stil, Kodierung, Onlinesuche (OpenSubtitles, assrt; eigener API-Schlüssel nötig) |
| Erweitert | Eigene Tastenkürzel, Audio-/Videofilter, Medieninformationen, Protokoll, mpv.conf und Lua/JS-Skripte, Mediensteuerung des Systems (SMTC) |

Im Vergleich zu IINA nicht enthalten: das JavaScript-Plug-in-System, Browsererweiterungen, Touch Bar / Force Touch, Zuschneiden per Mausauswahl und direkte HDR-Ausgabe.

## Wichtige Tastenkürzel

`Leertaste` Wiedergabe/Pause · `←/→` 5 Sekunden · `↑/↓` Lautstärke · `F`/Doppelklick Vollbild · `[`/`]` Tempo · `,`/`.` Einzelbild · `Ctrl+L` A-B-Schleife · `Ctrl+S` Screenshot · `Ctrl+P` Wiedergabeliste · `Ctrl+E` Videoeinstellungen · `Ctrl+Shift+P` Bild im Bild · `Ctrl+M` Musikmodus · `Ctrl+,` Einstellungen

`Ctrl` entspricht der Taste Strg. Alle Kürzel lassen sich unter Einstellungen → Tastenkürzel ändern. Ein Befehl kann eine Player-Aktion sein, die mit `@` beginnt, oder ein beliebiger mpv-Befehl.

## Befehlszeile

```
Vela.exe [Datei oder URL…] [--append] [--new-window] [--cmd=Befehl]
```

`--cmd` wird an das bereits geöffnete Fenster gesendet, zum Beispiel `Vela.exe "--cmd=cycle pause"`.

## Erstellen und Entwickeln

Siehe die [englische Anleitung](README.en.md#building).

## Lizenz

Vela wird unter [GPL-3.0](../LICENSE) veröffentlicht. Die mitgelieferte `libmpv-2.dll` stammt von [shinchiro/mpv-winbuild-cmake](https://github.com/shinchiro/mpv-winbuild-cmake) und ist ein GPL-Build; auch bei der Weitergabe gilt die GPL, einschließlich der Bereitstellung des Quellcodes. Die Symbole stammen aus Material Icons (Apache-2.0).
