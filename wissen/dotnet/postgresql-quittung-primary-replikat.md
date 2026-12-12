---
title: "PostgreSQL: Eine fehlende Quittung auf der Replica ist kein Negativnachweis"
kind: guide
updated: 2026-12-12
tags: [postgresql, dotnet, python, idempotenz, replikation]
---

# PostgreSQL: Eine fehlende Quittung auf der Replica ist kein Negativnachweis

Nach einem Verbindungsabbruch kann der Schreibvorgang bereits festgeschrieben sein. Ist danach auf einer asynchronen Read Replica noch keine Quittung zu finden, gibt es weiterhin zwei Möglichkeiten: Der Auftrag fehlt tatsächlich oder die Replica hat den Commit noch nicht angewendet. Die [ausgeführte HTTP-Probe](../../beispiele/laufprotokoll-abnahme/README.md) bestätigt den mehrdeutigen Abbruch mit SQLite; sie prüft **keine Replikation**. Der folgende Entwurf beruht auf PostgreSQL- und Treiberdokumentation.

## Wo die Anwendung nachsieht

| Leseweg | Was die Anwendung davon ableiten darf |
| --- | --- |
| Aktuell maßgeblicher Primary, frischer Statement-Snapshot und passende Rechte | Die gespeicherte Quittung für denselben fachlichen Schlüssel und dieselbe Eingabe-ID bestätigt den beobachteten Zielzustand. Ein fehlender Treffer kann bei einem noch laufenden ursprünglichen Schreibvorgang weiterhin unklar sein. |
| Asynchroner Standby ohne nachgewiesenen Replay-Stand | Ein fehlender Treffer klärt den Auftrag nicht. Für die Statusanzeige eignet sich „noch nicht bestätigt“, nicht „fehlgeschlagen“. |
| PostgreSQL 19: Replay bis nach dem relevanten Commit, dann frischer Read auf demselben Standby | Die vorher bekannte Änderung kann sichtbar werden. Ein korrektes Replay-Signal ersetzt die fachliche Prüfung der Zeile nicht. Alter Snapshot oder andere Verbindung zu einer anderen Replica entwerten die Zusage. |

PostgreSQL 19 führt [`WAIT FOR LSN`](https://www.postgresql.org/docs/19/sql-wait.html) ein. Für Read-your-writes holt der Client die WAL-Position **nach** dem sicher bekannten Commit am Primary, wartet am vorgesehenen Standby im Modus `standby_replay` mit begrenzter Wartezeit und liest erst danach. `timeout` und `not in recovery` sind keine Bestätigung. Nach Promotion muss die Anwendung die Gültigkeit der ursprünglichen Position für die neue Timeline neu beurteilen. Ein LSN ohne belegten Bezug zum gewünschten Commit beantwortet einen abgebrochenen Schreibversuch nicht. [PostgreSQL 19: Read-Your-Writes](https://www.postgresql.org/docs/19/warm-standby.html).

Bei PostgreSQL 18 ist dieses SQL-Kommando nicht verfügbar. Für einen belegten Zielstand kann ein eigenes eng begrenztes Warten auf `pg_last_wal_replay_lsn()` getrennt geprüft werden. `synchronous_commit=remote_apply` ist ein anderer Vertrag: Der Commit wartet auf das Replay der für ihn erforderlichen synchronen Standbys, nicht auf beliebige Lesereplikate. Mehr Commit-Wartezeit und mögliche Wartefälle gegen den Nutzen abwägen. [Funktionen in PostgreSQL 18](https://www.postgresql.org/docs/18/functions-admin.html#FUNCTIONS-RECOVERY-INFO), [WAL-Einstellungen in PostgreSQL 18](https://www.postgresql.org/docs/18/runtime-config-wal.html#GUC-SYNCHRONOUS-COMMIT), [Release Notes 19](https://www.postgresql.org/docs/19/release-19.html).

**Quellenprüfung PostgreSQL 18, 12.12.2026:** Ist `synchronous_standby_names` leer, bleibt `remote_apply` bei derselben lokalen WAL-Synchronisierung wie `on`; der erfolgreiche Commit belegt dann kein Replay auf einer Replica. Auch auf dem richtigen Standby kann ein bereits zuvor festgelegter `REPEATABLE READ`-Snapshot die neue Quittung nicht sehen. Deshalb vor dem Readback nicht nur das Ziel und seinen Replay-Stand, sondern auch den frischen Snapshot prüfen. [WAL-Einstellungen](https://www.postgresql.org/docs/18/runtime-config-wal.html#GUC-SYNCHRONOUS-COMMIT) · [Transaktionsisolation](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-REPEATABLE-READ). Diese Ergänzung ist gegen die Dokumentation geprüft, nicht gegen einen laufenden Replikationsverbund.

## Empfehlung für C# und Python

Statusabfragen nach einem unklaren Schreibvorgang standardmäßig an die verifizierte, aktuell maßgebliche Datenbank richten. Eine eigene Readback-Route darf nicht unbemerkt auf einen Standby zurückfallen. Npgsql bietet dafür eine Auswahl nach [Target Session Attributes](https://www.npgsql.org/doc/failover-and-load-balancing.html#specifying-server-types); für libpq-basierte Python-Verbindungen gibt es [`target_session_attrs`](https://www.postgresql.org/docs/18/libpq-connect.html#LIBPQ-CONNECT-TARGET-SESSION-ATTRS). Bei Npgsql ist die Rollenprüfung intervallgesteuert; die Pool-Auswahl ist deshalb kein aktueller Autoritätsnachweis. Die Verbindungsauswahl beweist weder, dass ein früherer Primary nicht mehr schreiben kann, noch dass ein Commit nach einem Failover auf dem neuen Primary angekommen ist. Ohne ausreichenden Beleg bleibt der Status offen. Wiederholungen verwenden, sofern zugelassen, **denselben** Schlüssel und eine Eingabeprüfung am Ziel; niemals eine neue ID als Ersatz für die fehlende Quittung erzeugen.

## Nächster Versuch: zwei Datenbanken, ein gemeinsames Prüforakel

**Geplant, nicht ausgeführt.** Nur synthetische Quittungen, lokale PostgreSQL-Instanzen. Dieselben Sollzustände mit Python und C# prüfen. Replay kontrolliert pausieren und den Pausenzustand nachweisen; keine feste Wartezeit zur Herstellung des Fehlerfalls.

1. Eine Quittung am Primary festschreiben, die HTTP-Erfolgsantwort im Testadapter zurückhalten. Den fehlenden Treffer am pausierten Standby und den vorhandenen Treffer am Primary belegen. Der Client startet keinen zweiten POST.
2. Nach belegtem Commit die WAL-Position erfassen. Am pausierten Standby muss PostgreSQL 19 mit begrenzter Wartezeit auslaufen; nach Fortsetzung und erfolgreichem Replay muss dieselbe Quittung über dieselbe Standby-Verbindung lesbar sein.
3. Gegenproben: gleiche ID mit anderer Eingabe, falscher Zielserver, kein Commit und nicht erreichbarer Primary. Kein Fall darf fälschlich „bestätigt“ liefern; ein Replikat ohne ausreichenden Stand darf nicht allein die Entscheidung über einen Retry treffen. Promotion und Produktionspooling separat abnehmen.

**Weiterlesen:** [Handbuch Kap. 7.6: Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) erklärt offene Intents und den nötigen Zielabgleich. Hier geht es darum, welche Lesequelle den Abgleich tragen kann. PostgreSQL nutzt die [PostgreSQL License](https://www.postgresql.org/about/licence/); keine Aussage zu Lizenz oder Kosten eines konkreten Hostingangebots.
