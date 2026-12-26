# TouchDeck

**A customizable Windows control deck for touchscreens, mice and pen input.**

TouchDeck is an independent hobby project for controlling your PC, applications and games from a customizable deck. You can use an additional touchscreen, a regular monitor, or a graphics tablet that produces supported Windows pointer/mouse input.

**Current version: 2.2 Beta · Windows 10/11 · English / Deutsch**

[Deutsch](#deutsch) · [Getting started](#getting-started) · [Build from source](#build-from-source) · [Feedback](#feedback) · [Security notes](#security-and-privacy)

> **Beta / unsigned software:** The current executables do not have a digital code signature. Windows SmartScreen or antivirus software may display warnings. Review the source and verify the download before deciding whether to test it. Do not disable your security software.

## What TouchDeck can do

| Category | Features |
|---|---|
| Deck & editor | Custom buttons, drag-and-drop layout, folders, pages, icons, profiles, profile import/export |
| Automation | Keyboard shortcuts, macros, conditions, variables, macro library, automatic profile switching, optional global hotkeys and schedules |
| Audio & media | Windows volume mixer, microphone controls, media keys, YouTube web player, optional EQ integration |
| System | Hardware readings, FPS where available, network throughput, manual ping, storage and uptime |
| Tools | Countdown timers, stopwatch, local WAV soundboard, customizable clock |
| Design | Wallpapers and GIFs, transparency, presets and individual tile designs |
| Localization | Automatic Windows display-language detection, English/German override, built-in help |

Most core features run with native Windows components and do not require additional downloads. Some integrations need a compatible device, application or driver; system-wide EQ requires optional Equalizer APO, browser media requires an internet connection, and hardware/FPS measurements depend on available sensor sources. Some games restrict synthetic keyboard input.

## Getting started

1. Download the beta tester executable from the project's release section **when a release is available**, or build it yourself from this repository.
2. Close any running TouchDeck instance before launching it.
3. Use **Settings → General → Open editor** or double-click the tray icon.
4. Create your own buttons, pages and profiles and select **Apply**.
5. To switch the interface language, choose **Settings → General → Language** and restart TouchDeck. Personal names and existing macro data remain unchanged.

The tester executable starts with an empty deck on first launch, unless a previous tester configuration exists. The normal executable uses the normal configuration. They store settings separately under the current user's AppData:

- Normal: `%APPDATA%\TouchDeck`
- Tester: `%APPDATA%\TouchDeck-Tester`

Only import profiles that you trust: profile actions can include program launches and keyboard input.

## Build from source

The repository includes C# source, Windows PowerShell build scripts and the bundled local HTML/JavaScript media controls. There is no separate package manager step.

### Requirements

- Windows 10 or Windows 11 with the required .NET Framework 4.x components
- The Windows .NET Framework C# compiler and Windows Media/Foundation metadata
- Windows PowerShell or compatible PowerShell

From the repository folder in PowerShell:

```powershell
& .\Build.ps1
```

If PowerShell policy blocks the script, inspect it and follow your Windows policy rather than disabling protection system-wide. The build script targets the native Windows Framework C# compiler. It produces:

- `TouchDeck-2.2.exe` — normal build
- `TouchDeck-Tester-2.2.exe` — clean tester build

Run the included automated self-tests without using your normal profile directory:

```powershell
$qa = Join-Path $PWD 'QA'
$p = Start-Process -FilePath '.\TouchDeck-Tester-2.2.exe' -ArgumentList @('--self-test', ('"' + $qa + '"')) -PassThru -Wait
$p.ExitCode
```

The scripts build the current source, not a byte-for-byte reproduction of an existing unsigned executable. Device-dependent behavior must be evaluated on actual hardware.

### Repository structure

- `*.cs` — native Windows application, model, UI, integrations and tests
- `Build.ps1` — compiler invocation for both executables
- `YouTube-Player*/` — bundled local web player resources
- `YouTube-Connector*/` — optional browser connector resources
- `HILFE.txt` / `HELP.en.txt` — integrated help
- `CHANGELOG.txt` / `CHANGELOG.en.txt` — release history

## Security and privacy

TouchDeck needs Windows APIs for many of its functions: media and volume control, window and process detection, user-configured keyboard macros and optional hardware metrics. It also writes local configuration and bundled resources to the current user's AppData directory.

Optional integrations may communicate with the loopback interface or their configured service. This includes the web player/connector, BeamNG telemetry, YouTube metadata, an explicitly configured update source, and a user-requested network ping. Update checks and automatic external macro triggers are disabled by default.

Windows startup is opt-in and uses the current user's Run registry key. The 2.2 source contains no direct scheduled-task creation/deletion or direct `IsDebuggerPresent` call. This is a source-level observation, not a blanket statement about all behavior of Windows, .NET Framework, third-party components, or security scanner results.

Read [SECURITY.md](SECURITY.md) for additional information. This beta is not independently security audited, and a code signature alone would not prove it is free of defects.

## Feedback

I'm looking for real-world feedback before the next release. Please open a GitHub issue with:

- Your Windows version, TouchDeck version and supported input device
- What you were trying to do and what happened
- Reproduction steps and expected behavior
- Feature ideas or usability suggestions

Please remove private paths, device information, tokens and personal profile data from any public diagnostic attachments. Use the issue templates for bug reports and feature requests.

## Source availability

The source is publicly visible for transparency and review. **No open-source license is currently granted.** Publication does not itself grant permission to redistribute, modify or commercially reuse the code. See [NOTICE.md](NOTICE.md).

TouchDeck is an independent project. It is not affiliated with or endorsed by Elgato, Microsoft, YouTube or any game developer.

---

## Deutsch

TouchDeck ist ein eigenständiges, natives Windows-Programm, mit dem sich ein zusätzliches Touchdisplay als individuell konfigurierbares Steuerdeck für PC, Spiele und Anwendungen nutzen lässt. Auch eine Maus oder ein Stift mit unterstützter Windows-Zeigereingabe kann verwendet werden.

**Version 2.2 Beta:** eigene Buttons, Makros, Profile, Profilwechsel, Audio-Mixer, Mediensteuerung, integrierte System- und Netzwerktools, Uhr, Soundboard und individuelle Designs. Die Oberfläche unterstützt Deutsch und Englisch und erkennt standardmäßig die Windows-Anzeigesprache. Eine manuelle Auswahl befindet sich unter **Einstellungen → Allgemein → Sprache** und wird nach einem Neustart von TouchDeck übernommen.

Die normalen Kernfunktionen benötigen keine zusätzlichen Downloads. Optionale Integrationen, etwa systemweiter Equalizer, YouTube und manche FPS-/Sensorquellen, können weitere Voraussetzungen haben.

**Wichtig:** Das Programm befindet sich in der Beta-Phase und ist noch nicht digital signiert. Windows kann beim Start eine Sicherheitswarnung anzeigen. Prüft den Download und den Quellcode selbst; schaltet dafür keine Sicherheitssoftware ab.

Ich suche Tester, die mir ehrliche Erfahrungsberichte, Fehlerbeschreibungen, Verbesserungsvorschläge und Feature-Ideen geben. Fehler und Vorschläge können über die GitHub-Issues gemeldet werden. Bitte keine persönlichen Profile oder Zugangsdaten veröffentlichen.

Zum Kompilieren im Quellcode-Ordner unter PowerShell `& .\Build.ps1` ausführen. Die Tester-Version startet mit leerem Profil, sofern noch keine Tester-Konfiguration besteht. Bestehende Benutzerdaten der normalen Version werden getrennt gespeichert.

Der Quellcode ist öffentlich zur Einsicht verfügbar, zunächst ohne Open-Source-Lizenz.
