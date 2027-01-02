---
title: "SQLite-Queue: Ein Claim gilt erst nach dem Commit"
kind: guide
updated: 2027-01-02
tags: [sqlite, queue, worker, python, csharp, orchestration]
description: "Vier lokale Tests zeigen, wann ein reservierter Auftrag sichtbar wird und warum ein belegter Schreibslot keine leere Queue bedeutet."
---

# SQLite-Queue: Ein Claim gilt erst nach dem Commit

Ein Worker reserviert Auftrag 1. SQLite meldet die ID über `UPDATE … RETURNING`. Darf der Worker jetzt schon anfangen? **Erst wenn der Commit der Reservierung erfolgreich war.** Solange die Transaktion offen ist, kann der Claim noch zurückgerollt werden.

## Direkt ausprobieren

Mit Git und Python 3.12. Keine Zusatzpakete und kein Modellserver:

```sh
git clone https://github.com/MaikHo/AI-KnowledgeBase.git
cd AI-KnowledgeBase
python3 beispiele/wiederanlauf/test_queue_claim.py -v
```

Der [Test](../../beispiele/wiederanlauf/test_queue_claim.py) legt eine temporäre SQLite-Datei mit zwei Aufträgen an. Zwei unabhängige Verbindungen simulieren Worker A und B. Die Aufrufe sind in einer festen Reihenfolge angeordnet: Transaktionen überlappen, ohne dass Threads oder Wartezeiten das Ergebnis bestimmen.

| Situation | Was der Test beobachtet |
| --- | --- |
| A erhält die ID 1 über `RETURNING`, ohne zu committen. | B liest beide Aufträge als frei. Nach dem Rollback von A kann B Auftrag 1 reservieren. |
| A hält die Schreibtransaktion offen. | B kann lesen, bekommt beim Claim aber `SQLITE_BUSY`, obwohl Auftrag 2 frei ist. |
| A committet den Claim, hat Auftrag 1 aber noch nicht abgeschlossen. | B kann Auftrag 2 reservieren. Die eigentliche Arbeit muss die Schreibsperre nicht halten. |
| A und B machen jeweils zuerst ein `SELECT` und danach ein unbedingtes `UPDATE`. | Beide wählen Auftrag 1. Das zweite Update überschreibt den ersten Besitzer, obwohl beide je eine geänderte Zeile melden. |

**Gegenprobe:** Entferne in einer Kopie des Skripts nur `WHERE owner IS NULL` aus der Unterabfrage in `claim_next`. Jetzt wählt B nach dem Commit von A erneut Auftrag 1. Zwei Tests sollen fehlschlagen. So siehst du, dass sie nicht bloß ein erfolgreiches SQL-Statement prüfen, sondern wem welcher Auftrag gehört.

**Erneut ausgeführt am 09.12.2026:** Linux, Python 3.12.16, SQLite 3.53.1, WAL. Vier Tests bestanden; die Gegenprobe erzeugte die erwarteten zwei Fehler. `timeout=0` macht die Sperre im Labor sofort sichtbar und ist keine Empfehlung für den Betrieb.

## Ein noch offenes Schreibstatement kann den Commit verhindern

Der vorhandene Python-Test liest die `RETURNING`-Zeilen in `claim_next` vollständig mit `fetchall()`. Wer den Claim für einen anderen Treiber nachbaut, muss auch dort das Schreibstatement vor dem Commit beenden. SQLite unterscheidet in seiner Transaktionsdokumentation zwei Fälle: Ein noch offenes `SELECT` verhindert einen expliziten Commit nicht allein. Bei einem noch laufenden Schreibstatement kann der eigene Commit dagegen mit `SQLITE_BUSY` scheitern, auch ohne einen zweiten Worker. Deshalb bei einem fehlgeschlagenen Commit weder Arbeit starten noch automatisch eine andere Verbindung als Ursache annehmen.

[SQLite: explizite Transaktionen und aktive Statements](https://www.sqlite.org/lang_transaction.html#implicit_versus_explicit_transactions) · [SQLite: RETURNING und Änderungen](https://www.sqlite.org/lang_returning.html#acid_changes), Quellen erneut geprüft am 31.12.2026.

## Praxisprobe: RETURNING-Reader beenden, bevor der Claim gilt

Der frühere Testentwurf wurde nun ausgeführt. Eine temporäre WAL-Datenbank enthält zwei freie Aufträge. Verbindung A startet `BEGIN IMMEDIATE` und ändert beide; Verbindung B zählt ohne gehaltenen Lesesnapshot, wie viele Zeilen A als Besitzer haben. Kein anderer Writer ist beteiligt. Kein externer Auftrag wird gestartet.

| Fall | Python 3.12.16 / SQLite 3.55.0 | Microsoft.Data.Sqlite 10.0.15 / SQLite 3.53.3 |
| --- | --- | --- |
| Eine RETURNING-Zeile lesen, noch offen committen | SQLITE_BUSY, B sieht 0; Rest lesen, Cursor schließen, Commit gelingt, B sieht 2 | SQLITE_BUSY, B sieht 0; Rest lesen bis Read=false, Reader schließen, Commit gelingt, B sieht 2 |
| Beide RETURNING-Zeilen lesen, aber kein ausdrückliches Ende abfragen | Commit gelingt, B sieht 2 | SQLITE_BUSY, B sieht 0; Read=false, Close und erneuter Commit, B sieht 2 |
| Nur eine RETURNING-Zeile lesen, Cursor/Reader schließen, dann Commit | B sieht 2 | B sieht 2 |
| Zwei Zeilen ändern, offenes SELECT nach erster Zeile, Commit | B sieht 2, zweite SELECT-Zeile noch lesbar | B sieht 2, zweite SELECT-Zeile noch lesbar |
| Nur eine RETURNING-Zeile lesen, schließen, Rollback | B sieht 0 | B sieht 0 |

**Die letzte gelesene Zeile ist kein transportübergreifendes Endsignal.** Der CPython-3.12.16-Cursor ruft nach dem Materialisieren eines Resultats bereits den nächsten Statement-Schritt auf und setzt bei DONE das Statement zurück. Microsoft.Data.Sqlite 10.0.15 führt im DataRecord den nächsten Schritt dagegen beim nächsten Read aus; Dispose setzt das Statement zurück. Die Originalquellen [cursor.c](https://github.com/python/cpython/blob/v3.12.16/Modules/_sqlite/cursor.c#L1097-L1134) (Blob d489d2b3) und [SqliteDataRecord.cs](https://github.com/dotnet/efcore/blob/v10.0.15/src/Microsoft.Data.Sqlite.Core/SqliteDataRecord.cs#L399-L455) (Blob 7257603d) machen die beobachtete Differenz nachvollziehbar. Da auch die SQLite-Kernversionen verschieden waren, ist das kein isolierter Versionsvergleich des Treibers.

**Konsequenz:** Alle angebotenen Claim-IDs kontrolliert erfassen und bis zum Ende lesen, Reader freigeben, Commit bestätigen und erst dann Aufträge starten. Close ohne vollständiges Lesen bedeutet in diesem Test nicht, dass die zweite Zeile unverändert geblieben wäre; sie ist nach Commit ebenfalls reserviert. Darum nicht bereits gelieferte IDs als vollständigen Batch behandeln und bei unklarem Transaktionsergebnis keinen Effekt starten. Bei SQLITE_BUSY nicht automatisch einen anderen Writer vermuten.

[Reproduktionsprojekt mit fünf Fällen und erwarteten Ausgaben](../../beispiele/wiederanlauf/returning-commit/README.md) (Python ohne Zusatzpaket, C# Locked Restore / .NET SDK 10.0.404). Beide Profile mehrfach identisch auf Linux x64; kein Last-, Absturz-, externer Effekt- oder plattformübergreifender Test. Das im Handbuch Kapitel 7.6 beschriebene separate Persistenz-/Seiteneffektproblem bleibt unabhängig davon bestehen.

## Praxisprobe: Ein Foreign Key kann den Commit nach RETURNING verhindern

Ein Auftrag und sein Prüfnachweis gehören in einer Arbeitsakte fachlich zusammen. Ein Datenbankschema kann das mit einem Fremdschlüssel ausdrücken. Doch bei SQLite reicht die Definition im Schema allein nicht: Die Durchsetzung wird pro Verbindung festgelegt. Eine Verbindung kann ablehnen, während eine andere denselben ungültigen Nachweis akzeptiert. Wird ein Constraint erst am Ende der Transaktion geprüft (DEFERRABLE INITIALLY DEFERRED), kann INSERT … RETURNING sogar eine ID liefern, obwohl der spätere Commit scheitert.

**Ausgeführt am 01.01.2027:** Sechs gemeinsame künstliche Ledger-Fälle, CPython 3.12.16 mit SQLite 3.55.0 und C# mit Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3 (SDK 10.0.404, Runtime 10.0.15). Pro Fall eine eigene temporäre Datei mit zwei Verbindungen A und B, eine Task-Tabelle und zwei Tabellen mit unmittelbarem bzw. verzögertem Fremdschlüssel auf die Task-ID. A aktiviert die Prüfung explizit, B zunächst nicht; in C# ist Pooling ausdrücklich aus. Alle RETURNING-Zeilen werden gelesen, der Reader freigegeben. Keine Nebenläufigkeit, keine zufällige Wartezeit. Die zweite Verbindung beobachtet nur bestätigte Zustände; SQLITE_CONSTRAINT_FOREIGNKEY (787) wird ausdrücklich geprüft.

| Versuch | Tatsächliche Beobachtung in beiden Profilen |
| --- | --- |
| A prüft Fremdschlüssel, B nicht | A lehnt verwaisten Nachweis ab. B schreibt einen; nach Aktivierung der Prüfung bleibt er vorhanden, foreign_key_check meldet eine Verletzung. |
| Aktivierung erst innerhalb einer Transaktion | Einstellung bleibt aus; ungültiger Nachweis wird committet und anschließend erkannt. |
| Unmittelbarer Constraint, Eltern-Task fehlt | INSERT … RETURNING scheitert sofort, B sieht null Nachweiszeilen. |
| Deferred Constraint, ungültiger Nachweis, fehlgeschlagener Commit, dann Reparatur | RETURNING liefert ID 1. Commit meldet Constraint; A sieht die eigene Zeile noch, B null. Fehlenden Task innerhalb derselben Transaktion anlegen, erneut committen: B sieht genau eine gültige Zeile. |
| Deferred Constraint, ungültiger Nachweis, fehlgeschlagener Commit, dann Rollback | RETURNING liefert ID 1, Commit scheitert, B sieht null. Nach Rollback bleibt es bei null Zeilen. |
| Deferred Constraint, fehlenden Task vor Commit ergänzen | RETURNING liefert ID 1; B sieht zuerst null, nach erfolgreichem Commit eine gültige Zeile. |

**Umsetzung für eine Arbeitsakte:** Lege die Foreign-Key-Politik beim Öffnen jeder Verbindung fest und lies PRAGMA foreign_keys zurück, bevor du mit der fachlichen Transaktion beginnst. In C# kann der ConnectionStringBuilder ForeignKeys=true setzen; in Python muss die Einstellung außerhalb einer offenen Transaktion erfolgen. Vertraue nicht auf den Build-Default. Bei übernommenen Altbeständen prüfe die bestehenden Referenzen ausdrücklich (foreign_key_check). Die Aktivierung allein repariert oder prüft sie nicht rückwirkend. Ein fehlgeschlagener Commit bedeutet hier nicht automatisch ein Rollback: Entscheide gezielt zwischen fachlich zulässiger Reparatur im selben Arbeitsschritt und Rollback; beginne keine externe Aktion auf Basis der ID aus RETURNING. Der isolierte Nachweis ist erst nach erfolgreichem Commit freigegeben.

**Quellen:** [SQLite: Fremdschlüssel, pro Verbindung und verzögerte Prüfung](https://www.sqlite.org/foreignkeys.html#fk_deferred), [PRAGMA foreign_keys/foreign_key_check](https://www.sqlite.org/pragma.html#pragma_foreign_keys), [Microsoft.Data.Sqlite: Foreign Keys](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/connection-strings#foreign-keys). Die SQLite-Dokumentation und die tatsächlichen Adapterprofile belegen diesen Vertrag. Das [Handbuch 7.6 Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) trennt interne Transaktionen und externe Wirkungen bereits korrekt; der Versuch ergänzt den Verbindungs-/Integritätsnachweis.

[Reproduktionsprojekt mit sechs Fällen und Sollausgabe](../../beispiele/sqlite-fk-commit/README.md). Kein produktiver Ledger- oder Datenmigrationstest, keine Pooling-, Parallelitäts-, Last-, Crash-, Multi-Host- oder externe Wirkungsprüfung. Ein erfolgreicher Fremdschlüsseltest belegt die Referenzintegrität der geprüften Fälle, keine Autorisierungs- oder Exactly-once-Garantie.

## Praxisprobe: Ein Zeilenzähler ist kein Zustandsnachweis

Beim Verarbeiten von Arbeitsaufträgen ist `rowcount == 1` oder `ExecuteNonQuery() == 1` ein nützlicher technischer Zwischenbefund. Die Zahl sagt jedoch allein nicht, ob der fachliche Zustand sich tatsächlich geändert hat, ob ein Audit-Trigger lief oder ob die Änderung für eine andere Verbindung sichtbar ist.

**Eigene ausgeführte Gegenprobe am 02.01.2027:** Jede der sechs Situationen verwendet eine separate temporäre SQLite-Datei mit einer Task-Zeile (pending), einem AFTER-UPDATE-Trigger, der jeden Update-Vorgang in einer Audit-Tabelle protokolliert, und einer View mit INSTEAD-OF-UPDATE-Trigger, der die Task-Tabelle aktualisiert. Verbindung A führt jeweils ein Statement aus; B liest den für sie sichtbaren Zustand und die Anzahl Audit-Zeilen ohne gehaltenen Snapshot. Nur in der Rollback-Zeile wird die Transaktion ausdrücklich offen gehalten. Keine Zeitsteuerung oder parallele Threads. Python 3.12.16 / SQLite 3.55.0 und .NET SDK 10.0.404, Runtime 10.0.15, Microsoft.Data.Sqlite 10.0.15 / SQLite 3.53.3, Pooling aus, Linux x64.

| Versuch | Adapter / changes() | Zuwachs total_changes() auf A | Zustand von B (Task / Audit-Zeilen) |
| --- | ---: | ---: | --- |
| UPDATE auf bereits vorhandenen Wert pending | 1 / 1 | 2 | pending / 1 (Audit old = new) |
| Dasselbe Update mit zusätzlicher Bedingung state <> 'pending' | 0 / 0 | 0 | pending / 0 |
| Bedingte Zustandsänderung pending → running | 1 / 1 | 2 | running / 1 |
| Bedingte Zustandsänderung in offener Transaktion | 1 / 1 | 2 | pending / 0 (A sieht running / 1) |
| Nach Rollback dieser Transaktion | – / 1 | 2 | pending / 0 (auch A) |
| View-Update mit INSTEAD OF-Trigger | 0 / 0 | 2 | running / 1 |
| Zweiter Versuch pending → running nach bestätigtem ersten Claim | 0 / 0 | 0 | running / 1 |

**Was die Zahl tatsächlich zählt:** Die [SQLite-API changes](https://www.sqlite.org/c3ref/changes.html) zählt Änderungen des zuletzt beendeten direkten DML-Statements, nicht zusätzliche Trigger-/Referenzwirkungen. [total_changes](https://www.sqlite.org/c3ref/total_changes.html) summiert die Änderungen der Verbindung einschließlich der tatsächlich ausgeführten DML-Operationen in Triggern; die nur virtuellen View-Zeilen werden nicht mitgezählt. Im konkreten Versuch zählt deshalb das UPDATE der Task-Zeile auch bei gleichem Wert einmal und der Audit-INSERT einmal. Die View-Zeile selbst zählt dagegen null, während beide realen Tabellen geändert werden. Nach Rollback sind die beiden zuvor gezählten Änderungen nicht mehr im Datenbestand, die beobachteten Zähler fallen aber nicht zurück. Das belegt keine physischen Schreibvorgänge oder dauerhaft bestätigte Daten.

**Adapter und Originalquellen:** In [CPython 3.12.16 cursor.c](https://github.com/python/cpython/blob/v3.12.16/Modules/_sqlite/cursor.c) wird der Rowcount für das DML bei SQLITE_DONE aus sqlite3_changes übernommen. In [Microsoft.Data.Sqlite 10.0.15 SqliteCommand.cs](https://github.com/dotnet/efcore/blob/v10.0.15/src/Microsoft.Data.Sqlite.Core/SqliteCommand.cs) gibt ExecuteNonQuery RecordsAffected des beendeten Readers zurück; der [SqliteDataReader](https://github.com/dotnet/efcore/blob/v10.0.15/src/Microsoft.Data.Sqlite.Core/SqliteDataReader.cs) verarbeitet dafür sqlite3_changes. Das passt in beiden Profilen zu den **tatsächlich** beobachteten Einzelergebnissen, nicht zu einer Garantie für beliebige Batches oder alle Provider. Die Funktion sqlite3VdbeSetChanges in [SQLite 3.53.3 vdbeaux.c](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/src/vdbeaux.c) und [3.55.0 vdbeaux.c](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/src/vdbeaux.c) setzt den letzten Zähler und addiert denselben Wert zum Gesamtzähler. Die unterschiedlichen Triggerpfade sind auch in [CREATE TRIGGER](https://www.sqlite.org/lang_createtrigger.html#instead_of_triggers) dokumentiert.

**Empfehlung für einen Task-Ledger:** Bei einer beabsichtigten Zustandsänderung die konkrete erlaubte Ausgangsrevision, Task-ID und den erwarteten Zustand in die WHERE-Bedingung aufnehmen. Bei null direkten Treffern nicht allein „keine Wirkung“ oder „schon durch mich erledigt“ annehmen: die geklärte Schema-/Triggersemantik und den aktuellen Datensatz, seine Operations-ID und gegebenenfalls seinen Auditstatus prüfen. Ist die Transaktion explizit, zuerst Commit abwarten; nach Rollback oder nicht eindeutigem Commit den tatsächlichen bestätigten Store-Zustand feststellen. Auch das ist kein Nachweis eines externen Effekts. Das [Handbuch Kap. 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) grenzt interne Transaktionen und externe Seiteneffekte bereits korrekt voneinander ab.

[Reproduktionsprojekt in Python und C# mit Sollausgabe](../../beispiele/sqlite-changes-evidence/README.md). Keine reale Task-Queue, kein produktiver Autorisierungstest, keine physische IO-/Crash-/Parallelitäts-, Pooling-, Mehrfachstatement- oder Exactly-once-Prüfung. Das einfache Beispiel verwendet NOT NULL für den Zustandswert; NULL- und Revisionslogik eines echten Ledgers müssen separat definiert und geprüft werden.

## Praxisprobe: Ein inneres RELEASE ist kein bestätigter Checkpoint

Ein Unterauftrag kann eine Savepoint-Grenze erfolgreich freigeben, obwohl der aufrufende Workflow noch eine Datenbanktransaktion offenhält. Ein nach außen übergebener "abgeschlossen"-Status wäre dann verfrüht. Die SQLite-Dokumentation unterscheidet den inneren Savepoint vom äußersten, der selbst die Transaktion eröffnet hat. Auch `ROLLBACK TO` beendet die Transaktion nicht; die benannte Marke bleibt bestehen.

**Eigene ausgeführte Gegenprobe am 02.01.2027:** Vier separate künstliche SQLite-Dateien mit je zwei physischen Verbindungen A/B. A führt explizite SQL-Befehle aus, B liest die bestätigte Zeilenzahl ohne offenen Snapshot. Python 3.12.16/SQLite 3.55.0 mit `isolation_level=None`; .NET SDK 10.0.404, Runtime 10.0.15, Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3, kein Pooling und kein ADO.NET-Transaktionsobjekt. Tatsächlicher Transaktionsstatus von A über `in_transaction` bzw. `sqlite3_get_autocommit`. Fremdschlüssel auf A explizit aktiviert.

| Aktion | A: Zeilen | B: Zeilen | Transaktion A aktiv |
| --- | ---: | ---: | --- |
| BEGIN, SAVEPOINT step, INSERT, RELEASE step | 1 | 0 | ja |
| Danach ROLLBACK außen | 0 | 0 | nein |
| SAVEPOINT root ohne BEGIN, INSERT, RELEASE root | 1 | 1 | nein |
| Innerer ROLLBACK TO nach zweitem INSERT | 1 | 0 | ja |
| Neuer INSERT, wieder ROLLBACK TO derselben Marke | 1 | 0 | ja |
| RELEASE step, RELEASE root | 1 | 1 | nein |
| Deferred FK verletzt, inneres RELEASE step | 1 | 0 | ja |
| Äußerstes RELEASE root scheitert mit 787 | 1 | 0 | ja |
| Fehlenden Elternsatz ergänzen, RELEASE root erneut | 1 | 1 | nein |

Die letzten drei Zeilen zählen die Kind-/Nachweiszeilen. In beiden Laufzeitprofilen liefert das innere RELEASE trotz ungültiger verzögerter Fremdschlüsselreferenz keinen Fehler; das äußerste RELEASE scheitert dagegen mit SQLITE_CONSTRAINT_FOREIGNKEY (787). Die Transaktion und der unbestätigte Kind-Datensatz bleiben erhalten; nach kontrollierter Reparatur gelingt derselbe äußere Abschluss. Eine Wiederholung des ursprünglichen INSERT wäre hier falsch.

**Primärquellen:** [SQLite SAVEPOINT, RELEASE und ROLLBACK TO](https://www.sqlite.org/lang_savepoint.html), [verzögerte Fremdschlüssel](https://www.sqlite.org/foreignkeys.html#fk_deferred), [Autocommit](https://www.sqlite.org/c3ref/get_autocommit.html). In beiden geprüften Originalständen [SQLite 3.53.3 vdbe.c, OP_Savepoint](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/src/vdbe.c#L3873-L3956) und [3.55.0](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/src/vdbe.c#L4062-L4145) ist der Commit-Pfad ausdrücklich an den äußersten Transaktions-Savepoint gekoppelt; der Deferred-FK-Check liegt vor dem AutoCommit-Wechsel. Innere Savepoints laufen über den separaten Btree-Savepoint-Pfad. Das stimmt mit den tatsächlichen Tests überein.

**Konsequenz für den Agent-Host:** Der Aufrufer einer untergeordneten SQLite-Funktion muss wissen, wem die äußere Transaktion gehört. Markiere einen zwischengespeicherten Arbeitsschritt nicht als bestätigt, solange noch eine äußere Transaktion offen ist. Erst deren bestätigter Abschluss (und gegebenenfalls das gezielte erneute Lesen des bestätigten Zustands) darf als Ledger-Nachweis gelten. Bei unklarem oder fehlgeschlagenem Abschluss den Zustand klären, keine externe Aktion starten. Das [Handbuch 7.6 Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) grenzt interne Transaktionen und externe Wirkungen bereits korrekt ab.

[Reproduktionsprojekt in Python und C# mit Sollausgabe](../../beispiele/sqlite-savepoint-evidence/README.md). Kein Prozessabsturz, keine Stromausfall-, fsync-, Parallelitäts-, Multi-Host-, echte Queue- oder Exactly-once-Prüfung; Sichtbarkeit auf B ist keine physische Dauerhaftigkeitsmessung. Die Kernversionen unterscheiden sich, daher kein isolierter Treibervergleich.

## Praxisprobe: Ein Constraint-Fehler beweist keinen unveränderten Stand

Ein Worker möchte mehrere vorbereitete Ledger-Einträge speichern. Der zweite Eintrag verletzt einen eindeutigen Schlüssel. Der gleiche Fehlercode kann – abhängig von der Konfliktstrategie – bedeuten, dass der gesamte Auftrag zurückgerollt wurde, frühere Anweisungen unverändert offen sind oder vorherige Zeilen desselben Statements bereits erhalten blieben. In Autocommit können solche Teiländerungen sogar schon für eine zweite Verbindung sichtbar sein.

**Ausgeführt am 02.01.2027:** Sieben gemeinsame künstliche Profile, je eine temporäre Datenbank mit zwei unabhängigen Verbindungen A/B. Anfangszustand ID 1 mit UNIQUE-Schlüssel existing. In der expliziten Transaktion wird zuerst ID 9 eingetragen, danach folgt ein einzelnes `INSERT OR … INTO ledger VALUES (2,'new'),(3,'existing'),(4,'later')`. ID 3 kollidiert mit ID 1. B liest die bestätigten IDs ohne gehaltenen Lesesnapshot. Der Test erfasst den erweiterten SQLite-Fehlercode 2067 (SQLITE_CONSTRAINT_UNIQUE) bzw. Erfolg 0, exakte IDs statt bloßer Zeilenzähler und den offenen Transaktionszustand. Python 3.12.16 / SQLite 3.55.0 und .NET SDK 10.0.404 / Runtime 10.0.15, Microsoft.Data.Sqlite 10.0.15 / SQLite 3.53.3 (Pooling aus), Linux x64.

| Modus und Host-Entscheidung | Code | A / B unmittelbar nach Statement | Transaktion A offen? | A und B nach der Entscheidung |
| --- | ---: | --- | --- | --- |
| ABORT, danach COMMIT | 2067 | 1,9 / 1 | ja | 1,9 |
| FAIL, danach COMMIT | 2067 | 1,2,9 / 1 | ja | 1,2,9 |
| FAIL, danach ROLLBACK | 2067 | 1,2,9 / 1 | ja | 1 |
| ROLLBACK, keine weitere Anweisung | 2067 | 1 / 1 | nein | 1 |
| IGNORE, danach COMMIT | 0 | 1,2,4,9 / 1 | ja | 1,2,4,9 |
| REPLACE, danach COMMIT | 0 | 2,3,4,9 / 1 | ja | 2,3,4,9 |
| FAIL ohne explizite Transaktion (keine ID 9) | 2067 | 1,2 / 1,2 | nein | 1,2 |

**Warum?** In der [SQLite-Konfliktdokumentation](https://www.sqlite.org/lang_conflict.html) sind die Strategien ausdrücklich verschieden. ABORT setzt die Änderungen des fehlgeschlagenen Statements zurück, lässt aber frühere Anweisungen offen. FAIL erhält bei einem anwendbaren Konflikt schon verarbeitete Zeilen; IGNORE überspringt die konfliktbehaftete Zeile und setzt fort. REPLACE kann die kollidierende vorhandene Zeile entfernen (hier ID 1) und durch eine neue ersetzen. Das ist nicht das gleiche wie ein gezieltes UPDATE der vorhandenen ID und nicht mit UPSERT zu verwechseln. Diese Tabelle gilt für den getesteten UNIQUE-Konflikt; Fremdschlüssel- und andere Fehlerarten haben teilweise andere Regeln.

In `sqlite3VdbeHalt` erkennt SQLite bei einem OR-FAIL-Konflikt den Pfad, der im Autocommit-Modus bei erfüllten Bedingungen den verbleibenden Stand committen kann. Innerhalb einer expliziten Transaktion unterscheidet der VDBE die Freigabe der Statement-Änderungen für FAIL, deren Rollback für ABORT und das Rollback der gesamten Transaktion. Beide geprüften Originaldateien zeigen diese Verzweigung: [SQLite 3.53.3 vdbeaux.c](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/src/vdbeaux.c#L3391-L3456) und [3.55.0 vdbeaux.c](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/src/vdbeaux.c#L3459-L3524); [sqlite3_get_autocommit](https://www.sqlite.org/c3ref/get_autocommit.html) dient der Prüfung des tatsächlichen Transaktionszustands. Die beiden Adapterprofile messen diesen Zustand getrennt vom Fehler.

**Konsequenz für eine Arbeitsakte:** Verwende bewusst gewählte Konfliktregeln und explizite Transaktionen. Bei erwarteter All-or-nothing-Semantik entscheide nach einem Fehler nur auf Basis des tatsächlichen Transaktionszustands; wenn sie noch offen ist, rolle den gesamten fachlichen Schritt zurück. Stelle bei bereits beendetem Zustand den tatsächlichen Bestand anhand stabiler IDs fest, bevor du den Auftrag erneut ausführst. IGNORE-Erfolg ist kein Nachweis, dass alle vorgesehenen Zeilen gespeichert wurden; REPLACE kann eine bestehende Identität entfernen. Externe Tool-Effekte erst nach erfolgreich bestätigtem und geprüftem fachlichem Commit auslösen. Das [Handbuch 7.6 Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) trennt intern atomare Änderungen und externe Wirkungen bereits korrekt; die gewählte Konfliktpolitik ist eine zusätzliche Voraussetzung für diesen internen Vertrag.

[Gemeinsame Reproduktion und Sollausgabe](../../beispiele/sqlite-conflict-batch/README.md). Je drei wiederholte Läufe beider Adapter mit identischen 21 Ausgabezeilen. Kein produktiver Queue-/Outbox-Test, keine Parallelität, Crash-/fsync-/Migrations-/Exactly-once-Abnahme. Eine für B sichtbare Änderung ist kein alleiniger Nachweis für physische Dauerhaftigkeit bei Stromausfall.

## Was das für deine Queue bedeutet

- **Kurz reservieren, dann arbeiten.** Den Claim in einer kurzen Transaktion abschließen. Erst danach die Inferenz oder einen Tool-Aufruf starten.
- **Sperre und leere Queue getrennt behandeln.** `SQLITE_BUSY` sagt in der Probe, dass der zweite Schreibversuch gerade nicht möglich ist, nicht, dass keine Arbeit vorliegt. Wiederholungen begrenzen und getrennt von fachlichen Auftragsversuchen zählen.
- **Nach dem Start bleibt der Wiederanlauf eine eigene Frage.** Ein gültiger Claim verhindert nicht automatisch doppelte Effekte nach einem Worker-Absturz. Dafür gibt es das [Crash-Labor am separaten Ziel](crash-nach-ziel-commit.md).

Die Proben messen keinen Durchsatz. Sie prüfen weder Multi-Host-Betrieb noch Lease-Übernahme; der .NET-Test bezieht sich ausschließlich auf das oben benannte Provider-Profil. Ein [separates Labor in C# und Python](../dotnet/sqlite-wal-checkpoint-und-lesesnapshot.md) zeigt, wie ein lesender Snapshot den WAL-Checkpoint beeinflusst, nicht wie eine Queue Aufträge reserviert.

## Quellen

- SQLite: [RETURNING und Commit](https://www.sqlite.org/lang_returning.html#acid_changes), [Isolation und WAL](https://www.sqlite.org/isolation.html), [Transaktionsmodi](https://www.sqlite.org/lang_transaction.html#deferred_immediate_and_exclusive_transactions), geprüft am 09.12.2026.
- [Checkpoints im technischen Handbuch, Beispielcode](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/checkpoints.py) als Vergleich: dort sequenzielle Reservierung eines konkreten Tasks; hier Auswahl aus einer Queue bei überlappenden Transaktionen.
