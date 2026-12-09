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

## So würde ich den Wechsel abnehmen

- **Gleicher Schlüssel, gleiche Daten:** Zwei physische Sitzungen; eine hält den ersten Insert offen. Nach Commit bekommen beide dieselbe Auftrags-ID; im Store liegt genau eine Zeile.
- **Erste Sitzung rollt zurück:** Der zweite Versuch darf selbst anlegen; am Ende liegt ebenfalls genau eine Zeile vor.
- **Gleicher Schlüssel, andere Daten:** Der Adapter meldet Konflikt, ohne gespeicherten Payload oder fachliche Wirkung zu ändern.
- **Falsches Projekt oder fehlende Rechte:** Keine fremde Auftrags-ID zurückgeben. Unter der tatsächlichen Anwendungsrolle prüfen, nicht als Tabellenbesitzer. Statement- und Commit-Erfolg separat protokollieren.

Das ist eine Quellenprüfung und ein Abnahmeentwurf, **kein eigener PostgreSQL-Lauf** und keine Empfehlung, nur dafür zu migrieren. Auf PostgreSQL 18 bleibt der [geprüfte Quellenpfad mit separatem Leseschritt](../agentic/workflow-checkpoints.md#quellenprobe-konfliktfreiheit-ist-keine-lesbare-empfangsquittung) sinnvoll. Die spätere Tool-Wirkung hat einen eigenen Vertrag; das [Crash-Labor](../agentic/crash-nach-ziel-commit.md) zeigt diesen Unterschied.

## Quellen

- PostgreSQL: [Release 19](https://www.postgresql.org/docs/19/release-19.html), [INSERT und ON CONFLICT in 19](https://www.postgresql.org/docs/19/sql-insert.html), [INSERT in 18](https://www.postgresql.org/docs/18/sql-insert.html) und [READ COMMITTED in 18](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED), geprüft am 09.12.2026.
