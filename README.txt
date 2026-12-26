Sprache: Einstellungen > Allgemein > Sprache. System (automatisch), Deutsch oder English. Aenderung gilt beim naechsten Start; Profile und Makros bleiben unveraendert.

TouchDeck 2.2 Beta - neue Funktionen
====================================

Einzelne EXE, kein Installer oder zusaetzlicher Download fuer den Kern.
Unterstuetzt Windows 10/11 mit den Windows-Systemkomponenten.

TouchDeck-Tester-2.2.exe: Leerer Start mit Desktop / Start, ohne persoenliche Profile,
Makros, Design, Sounddateien, YouTube-Konto oder Autostart. Einstellungen liegen
getrennt unter %APPDATA%\TouchDeck-Tester. Beim ersten Start werden nur mitgelieferte
Programmressourcen entpackt. Nach dem ersten Bearbeiten werden Testprofile gespeichert.
TouchDeck-2.2.exe: Normale Version; verwendet %APPDATA%\TouchDeck und migriert
vorhandene Profile. Vor der Migration wird config-v2.0-backup.xml angelegt.
Die beiden EXEs nicht gleichzeitig starten. Vorherige Version zuerst beenden.

Start: In den Einstellungen den Editor oeffnen (oder Tray-Symbol doppelt anklicken).
Im Editor unter 2.2 Werkzeuge: Erweiterte Optionen, Makro-Bibliothek, Buttons suchen.
Neue Live-Widgets: Uhr, CPU, RAM, GPU, GPU-/CPU-Temperatur, FPS, Volume, Mic, Media.
Messwerte werden nur angezeigt, wenn Windows bzw. vorhandene Messquellen sie liefern.
Globale Leiste: maximal sechs normale Tap-Buttons; Profil- und Fensterregeln,
letzte Seite wiederherstellen, Ordner nach erfolgreichem Makro verlassen.

Makros: IfProcessRunning, IfVariableEquals, Else, EndIf, SetVariable,
TextTemplate ({date}, {time}, {process}, {var:name}), RunPreset, CancelMacro.
Globale Hotkeys und taegliche Zeitplaene sind standardmaessig ausgeschaltet und
muessen bewusst aktiviert werden. Sie unterstuetzen Audio/Medien/Logik und Wartezeiten,
nicht unbeaufsichtigte Tastatureingaben, Programmstarts oder Spielmakros.
Stopp / Verlauf am unteren Rand: laufende Makros abbrechen; letzte 100 Aktionen
in dieser Sitzung ansehen.

Tools: drei Countdown-Timer, Stoppuhr und Rundenzeiten; lokaler Netzwerkdurchsatz,
manueller Ping (sendet ICMP an selbst eingegebenes Ziel); CPU, RAM, Laufwerke und
Systemlaufzeit; Soundboard mit eigener lokaler PCM-WAV-Datei (8/16 Bit, max. 3 Minuten
und 32 MiB), Trim und Lautstaerke. Soundboard spielt ueber normalen Windows-Ausgang,
nicht ueber ein virtuelles Mikrofon. Keine mitgelieferten Sounds.

Bestehende Funktionen aus 2.0 bleiben erhalten: Mediensteuerung, Audiomixer,
Editor, Profilimport, Programme, Design, Uhr, YouTube und vorhandene Spiel-Optionen.
Ausnahmen: systemweiter EQ benoetigt weiterhin optional Equalizer APO; YouTube
benoetigt Internet/Browser und der alte Connector optional eine Browsererweiterung.
Hardware-Sensoren und FPS sind von den verfuegbaren Windows-/Hardwarequellen abhaengig.
Keine zusaetzliche Software ist fuer die neuen 2.1-Kernfunktionen noetig.
Beta: Bitte testen; nicht alle Feature-Wuensche sind bereits umgesetzt.
