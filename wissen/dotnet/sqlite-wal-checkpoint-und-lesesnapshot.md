---
title: "SQLite WAL: Ein erfolgreicher Checkpoint kann unvollständig sein"
kind: guide
updated: 2026-12-09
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

## Quellen

- SQLite: [Write-Ahead Logging, Concurrency](https://sqlite.org/wal.html#concurrency) und [PRAGMA wal_checkpoint](https://sqlite.org/pragma.html#pragma_wal_checkpoint).
- [Microsoft.Data.Sqlite 10.0.15](https://www.nuget.org/packages/Microsoft.Data.Sqlite/10.0.15), [Python 3.12 sqlite3](https://docs.python.org/3.12/library/sqlite3.html).
