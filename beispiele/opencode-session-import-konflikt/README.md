# OpenCode-Import: Exitcode und tatsächliche Zielsitzung

Die Probe startet die echte OpenCode-CLI und den echten lokalen OpenCode-Server
in einem jeweils neuen temporären Verzeichnis. Sie benötigt weder Modell noch
Provider-Key und verwendet ausschließlich künstliche IDs und Nachrichten.

## Voraussetzungen und Start

- Python 3.12 (Standardbibliothek), Linux x64.
- Die offizielle CLI [v2.6.7](https://github.com/anomalyco/opencode/releases/tag/v2.6.7)
  aus dem Release-Asset `opencode-linux-x64.tar.gz`.
  Der geprüfte Archiv-SHA256 ist
  `528ca8f31e1260ac12e3a1898227637fec5254fd0286f0b56dbe740b8ba87217`.
  Prüfe die Datei vor dem Entpacken; der Versuch installiert nichts systemweit.
- `opencode --version` muss `opencode v2.6.7` anzeigen.
- Genügend freier normaler Dateispeicher und erlaubter lokaler Loopback-Verkehr.

```sh
python3 probe.py /absoluter/pfad/zu/opencode > actual.json
diff -u expected.json actual.json
```

Optionales zweites Argument: ein beschreibbarer Elternordner für das neue
temporäre Versuchsumfeld. Das Skript setzt ein isoliertes HOME/XDG/TMPDIR,
übergibt keine geerbten Provider-Schlüssel und startet nur einen eigenen Server
an 127.0.0.1. Die dokumentierten Schalter für Telemetrie, Auto-Updates und
Modelllistenabruf werden deaktiviert; keine Netzwerkisolation durch einen
Sandbox-Test behauptet. Ein künstliches lokales Passwort dient nur dieser Probe.
Nach den Prüfungen wird der eigene Prozess beendet und ausschließlich das
neu erzeugte temporäre Verzeichnis entfernt.

## Erwarteter Befund

Fünf Fälle: erfolgreiches Anlegen und Exportieren, vorhandene Session-ID mit
abweichendem Inhalt, neue Session-ID mit vorhandener Message-ID, im Import
doppelte Message-ID und frische IDs als Positivkontrolle. Im Konfliktfall kann
der CLI-Prozess erfolgreich enden, während der API-Fehler differenziert ist.
Die neue Zielsitzung ist in zwei Fällen nicht vorhanden (404). Die ursprüngliche
Nachricht und der Titel bleiben in diesen Fällen unverändert.

Der Erfolg der Positivkontrolle mit einer künstlichen User-Nachricht ist keine
allgemeine Anleitung zum Umnummerieren komplexer Transkripte. Nicht geprüft:
laufende Turns, Kind-Sitzungen, verschachtelte Referenzen, Asset-/Datei-Restore,
Freigaben, tatsächlicher Provideraufruf, konkurrierende Imports oder ein
Prozess-/Crash-Wiederanlauf. Siehe die
[Versionseinordnung im OpenCode-Artikel](../../wissen/opencode/einstieg.md#praxisprobe-exitcode-0-ist-kein-sitzungsimportnachweis).
