---
title: "PostgreSQL 19: Einen Auftrag anlegen oder den vorhandenen zurückgeben"
kind: guide
updated: 2026-12-09
tags: [postgresql, idempotenz, dotnet, queue, persistenz]
description: "Was ON CONFLICT DO SELECT für die Auftragsannahme vereinfacht und welche Prüfungen in der Anwendung bleiben."
---

# PostgreSQL 19: Einen Auftrag anlegen oder den vorhandenen zurückgeben

Der Client stellt denselben Auftrag zweimal, weil beim ersten Versuch die Antwort verloren ging. Die Anwendung soll dann dieselbe Auftrags-ID zurückgeben, statt einen zweiten Auftrag anzulegen. [PostgreSQL 19, veröffentlicht am 19.11.2026](https://www.postgresql.org/about/news/postgresql-19-released-3449/), bietet dafür `ON CONFLICT DO SELECT`. Das spart im passenden Fall ein separates Lesen, ersetzt aber nicht die fachliche Prüfung der Wiederholung.

## Der Unterschied zu PostgreSQL 18

| Fall | PostgreSQL 18 | PostgreSQL 19 |
| --- | --- | --- |
| Ein eindeutiger Schlüssel ist schon vergeben. | `DO NOTHING RETURNING` liefert keine Zeile für den Konflikt. Das separate `SELECT` unter `READ COMMITTED` bekommt eine frische Momentaufnahme. | `DO SELECT RETURNING` kann die konkurrierende vorhandene Zeile zurückgeben, ohne sie im Konfliktzweig zu aktualisieren. |
| Die Anwendung will den vorhandenen Datensatz nicht ändern. | Kein scheinbares No-op mit `DO UPDATE` als Ersatz behandeln: Es bleibt ein Update-Pfad. | Optionales Locking ausdrücklich wählen, wenn es für den nachfolgenden Schritt nötig ist. Die einfache Rückgabe allein ist keine Arbeitsreservierung. |
| Der gleiche Schlüssel wurde für andere Eingabedaten verwendet. | Die Anwendung vergleicht den gespeicherten Digest und meldet einen Konflikt. | Dieselbe fachliche Prüfung. PostgreSQL entscheidet über Eindeutigkeit, nicht über die Bedeutung des Payloads. |

Die [Syntax für Version 18](https://www.postgresql.org/docs/18/sql-insert.html#SQL-ON-CONFLICT) und für [Version 19](https://www.postgresql.org/docs/19/sql-insert.html#SQL-ON-CONFLICT) getrennt lesen. In 19 sind für `DO SELECT` ein Konfliktziel und `RETURNING` nötig. Mit einem zusätzlichen `WHERE` kann ein Datensatz von der Rückgabe ausgeschlossen werden; eine leere Rückgabe ist dann keine positive Quittung. Die Rechte für `INSERT`, Rückgabe und gegebenenfalls Locking gelten weiterhin.

## Kleines Beispiel für die Adapterschicht

**Illustrativ, nicht ausgeführt.** Vorausgesetzt ist ein eindeutiger Schlüssel auf `(project_id, operation_key)`. Die Parameter stehen für bereits autorisierte Projekt-ID, stabilen Operationsschlüssel und einen Digest der fachlich relevanten Eingabedaten. Das Schema ist ein Beispiel, keine Festlegung für eine bestehende Datenbank.

```sql
INSERT INTO task_intake (project_id, operation_key, payload_digest)
VALUES ($1, $2, $3)
ON CONFLICT (project_id, operation_key) DO SELECT
RETURNING task_id, payload_digest;
```

Der Adapter vergleicht anschließend den zurückgegebenen Digest. Passt er, darf die API nach erfolgreichem Commit die Auftrags-ID zurückgeben. Passt er nicht, meldet sie einen fachlichen Konflikt und führt den Auftrag nicht erneut aus. Wenn der Ausgang des Commits unbekannt bleibt, zuerst den gespeicherten Zustand ermitteln; keine externe Wirkung blind wiederholen. Auch ein Datenbankresultat, das schon an den Client des SQL-Statements geliefert wurde, ist vor Transaktionsende kein Beweis für dauerhaft angenommene Arbeit.

## Ausgeführter Test mit zwei Sitzungen

[Python-Test mit `psql`](../../beispiele/postgresql-auftragsaufnahme/intake_probe.py), ausgeführt am 09.12.2026 auf Debian 13 x64, PostgreSQL-Server und `psql` **19.0**, Paketstand `19.0-2.pgdg13+1`. Temporärer Cluster, nur auf `127.0.0.1`, ausschließlich synthetische Zeilen. Beide Schreibsitzungen nutzten dieselbe nicht privilegierte Rolle per `SET ROLE`. Eine dritte Sitzung wartete mit `pg_blocking_pids` darauf, dass B tatsächlich blockierte, bevor A freigegeben wurde. Der Server wurde anschließend gestoppt.

| Fall | Beobachtet |
| --- | --- |
| A committet, B wartet mit `DO SELECT`, gleicher Digest | B erhält dieselbe Auftrags-ID; im Store liegt eine Zeile. |
| A committet, B sendet einen anderen Digest | B liest den unveränderten ursprünglichen Digest; die Anwendung kann den Konflikt erkennen. |
| A macht Rollback, B wartet mit `DO SELECT` | B legt die Zeile selbst an und erhält seine eigene ID. |
| A committet, B verwendet `DO NOTHING` mit Fallback-`SELECT` in derselben CTE | Die CTE liefert keine Zeile. Ein separates `SELECT` derselben Sitzung findet die vorhandene ID. |

**4/4 Sollfälle.** Die CTE wurde ebenfalls unter Version 19 ausgeführt, nicht auf einem PostgreSQL-18-Server. Nicht geprüft: produktive Rollen oder RLS, Netzwerkunterbrechung beim Commit, Wiederanlauf eines Hosts und externe Tool-Wirkungen.

Wenn du die Probe nachbaust, richte einen **frischen, wegwerfbaren lokalen Testcluster** und eine leere Datenbank mit Namen `intake_lab_…` ein. Die Probe legt eine Rolle und eine Tabelle an; verwende sie nicht in einem vorhandenen Cluster. Setze `PGHOST`, `PGPORT`, `PGDATABASE`, `PGUSER` und `ALLOW_DISPOSABLE_PG=1`, dann starte `python3 beispiele/postgresql-auftragsaufnahme/intake_probe.py` aus dem Repository. Die Testverbindung benötigt Rechte zum Anlegen der Rolle und Tabelle.

## Folgeprobe: Derselbe Schlüssel in zwei Projekten

Zwei Projekte dürfen denselben Schlüssel verwenden. Darum umfasst die Eindeutigkeitsregel im Labor **Projekt-ID und Operationsschlüssel**. Die Eindeutigkeit regelt, welcher Auftrag bei einer Wiederholung gemeint ist. **Row-Level Security (RLS)** regelt separat, wessen Zeilen die Datenbank lesen oder anlegen lässt.

Die [SQL-Übung mit zwei Projektrollen](../../beispiele/postgresql-auftragsaufnahme/intake-projektgrenze.sql) lief am 09.12.2026 auf demselben lokalen PostgreSQL 19.0, in einer frischen Testdatenbank. Nach `SET ROLE` prüft das Skript die Zugriffe als jeweilige nicht privilegierte Rolle. Die Einrichtung und der abschließende Kontrollblick erfolgen als Testadministrator.

- **A wiederholt im eigenen Projekt:** A erhält dieselbe ID und denselben gespeicherten Digest.
- **B fragt A ab:** B sieht keine Zeile. Der Versuch, einen Auftrag für A anzulegen, wird mit fehlender Berechtigung abgewiesen. B erhält dabei keine Quittung von A.
- **B verwendet den gleichen Schlüssel im eigenen Projekt:** B erhält eine eigene Auftrags-ID. Beim erneuten Aufruf erhält B wieder diese ID. Der administrative Kontrollblick bestätigt zwei verschiedene IDs und unveränderte synthetische Nutzdaten.

Die Probe testet eine feste Zuordnung von Datenbankrolle und Projekt, keine produktive Benutzeranmeldung, keinen Connection Pool und keine dynamische Rechtevergabe. Die Ablehnung betrifft den getesteten Pfad; sie beweist keine Abwesenheit sämtlicher Informationskanäle. Für die eigenen Anwendungstests die [Sonderstellung von Tabellenbesitzern und privilegierten Rollen](https://www.postgresql.org/docs/19/ddl-rowsecurity.html) beachten. Den Test nur in einem wegwerfbaren lokalen Cluster ausführen, da er Rollen und eine Tabelle anlegt.

## Zusätzliche Abnahmen für deinen Einsatz

- **Gleicher Schlüssel, gleiche Daten:** Zwei physische Sitzungen; eine hält den ersten Insert offen. Nach Commit bekommen beide dieselbe Auftrags-ID; im Store liegt genau eine Zeile.
- **Erste Sitzung rollt zurück:** Der zweite Versuch darf selbst anlegen; am Ende liegt ebenfalls genau eine Zeile vor.
- **Gleicher Schlüssel, andere Daten:** Der Adapter meldet Konflikt, ohne gespeicherten Payload oder fachliche Wirkung zu ändern.
- **Echte Anwendungsidentität:** Die lokale Projektprobe mit der realen Rollen- und Verbindungsübergabe wiederholen, einschließlich Pool-Wiederverwendung und entzogenem Zugriff. Statement- und Commit-Erfolg separat protokollieren.

Der lokale Lauf ist ein Beleg für den verwendeten Stand und keine Empfehlung, nur dafür zu migrieren. Auf PostgreSQL 18 bleibt der [geprüfte Quellenpfad mit separatem Leseschritt](../agentic/workflow-checkpoints.md#quellenprobe-konfliktfreiheit-ist-keine-lesbare-empfangsquittung) sinnvoll. Die spätere Tool-Wirkung hat einen eigenen Vertrag; das [Crash-Labor](../agentic/crash-nach-ziel-commit.md) zeigt diesen Unterschied.

## Quellen

- PostgreSQL: [Release 19](https://www.postgresql.org/docs/19/release-19.html), [INSERT und ON CONFLICT in 19](https://www.postgresql.org/docs/19/sql-insert.html), [INSERT in 18](https://www.postgresql.org/docs/18/sql-insert.html) und [READ COMMITTED in 18](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED), geprüft am 09.12.2026.
