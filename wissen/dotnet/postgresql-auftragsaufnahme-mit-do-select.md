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


**Neu angelegt oder wiederverwendet?** Dafür reicht die zurückgegebene Auftrags-ID nicht. Wenn der Adapter diese Fälle für Metriken unterscheiden muss, kann er unter PostgreSQL 19 bei einer garantiert nicht-nullbaren ID zusätzlich `OLD.task_id IS NULL AS angelegt` in `RETURNING` ausgeben. Laut [INSERT-Dokumentation, `output_expression`](https://www.postgresql.org/docs/19/sql-insert.html) ist `OLD` beim Einfügen leer; im `DO SELECT`-Zweig sind die alten und neuen Werte identisch, da keine vorhandene Zeile geändert wird. Eine leere Rückgabe bleibt ein eigener Ausgang. Das Kennzeichen beschreibt die SQL-Wirkung und steht erst nach bestätigtem Commit für ein angelegtes Ticket; es löst keine externe Aktion aus. Quellenprüfung, kein neuer Labortest.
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

**Präzisierung für PostgreSQL 19 (Quellenprüfung am 12.12.2026):** Die [Policy-Matrix für `CREATE POLICY`](https://www.postgresql.org/docs/19/sql-createpolicy.html#SQL-CREATEPOLICY-SUMMARY) unterscheidet beim Konfliktpfad zwischen vorgeschlagener und bereits vorhandener Zeile. `INSERT ... ON CONFLICT DO SELECT` prüft die vorgeschlagene Zeile auch dann gegen die geltenden `INSERT`- und `SELECT`-Policies, wenn nichts eingefügt wird. Die Konfliktzeile muss zusätzlich die `SELECT`-Policy erfüllen. Bei `DO SELECT FOR UPDATE/SHARE` kommt für die Konfliktzeile die `UPDATE`-Policy hinzu; laut [INSERT-Dokumentation](https://www.postgresql.org/docs/19/sql-insert.html) braucht die Variante `UPDATE`-Recht auf mindestens einer Spalte. Eine fehlgeschlagene Policy-Prüfung ist nicht dasselbe wie eine leere Rückgabe bei nicht erfülltem `WHERE`. Für die Anwendung sind das getrennte Fehlerfälle; die Policy ersetzt die Projektprüfung im Host nicht. Diese Ergänzung ist gegen die Versionsdokumentation geprüft, nicht erneut im Labor ausgeführt.

Die [SQL-Übung mit zwei Projektrollen](../../beispiele/postgresql-auftragsaufnahme/intake-projektgrenze.sql) lief am 09.12.2026 auf demselben lokalen PostgreSQL 19.0, in einer frischen Testdatenbank. Nach `SET ROLE` prüft das Skript die Zugriffe als jeweilige nicht privilegierte Rolle. Die Einrichtung und der abschließende Kontrollblick erfolgen als Testadministrator.

- **A wiederholt im eigenen Projekt:** A erhält dieselbe ID und denselben gespeicherten Digest.
- **B fragt A ab:** B sieht keine Zeile. Der Versuch, einen Auftrag für A anzulegen, wird mit fehlender Berechtigung abgewiesen. B erhält dabei keine Quittung von A.
- **B verwendet den gleichen Schlüssel im eigenen Projekt:** B erhält eine eigene Auftrags-ID. Beim erneuten Aufruf erhält B wieder diese ID. Der administrative Kontrollblick bestätigt zwei verschiedene IDs und unveränderte synthetische Nutzdaten.

Die Probe testet eine feste Zuordnung von Datenbankrolle und Projekt, keine produktive Benutzeranmeldung, keinen Connection Pool und keine dynamische Rechtevergabe. Die Ablehnung betrifft den getesteten Pfad; sie beweist keine Abwesenheit sämtlicher Informationskanäle. Für die eigenen Anwendungstests die [Sonderstellung von Tabellenbesitzern und privilegierten Rollen](https://www.postgresql.org/docs/19/ddl-rowsecurity.html) beachten. Den Test nur in einem wegwerfbaren lokalen Cluster ausführen, da er Rollen und eine Tabelle anlegt.

## Folgeprobe: Zwei Projekte teilen eine gepoolte Verbindung

Npgsql kann eine physische Datenbankverbindung nach dem Schließen wiederverwenden. Deshalb gilt in dieser Probe die Projektrolle nur **für die jeweilige Transaktion**: Die Anwendung setzt `SET LOCAL ROLE`, liest die zulässigen Zeilen und beendet die Transaktion. Danach prüft sie auf derselben noch geöffneten Verbindung, ob wieder die Basisrolle gilt.

[Ausführbares C#-Labor](../../beispiele/postgresql-rollenpool/PoolProbe.csproj) mit [synthetischer Einrichtung](../../beispiele/postgresql-rollenpool/setup.sql). Erneut nur im wegwerfbaren lokalen PostgreSQL-19-Cluster ausführen; das SQL legt Rollen und eine Tabelle an. Lege die leere Datenbank `intake_lab_pool` an und führe `psql -X -v ON_ERROR_STOP=1 -d intake_lab_pool -f setup.sql` als Testadministrator aus. Für den C#-Lauf `PGDATABASE=intake_lab_pool`, einen lokalen `PGPORT` ab 20000 und `ALLOW_DISPOSABLE_PG=1` setzen. Das Projekt verwendet im Test die ausdrücklich eingerichtete Anmeldung `pool_login` und bindet sich nur an Loopback. Im Beispielordner `dotnet restore --locked-mode` und `dotnet run -c Release --no-restore` ausführen.

| Schritt | Beobachtung |
| --- | --- |
| Erste Ausleihe, Projekt A, dann Commit | Unter Rolle A ist nur Marker A sichtbar. Direkt nach dem Commit gilt die Basisrolle und sieht keine Projektzeile. |
| Zweite Ausleihe, Projekt B, dann Rollback | Dieselbe PostgreSQL-Prozess-ID belegt die Wiederverwendung. Unter Rolle B ist nur Marker B sichtbar. Direkt nach dem Rollback gilt wieder die Basisrolle. |
| Dritte Ausleihe ohne Projektrolle | Noch immer dieselbe Prozess-ID; keine Projektzeile sichtbar. |

**Ausgeführt am 09.12.2026:** Debian 13 x64, PostgreSQL 19.0, Npgsql 10.0.3, .NET SDK 10.0.404, Poolgröße eins, normaler Npgsql-Reset aktiviert. Locked Restore, Release-Build ohne Warnungen und Fehler; zwei Prozesse mit übereinstimmender Ausgabe. Der Testserver wurde wieder gestoppt.

Die Zuordnung vom angemeldeten Menschen zum Projekt muss der Host **vor** der Rollenwahl erzwingen. Die technische Anmeldung kann in diesem Labor beide Rollen setzen und gehört deshalb nicht in ein Modell oder frei zugängliches Tool. Geprüft sind Commit, Rollback und sequenzielle Wiederverwendung; keine Lastprobe, kein Identitätsdienst, kein externer Pooler und keine Produktionsfreigabe. Quellen: [PostgreSQL: SET ROLE](https://www.postgresql.org/docs/19/sql-set-role.html), [Transaktionsgrenze von SET LOCAL](https://www.postgresql.org/docs/19/sql-set.html) und [Npgsql-Pool-Optionen](https://www.npgsql.org/doc/connection-string-parameters.html#pooling).

**Nächster Schritt:** [Auftrag und ausstehende Zustellung gemeinsam speichern](postgresql-transactional-outbox.md). Ein separater Test prüft den Zeitraum zwischen Commit und Prozessende.

## Zusätzliche Abnahmen für deinen Einsatz

- **Gleicher Schlüssel, gleiche Daten:** Zwei physische Sitzungen; eine hält den ersten Insert offen. Nach Commit bekommen beide dieselbe Auftrags-ID; im Store liegt genau eine Zeile.
- **Erste Sitzung rollt zurück:** Der zweite Versuch darf selbst anlegen; am Ende liegt ebenfalls genau eine Zeile vor.
- **Gleicher Schlüssel, andere Daten:** Der Adapter meldet Konflikt, ohne gespeicherten Payload oder fachliche Wirkung zu ändern.
- **Echte Anwendungsidentität:** Die lokale Projektprobe mit der realen Rollen- und Verbindungsübergabe wiederholen, einschließlich Pool-Wiederverwendung und entzogenem Zugriff. Statement- und Commit-Erfolg separat protokollieren.

Der lokale Lauf ist ein Beleg für den verwendeten Stand und keine Empfehlung, nur dafür zu migrieren. Auf PostgreSQL 18 bleibt der [geprüfte Quellenpfad mit separatem Leseschritt](../agentic/workflow-checkpoints.md#quellenprobe-konfliktfreiheit-ist-keine-lesbare-empfangsquittung) sinnvoll. Die spätere Tool-Wirkung hat einen eigenen Vertrag; das [Crash-Labor](../agentic/crash-nach-ziel-commit.md) zeigt diesen Unterschied.

## Quellen

- PostgreSQL: [Release 19](https://www.postgresql.org/docs/19/release-19.html), [INSERT und ON CONFLICT in 19](https://www.postgresql.org/docs/19/sql-insert.html), [INSERT in 18](https://www.postgresql.org/docs/18/sql-insert.html) und [READ COMMITTED in 18](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED), geprüft am 09.12.2026.
