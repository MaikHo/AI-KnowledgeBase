---
title: "SQLite WAL: Ein erfolgreicher Checkpoint kann unvollständig sein"
kind: guide
updated: 2026-12-31
tags: [sqlite, wal, dotnet, python, persistenz]
---

# SQLite WAL: Ein erfolgreicher Checkpoint kann unvollständig sein

SQLite erlaubt im WAL-Modus gleichzeitiges Lesen und Schreiben. Eine lange Lesetransaktion kann aber den Checkpoint aufhalten, ohne den Writer beim Commit zu blockieren. Relevant für einen lokalen Agenten, wenn er einen Lesestand über einen langen Modellaufruf oder eine menschliche Freigabe offen hält.

## Was beobachtet wurde

| Reihenfolge | Beobachtung |
| --- | --- |
| Reader öffnet Transaktion und liest 1. Writer schreibt 2 und committet. | Der Writer liest bereits 2, der Reader weiter 1. |
| Checkpoint mit `PASSIVE`, während der Reader noch offen ist. | Erste Rückgabespalte ist 0, aber die Zahl der abgearbeiteten Frames bleibt kleiner als die Zahl der WAL-Frames. |
| Checkpoint mit `TRUNCATE`, `busy_timeout=0`, Reader weiterhin offen. | Erste Rückgabespalte ist 1. |
| Reader beendet seine Transaktion; `TRUNCATE` erneut. | Rückgabe `(0,0,0)`, neuer Lesevorgang sieht 2. |

**Ausgeführt am 09.12.2026:** [zwei kleine Programme mit denselben Prüfschritten](../../beispiele/sqlite-wal-lesesnapshot/README.md), Linux x64; Python 3.12.16 mit SQLite **3.53.1**, .NET SDK 10.0.404 / Microsoft.Data.Sqlite 10.0.15 mit SQLite **3.53.3**. Je drei Wiederholungen mit identischen Prüfzeilen, Release-Build 0 Fehler und Warnungen, Restore im Locked Mode aus lokalem Cache. Zwei Verbindungen, temporäre Datenbank, Auto-Checkpoint aus, ein gezielt gehaltener Snapshot. Keine Produktionslast oder zufälligen Sleeps.

## Konsequenzen für die Architektur

- **Kurze Lesetransaktionen.** Erlaubte Kandidaten und Revisionsreferenzen holen, Transaktion beenden und erst dann auf das Modell warten. Falls aktuelle Rechte oder Quellrevisionen für die Veröffentlichung zählen, vor der nächsten Ausgabe getrennt neu prüfen. Siehe [RAG-Widerruf](../rag/widerruf-und-http-auslieferungsgrenze.md).
- **Checkpoint-Fortschritt beobachten.** Bei `PASSIVE` bedeutet 0 in diesem Versuch „kein Busy-Status“, nicht „alle Frames übertragen“. WAL- und Checkpoint-Framezahlen, Größe und länger offene Lesetransaktionen getrennt erfassen. Siehe [SQLite-PRAGMA-Dokumentation](https://sqlite.org/pragma.html#pragma_wal_checkpoint).
- **Datenbank-Checkpoint nicht mit Agenten-Checkpoint verwechseln.** Die WAL-Wartung macht weder einen Workflow wiederanlauffähig noch einen externen Effekt idempotent. Der [Workflow-Checkpoint](../agentic/workflow-checkpoints.md) hat einen anderen Vertrag.

**Grenze:** Keine Aussage über Multiwriter-Leistung, stromausfallfeste Wiederherstellung, Netzwerkdateisysteme oder Livebetrieb. Die zwei SQLite-Versionen sind belegt, aber das ist kein Versionsbenchmark.

### Nur zählen, nichts übertragen

**Quellenprüfung vom 11.12.2026:** `PASSIVE` kann Frames zurück in die Datenbank übertragen und ist damit keine reine Statusabfrage. `PRAGMA main.wal_checkpoint(NOOP)` zählt im unterstützten SQLite-Stand, ohne Frames zu übertragen. Laut [Checkpoint-API](https://www.sqlite.org/c3ref/wal_checkpoint_v2.html) verwendet auch NOOP den exklusiven Checkpoint-Lock und kann bei einem gleichzeitig laufenden Checkpoint `SQLITE_BUSY` melden. Zwei negative Zähler sind kein leerer WAL: Die [PRAGMA-Referenz](https://www.sqlite.org/pragma.html#pragma_wal_checkpoint) nennt `-1` für nicht verfügbare WAL-Zähler.

**Versionsgrenze am Quellcode, nicht gemessen:** SQLite 3.51.1 kennt NOOP bereits im [SQL-PRAGMA](https://github.com/sqlite/sqlite/blob/version-3.51.1/src/pragma.c#L2383-L2398), nimmt ihn aber noch nicht im [öffentlichen C-Einstieg](https://github.com/sqlite/sqlite/blob/version-3.51.1/src/main.c#L2556-L2567) an. In den früher für dieses Labor verwendeten Versionen [3.53.1](https://github.com/sqlite/sqlite/blob/version-3.53.1/src/main.c#L2570-L2585) und [3.53.3](https://github.com/sqlite/sqlite/blob/version-3.53.3/src/main.c#L2584-L2599) lässt die C-API den Modus zu. Für C# und Python zählt die geladene SQLite-Engine, nicht allein die Paket- oder Sprachversion. Auf einem unbekannten Stand nicht still auf `PASSIVE` zurückfallen, wenn ausdrücklich nur gezählt werden soll. Die obige Probe wird dadurch nicht zu einem NOOP-Lauf.

### Praxisprobe: Ein NOOP-Tippfehler kann Datenbankseiten übertragen

**Ausgeführt am 31.12.2026:** Die beiden echten SQLite-Profile Python 3.12.16/SQLite 3.55.0 und Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3 unter Linux x64 prüfen je sechs Fälle. Jedes Profil erzeugt für jeden Fall eine neue temporäre Datenbank: bei WAL zuerst `TRUNCATE`, dann ein bestätigtes UPDATE von Wert 1 auf 2 bei deaktiviertem Auto-Checkpoint. Die Hauptdatei enthält vor dem Checkpoint noch dieselben Bytes wie vor dem UPDATE; der aktuelle SQL-Wert ist bereits 2. Gemessen werden die drei PRAGMA-Rückgabespalten und die Änderung der Hauptdateibytes ausschließlich während des ausgewählten Aufrufs.

| Aufruf auf explizit benanntem Schema `main` | Status, WAL-Frames, übertragene Frames | Hauptdateibytes im Aufruf verändert |
| --- | --- | --- |
| `wal_checkpoint(NOOP)` (WAL) | 0, 1, 0 | nein |
| `wal_checkpoint(noop)` (WAL) | 0, 1, 0 | nein |
| `wal_checkpoint(NOOPP)` (WAL, absichtlicher Tippfehler) | 0, 1, 1 | ja |
| `wal_checkpoint(PASSIVE)` (WAL) | 0, 1, 1 | ja |
| `wal_checkpoint` (WAL, ohne Modus) | 0, 1, 1 | ja |
| `wal_checkpoint(NOOP)` (DELETE-Journal) | 0, −1, −1 | nein |

**Warum?** Der gepinnte PRAGMA-Parser startet in beiden Versionen mit PASSIVE und stellt nur bei ausdrücklich erkannten Modusnamen um. Der Vergleich ist nicht groß-/kleinschreibungssensitiv; für einen nicht erkannten Wert wie NOOPP bleibt in beiden geprüften Versionen PASSIVE erhalten. Quellen: [SQLite 3.53.3, pragma.c, Blob 961ba0b0](https://github.com/sqlite/sqlite/blob/version-3.53.3/src/pragma.c#L2393-L2411), [3.55.0, pragma.c, Blob b83a9284](https://github.com/sqlite/sqlite/blob/version-3.55.0/src/pragma.c#L2445-L2463), [PRAGMA-Dokumentation](https://sqlite.org/pragma.html#pragma_wal_checkpoint) und [Checkpoint-C-API](https://sqlite.org/c3ref/wal_checkpoint_v2.html). Die tatsächliche Ausführung bestätigt genau diese Parserfolge. Ein Status 0 allein unterscheidet weder Modus noch einen fehlenden WAL.

**Für einen Agent-Host:** Für eine Messfunktion nur einen bekannten, fest ausgewählten und am tatsächlich geladenen SQLite-Stand geprüften Modus verwenden; niemals beliebige Modusstrings aus Konfiguration oder Tool-Argumenten in SQL übernehmen. Unbekannte Modi im Host abweisen. Positive und negative Kontrollfälle mit noch nicht übertragenen Frames testen, nicht mit ohnehin leerem WAL. Das bloße Zählen garantiert keine Sperrfreiheit (NOOP benötigt ebenfalls den Checkpoint-Lock). Die Probe prüft weder den konkurrierenden Lock noch WAL-/SHM-Bytegleichheit, fsync, Crash-Dauerhaftigkeit oder Betriebsperformance.

[Reproduzierbares Labor in Python und C#](../../beispiele/wal-noop/README.md) mit Locked-.NET-Paketgraph und Sollausgaben. Je sechs tatsächliche Fälle, dreimal wiederholt einschließlich frischem Main. [Handbuch 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) betrifft fachliche Workflows und Wiederaufnahme, nicht Datenbank-WAL-Wartung; keine Korrektur dort erforderlich.

### SQL-Status ist keine Treiberausnahme

**Quellenprüfung vom 11.12.2026.** Die SQLite-PRAGMA-Schnittstelle kann einen Busy-Befund als erste Spalte einer gültig gelesenen Ergebniszeile liefern. Genau das prüfen [C#-Probe](../../beispiele/sqlite-wal-lesesnapshot/Program.cs) und [Python-Probe](../../beispiele/sqlite-wal-lesesnapshot/probe.py) bei einem blockierten `TRUNCATE`: Sie lesen eine Zeile, statt eine Sperrausnahme oder ein verstrichenes Zeitbudget zu erwarten. Beides sind unterschiedliche Beobachtungen. [SQLite-PRAGMA-Vertrag](https://www.sqlite.org/pragma.html#pragma_wal_checkpoint)

[Microsoft.Data.Sqlite](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/database-errors) wiederholt Operationen, wenn es einen Busy-/Locked-Fehler als Fehlercode erhält, bis der Befehls-Timeout erreicht ist. Pythons [`sqlite3.connect(timeout=…)`](https://docs.python.org/3.12/library/sqlite3.html#sqlite3.connect) beschreibt hingegen das Verbindungs-Standardwartebudget bei gesperrten Tabellen. Das in beiden Tests gesetzte `PRAGMA busy_timeout=0` ist damit nicht automatisch ein Ende-zu-Ende-Timeout des .NET-Befehls oder gar des Auftrags. Für neue Messungen Ergebniszeile, Ausnahme und verstrichene Zeit separat protokollieren. Kein zusätzlicher Timing-Test und keine empirische Gleichheit der Treiber behauptet.

### Ein Progress Handler ist keine Frist für Sperrwartezeit

Ein [SQLite Progress Handler](https://sqlite.org/c3ref/progress_handler.html) wird während der Ausführung und gegebenenfalls bei der Vorbereitung einer Abfrage aufgerufen. Er ist kein Timer. Das [Busy-Wartebudget](https://sqlite.org/c3ref/busy_timeout.html) ist davon getrennt.

**Python-Gegenprobe vom 21.12.2026:** Zwei Verbindungen auf eine temporäre WAL-Datenbank. Die erste hält mit `BEGIN IMMEDIATE` die Schreibsperre. Die zweite wartet bis zu 250 ms auf die Sperre; ihr Progress Handler soll ab 30 ms abbrechen und wird nach ungefähr einer VM-Instruktion aufgerufen. In drei Läufen kam der erste Aufruf nach Überschreiten der 30-ms-Grenze erst nach rund 251 ms. Die Operation endete mit `SQLITE_INTERRUPT`, **aber nicht nach 30 ms**. Ohne abbrechenden Callback endete derselbe Sperrfall mit `SQLITE_BUSY`. Eine rechnende Abfrage ließ sich dagegen mit dem Callback unterbrechen. Nach dem Rollback der ersten Verbindung konnte die zweite wieder eine Schreibtransaktion starten.

Mit Python 3.12.16 / SQLite 3.55.0 geprüft. Dieses gekürzte Beispiel gibt Fehlercode und Zeit aus; je nach SQLite-Stand und Einstellung kann der Fehlercode abweichen.

```python
from contextlib import closing
from pathlib import Path
from tempfile import TemporaryDirectory
from time import monotonic
import sqlite3

with TemporaryDirectory() as folder:
    file = Path(folder) / "probe.sqlite"
    with closing(sqlite3.connect(file)) as writer, closing(
        sqlite3.connect(file, timeout=0.25)
    ) as second:
        assert writer.execute("PRAGMA journal_mode=WAL").fetchone()[0] == "wal"
        writer.execute("BEGIN IMMEDIATE")
        start = monotonic()
        second.set_progress_handler(lambda: monotonic() - start >= 0.03, 1)
        try:
            second.execute("BEGIN IMMEDIATE")
        except sqlite3.OperationalError as error:
            print(error.sqlite_errorname, round((monotonic() - start) * 1000), "ms")
        else:
            raise AssertionError("Die zweite Schreibtransaktion durfte nicht starten.")
```

**Für den Betrieb:** Sperrwartebudget und Auftragsfrist getrennt konfigurieren. Wenn vor dem Datenbankzugriff nur noch wenig Zeit übrig ist, die Sperrwartezeit passend begrenzen oder den Zugriff gar nicht mehr starten. Fehlercode, verstrichene Zeit und Transaktionszustand getrennt prüfen; `SQLITE_INTERRUPT` allein belegt keine eingehaltene Frist. Die Python-Probe ist kein Laufzeitnachweis für Microsoft.Data.Sqlite und keine Garantie für eine harte Echtzeitgrenze.

### Folgeprobe: Zwei Sperrwartebudgets sind keine gemeinsame Frist

**Ausgeführt am 24.12.2026:** Zwei getrennte Verbindungen halten bzw. versuchen eine Schreibtransaktion auf einer selbst erzeugten temporären WAL-Datenbank. Der erste Writer hält die Sperre während der beiden Messungen unverändert. Die zweite Verbindung verwendet in C# `Default Timeout=1` (Sekunde); zusätzlich setzt und liest die Probe den nativen `PRAGMA busy_timeout` (Millisekunden). In Python wird `connect(timeout=1)` durch dasselbe PRAGMA überschrieben. Die Stoppuhr umfasst nur den konkurrierenden UPDATE-Aufruf; Verbindungserzeugung und Wiederöffnung liegen außerhalb.

| Treiber / native SQLite-Version | Natives Busy-Wartebudget | Befehls-Timeout des .NET-Treibers | Drei gemessene Zeiten in ms |
| --- | ---: | --- | --- |
| Microsoft.Data.Sqlite 10.0.15 / 3.53.3 | 0 ms | 1 s | 1056, 1058, 1057 |
| Microsoft.Data.Sqlite 10.0.15 / 3.53.3 | 1800 ms | 1 s | 1805, 1805, 1805 |
| Python 3.12.16 sqlite3 / 3.55.0 | 0 ms | kein separater .NET-Retry | 0, 1, 0 |
| Python 3.12.16 sqlite3 / 3.55.0 | 1800 ms | kein separater .NET-Retry | 1805, 1804, 1858 |

Alle zwölf Versuche endeten mit `SQLITE_BUSY` (Code 5). Der geprüfte Wert war nach jedem Profilpaar unverändert; nach dem Rollback des ersten Writers gelang das UPDATE mit Wert 3. **Der einsekündige .NET-Timeout begrenzte den 1800-ms-nativen Wartevorgang in dieser Probe nicht auf eine Sekunde.** Die Zeitwerte sind gerundet und keine universellen Schranken.

**Warum?** In [Microsoft.Data.Sqlite v10.0.15, SqliteCommand](https://github.com/dotnet/efcore/blob/b34c0e9d7e768aa808ded44f19e7f871bea6869f/src/Microsoft.Data.Sqlite.Core/SqliteCommand.cs#L478-L492) und [SqliteDataReader](https://github.com/dotnet/efcore/blob/b34c0e9d7e768aa808ded44f19e7f871bea6869f/src/Microsoft.Data.Sqlite.Core/SqliteDataReader.cs#L156-L172) erfolgt die .NET-Timeoutprüfung nach Rückkehr eines nativen SQLite-Aufrufs mit Busy-/Locked-Code. Das native [sqlite3_busy_timeout](https://www.sqlite.org/c3ref/busy_timeout.html) kann bereits innerhalb dieses Aufrufs warten; bei erneutem Busy führt der Treiber außerdem Warte- und Wiederholungslogik aus. Das ist keine harte Unterbrechung eines bereits gestarteten nativen Aufrufs. Die [Microsoft-Dokumentation](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/database-errors#locking-retries-and-timeouts) beschreibt den zusätzlichen Busy-/Locked-Retry des .NET-Treibers. Pythons [`connect(timeout=…)`](https://docs.python.org/3.12/library/sqlite3.html#sqlite3.connect) setzt dagegen ein SQLite-Wartebudget; [PRAGMA busy_timeout](https://sqlite.org/pragma.html#pragma_busy_timeout) setzt den Busy Handler derselben Verbindung neu.

**Für einen Agent-Host oder eine Desktop-App:** Das Auftragszeitbudget am äußersten Aufruf messen. Nativen Busy Timeout und Provider-Retry für die verbleibende Zeit bewusst wählen; bei zu wenig Restzeit keinen weiteren Schreibversuch beginnen. `SQLITE_BUSY`, tatsächliche Dauer, bestätigter Commit und Freigabe des Workers separat erfassen. Nicht einfach eine zu enge Testgrenze vergrößern oder einen abgelaufenen Timer als Ende der Datenbankoperation behandeln. Dies ist ein reproduzierbarer Gegenbefund, kein Test der Abbruchlatenz, Threadpool-Wartezeit, realen Agentenparallelität oder eines anderen Betriebssystems.

[Reproduzierbare Probe in C# und Python](../../beispiele/sqlite-wal-lesesnapshot/README.md): ein bestehendes .NET-Projekt mit unverändertem Lockfile; Python ohne externe Pakete. Linux x64, SDK 10.0.404, drei Läufe je Sprache; ursprünglicher WAL-Lesetest ebenfalls erneut bestanden. Kein realer Modell-/Produktivlasttest.

### Eine Dateikopie ersetzt kein Online-Backup

**Quellenprüfung vom 12.12.2026:** Die WAL-Datei gehört zum persistenten Zustand der Datenbank. Die Hauptdatei allein kann daher bereits bestätigte Änderungen vermissen; ein einzelner erfolgreicher `PASSIVE`-Checkpoint ist kein Freibrief, sie aus dem laufenden Betrieb zu kopieren. Für eine laufende Datenbank einen von SQLite unterstützten Sicherungsweg wie die [Online Backup API](https://www.sqlite.org/backup.html) verwenden und den Erfolg der Sicherung getrennt prüfen. Das ist kein Nachweis für die Wiederherstellung eines ganzen Workspaces und wurde hier nicht ausgeführt. [SQLite zur WAL-Datei](https://www.sqlite.org/wal.html#the_wal_file).

### Praxisprobe: Eine formal gültige Kopie kann bestätigte Daten vermissen

**Ausgeführt am 23.12.2026:** Python 3.12.16 mit SQLite 3.55.0, ausschließlich selbst erzeugte temporäre Datenbanken. Der Test hält die Quellverbindung offen, deaktiviert den Auto-Checkpoint und synchronisiert den Ausgangswert mit einem expliziten TRUNCATE-Checkpoint. Danach wird der Wert geändert und committet. Während der Kopie laufen keine zusätzlichen Schreiboperationen.

| Fall | Tatsächliche Beobachtung |
| --- | --- |
| Nur die Hauptdatei nach dem Commit kopiert, der WAL enthält die Änderung | Die Kopie enthält weiterhin Wert 1, obwohl die Quelle bereits 2 liefert. `PRAGMA integrity_check` meldet trotzdem `ok`. |
| Dieselbe Quelle über die Online Backup API gesichert, Ziel geschlossen und erneut geöffnet | Wert 2 und `integrity_check = ok`; die Quelle bleibt bei 2. |
| Hauptdatei nach vollständigem Checkpoint und ohne weitere Schreiber kopiert | In genau diesem ruhenden Testfall enthält die Kopie Wert 2. Das ist kein allgemeiner Vertrag für Live-Kopien. |

Eine weitere unabhängige Prüfung zeigt die Zielgrenze: Die Online Backup API ersetzt den Inhalt einer bereits vorhandenen Zieldatenbank. Im Test verschwindet deren separate Markertabelle und stattdessen wird der Quellwert gelesen. Die API selbst schützt daher kein vorhandenes Benutzerbackup vor dem Überschreiben.

[Lauffähiges Testskript](../../beispiele/sqlite-wal-lesesnapshot/backup_probe.py), aus dem Repository mit `python3 beispiele/sqlite-wal-lesesnapshot/backup_probe.py` ausführen. **3/3 Tests in drei Durchläufen**, keine externen Pakete. Die Tests erzeugen und entfernen nur ihre eigenen temporären Dateien. Keine Erfolgszusage für Crash-Dauerhaftigkeit, parallele Schreiber während der Kopie, Berechtigungsprüfung, mehrere Datenbanken oder einen vollständigen Workspace-Restore.

**Für C# und Python:** Verwende für die Sicherung einen eindeutig eigenen Staging-Pfad. Lese danach den erwarteten fachlichen Datenstand und die Integrität zurück; veröffentliche erst die geprüfte Datei unter einer ausdrücklichen Ziel- und Nichtüberschreibregel. `integrity_check` alleine prüft nicht, ob die letzte erwartete Änderung vorhanden ist. Die [SQLite Online Backup API](https://www.sqlite.org/backup.html), [WAL-Datei](https://www.sqlite.org/wal.html#the_wal_file) und [Python 3.12 Connection.backup](https://docs.python.org/3.12/library/sqlite3.html#sqlite3.Connection.backup) beschreiben die verwendeten Schnittstellen. Im [Microsoft.Data.Sqlite-Quellcode v10.0.15](https://github.com/dotnet/efcore/blob/v10.0.15/src/Microsoft.Data.Sqlite.Core/SqliteConnection.cs#L699-L739) verwendet `BackupDatabase` ebenfalls `sqlite3_backup_init` und `sqlite3_backup_step`; das ist ein Quellenvergleich, kein zusätzlicher .NET-Lauf. Die veröffentlichte Sicherung und Wiederöffnung bleiben getrennte fachliche Nachweise.

## Quellen

- SQLite: [Write-Ahead Logging, Concurrency](https://sqlite.org/wal.html#concurrency) und [PRAGMA wal_checkpoint](https://sqlite.org/pragma.html#pragma_wal_checkpoint).
- [Microsoft.Data.Sqlite 10.0.15](https://www.nuget.org/packages/Microsoft.Data.Sqlite/10.0.15), [Python 3.12 sqlite3](https://docs.python.org/3.12/library/sqlite3.html).

**Messgrenze bei `ATTACH` (Quellenprüfung 12.12.2026):** Bei `sqlite3_wal_checkpoint_v2` versucht ein leerer oder `NULL`-Datenbankname den Checkpoint für alle angehängten WAL-Datenbanken. Die ausgegebenen Frame-Zähler sind in diesem Fall laut [C-API-Vertrag](https://www.sqlite.org/c3ref/wal_checkpoint_v2.html) undefiniert; sie sind keine Summe und nicht zwingend die Werte für `main`. Soll ein Dashboard eine bestimmte Datenbank messen, diese ausdrücklich benennen, etwa `main`. Der Versuch kann nach `SQLITE_BUSY` bei einer Datenbank die übrigen noch bearbeiten. Ein gemeinsamer Fehlerstatus belegt daher keinen einheitlichen Zustand aller Dateien. Kein zusätzlicher Laufzeittest.
