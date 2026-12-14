---
title: "PostgreSQL-Worker: Zeilensperre, Lease und Generation auseinanderhalten"
kind: guide
updated: 2026-12-14
tags: [postgresql, workers, queue, lease, agentic]
description: "Zwei PostgreSQL-Sitzungen testen SKIP LOCKED, die Übernahme eines abgelaufenen Auftrags und die Abschlussprüfung."
---

# PostgreSQL-Worker: Zeilensperre, Lease und Generation auseinanderhalten

Worker A reserviert Auftrag 1. Während die Transaktion offen ist, soll Worker B mit Auftrag 2 weiterarbeiten können. Danach muss die Datenbank wissen, wer für Auftrag 1 zuständig ist, auch wenn sie dafür keine Transaktion mehr offen hält.

- **Zeilensperre:** Schützt die kurze Reservierungstransaktion. `SKIP LOCKED` überspringt eine bereits gesperrte Zeile, statt auf ihren Lock zu warten.
- **Lease:** Speichert, welcher Worker den Auftrag bis wann bearbeiten darf. Das gilt nach dem Commit weiter, ohne beim Modellaufruf eine Datenbanktransaktion offen zu halten.
- **Generation:** Wird bei einer erneuten Übernahme erhöht. Beim Abschluss prüft der Store Besitzer, Generation und gültige Lease; ein verspäteter Abschluss aus einem alten Versuch zählt nicht.

## Direkt ausprobieren

Der [Python-Test](../../beispiele/postgresql-auftragsaufnahme/worker_claim_probe.py) benutzt zwei physische `psql`-Sitzungen und eine dritte für den Kontrollblick. Mit einer neuen, wegwerfbaren PostgreSQL-19-Datenbank namens `intake_lab_…`, den [gleichen lokalen Verbindungsvariablen wie in der Outbox-Übung](postgresql-transactional-outbox.md#was-die-übung-prüft) und Python 3.12:

```sh
python3 beispiele/postgresql-auftragsaufnahme/worker_claim_probe.py
```

Ohne `-O` ausführen. Die Probe legt eine Testtabelle an. Sie bestimmt die Reihenfolge über tatsächlich offene Transaktionen; die Lease-Zeit ist eine synthetische Zahl und keine Wartezeit von zehn Sekunden.

| Testablauf | Beobachtung |
| --- | --- |
| A hält den Claim für Auftrag 1 offen. B versucht einen Claim. | B reserviert und committet Auftrag 2, bevor A seine Transaktion beendet. |
| A macht Rollback. | Auftrag 1 ist wieder verfügbar und lässt sich neu reservieren. |
| Ein neuer Worker fragt vor bzw. am Lease-Ablauf an. | Vor Ablauf keine Übernahme; am Ablauf dieselbe Auftrags-ID mit der nächsten Generation. |
| Der alte und der neue Besitzer wollen abschließen. | Der alte Versuch ändert keine Zeile. Der neue Abschluss wird aus der dritten Verbindung bestätigt. |

**Gegenprobe:** Entfernt man in der Testkopie `SKIP LOCKED`, wartet B am ersten Auftrag statt Auftrag 2 zu reservieren. Das gesetzte Testlimit führt dann zu einem Lock-Timeout. Das kurze Limit dient der Abnahme, nicht der Produktionskonfiguration.

**Ausgeführt am 09.12.2026:** Debian 13 x64, PostgreSQL 19.0, Python 3.12.16; zwei frische Testdatenbanken, je vier Sollfälle mit gleicher Ausgabe. Der Lock-Timeout trat in der Gegenprobe ein. Der Testserver wurde danach gestoppt.

## Folgeprobe: Ein Heartbeat kann keine abgelaufene Lease wiederbeleben

Ein **Heartbeat** ist hier ein Verlängerungsversuch für eine laufende Reservierung. Der Worker übermittelt Auftrags-ID und Generation. Die Datenbank verlängert nur, wenn der Auftrag nicht abgeschlossen ist, Besitzer und Generation passen und die bisherige Lease zum Prüfzeitpunkt noch gültig ist. Sie prüft diese Bedingungen im selben `UPDATE`, das die Laufzeit ändert.

Der [Heartbeat-Test](../../beispiele/postgresql-auftragsaufnahme/lease_heartbeat_probe.py) benutzt wieder die synthetische Uhr. Die Zahlen sind Testzeitpunkte, keine Empfehlung zur Dauer einer Lease.

| Situation | Beobachtung |
| --- | --- |
| Generation 1 hat eine Lease bis 10; ein Heartbeat kommt bei 6. | Die Lease läuft jetzt bis 16. Ein älterer Verlängerungswert verkürzt sie nicht. |
| Der nächste Heartbeat trifft genau bei 16 ein. | Keine Zeile wird geändert. Erst ein neuer Claim darf den Auftrag übernehmen. |
| Der neue Versuch hat denselben Worker-Namen, aber Generation 2. | Der alte Heartbeat bleibt wirkungslos. Nur Generation 2 kann verlängern. |
| Generation 2 hat den Auftrag bereits abgeschlossen. | Ein weiterer Heartbeat reaktiviert ihn nicht. |

**Ausgeführt am 09.12.2026:** Debian 13 x64, PostgreSQL 19.0, Python 3.12.16; zwei frische Testdatenbanken, dieselbe Ausgabe. Zum Nachbauen mit den Verbindungseinstellungen oben `python3 beispiele/postgresql-auftragsaufnahme/lease_heartbeat_probe.py` ausführen. Die Probe legt eine Tabelle an; verwende eine neue Testdatenbank.

Im Betrieb sollte die Anwendung die Zeitgrenze nicht aus einer vom Client frei übermittelten Uhr ableiten. PostgreSQL unterscheidet den Transaktionsbeginn (`now()`), den Statementbeginn und die tatsächliche Uhrzeit beim Funktionsaufruf. [PostgreSQL 19: Zeitfunktionen](https://www.postgresql.org/docs/19/functions-datetime.html#FUNCTIONS-DATETIME-CURRENT). Welche Grenze die Anwendung braucht, hängt auch von Wartezeiten an Locks ab. Der Test belegt die Zustandsübergänge, nicht die Eignung einer Produktionsuhr oder den genauen Heartbeat-Rhythmus.

## Grenzen für den eigenen Worker

Ein leerer Claim kann bedeuten, dass gerade **kein geeigneter, nicht gesperrter Auftrag** gefunden wurde. Er bedeutet nicht zwingend, dass die Queue leer ist. `SKIP LOCKED` garantiert keine strikte Reihenfolge und überspringt keine allgemeine Tabellensperre. Der Test misst weder Durchsatz noch Wartezeit unter Last.

Die Generation schützt den Abschluss **im Auftrags-Store**. Sie verhindert keine bereits laufende externe Wirkung. Dafür muss das Ziel selbst einen gültigen Versuch prüfen oder eine stabile Ereignis-ID deduplizieren. [Outbox und wiederholte Zustellung](postgresql-transactional-outbox.md#folgeprobe-der-empfänger-hat-gespeichert-die-quittung-fehlt) prüfen diesen anderen Teil.

**Quelle:** [PostgreSQL 19: SELECT und Locking Clause](https://www.postgresql.org/docs/19/sql-select.html#SQL-FOR-UPDATE-SHARE), geprüft am 09.12.2026.

**Nächste Probe:** [Eine Lease erst nach der Sperrwartezeit prüfen](postgresql-lease-zeit-nach-zeilensperre.md). Dort wartet PostgreSQL tatsächlich auf eine Zeilensperre; die Gegenprobe zeigt, wie `now()` eine bereits abgelaufene Lease fälschlich verlängert.

**Reihenfolge und Sperren (Quellenprüfung PostgreSQL 18, 12.12.2026):** `ORDER BY` legt die Sortierung der Kandidaten fest. `SKIP LOCKED` lässt gesperrte Zeilen aus: Ein Worker darf einen späteren Eintrag übernehmen, während ein früherer belegt ist. Darum nicht als striktes FIFO oder garantierte Reihenfolge veröffentlichen. Die Referenz nennt zusätzlich für `ORDER BY` mit Sperrklausel unter `READ COMMITTED` den Fall, dass sich Sortierwerte während einer Sperrwartezeit ändern; das ist ein eigener Effekt und nicht die Erklärung für das Überspringen gesperrter Einträge. [PostgreSQL 18: Locking Clause](https://www.postgresql.org/docs/18/sql-select.html#SQL-FOR-UPDATE-SHARE). Kein neuer Laufzeittest.

**Beim Umbau auf eine CTE (Quellenprüfung PostgreSQL 18, 13.12.2026):** Wenn eine `WITH`-Abfrage die Kandidaten aus der Queue-Tabelle auswählt, muss die Sperrklausel innerhalb dieser Abfrage stehen, falls sie deren Zeilen tatsächlich reservieren soll. Eine nur außen angegebene Sperrklausel greift laut Referenz nicht auf die referenzierte `WITH`-Abfrage durch. Bei Joins zusätzlich prüfen, ob `FOR UPDATE OF <Queue-Alias>` die Sperre auf die beabsichtigte Tabelle begrenzt. [PostgreSQL 18: Locking Clause](https://www.postgresql.org/docs/18/sql-select.html#SQL-FOR-UPDATE-SHARE). Diese Prüfung betrifft die Platzierung der Sperre, nicht Lease, Fencing oder einen neuen Laufzeitnachweis.

### Beim Reservieren nicht über `OFFSET` blättern

[PostgreSQL 18: Sperrklausel in SELECT](https://www.postgresql.org/docs/18/sql-select.html#SQL-FOR-UPDATE-SHARE) unterscheidet zwei Arten des Überspringens: `SKIP LOCKED` wartet nicht auf fremde Zeilensperren. Zeilen, die dieselbe sperrende Abfrage mit `OFFSET` aus ihrer Ausgabe auslässt, werden dagegen laut Referenz trotzdem gesperrt. `LIMIT` begrenzt, wie viele Zeilen die Abfrage zurückliefert; es hebt diese zusätzlichen Sperren durch `OFFSET` nicht auf.

Darum die Reservierung nicht wie die Seitennavigation eines Dashboards behandeln. Der Worker fragt pro kurzer Transaktion erneut nach geeigneten, sortierten Kandidaten mit einer begrenzten Stapelgröße und **ohne** `OFFSET`. Ein gelesener Dashboard-Eintrag ist keine Reservierungsquittung. Quellenprüfung: 13.12.2026. Die bestehende Zwei-Sitzungs-Probe enthält keinen Offset-Test; dieser Sonderfall wurde nicht ausgeführt.

### Nach Verbindungsabbruch: Erst wieder zuhören, dann offene Aufträge lesen

`LISTEN` ist in PostgreSQL 18 an die Datenbanksitzung gebunden und wird erst mit dem Commit wirksam. Wenn die Sitzung endet, endet die Registrierung. Beim Start und nach einer unterbrochenen Verbindung daher erst `LISTEN` ausführen und committen, danach in einer neuen Transaktion die offenen Aufträge aus der Tabelle lesen. Früh eintreffende Hinweise können sich auf Aufträge beziehen, die der Abgleich bereits gesehen hat.

`NOTIFY` wartet auf den Commit der sendenden Transaktion. Gleicher Kanal und identischer Inhalt können innerhalb derselben Transaktion zusammenfallen. Verwende den Hinweis deshalb nur als Signal zum Nachsehen, nicht als Zustellquittung, Auftragszähler oder Datenträger für vertrauliche Inhalte. Die Auftragszeile und der transaktionale Claim bleiben maßgeblich; ein begrenzter regelmäßiger Abgleich hilft, falls eine Verbindung ausfällt.

[PostgreSQL 18: LISTEN und Startreihenfolge](https://www.postgresql.org/docs/18/sql-listen.html#SQL-LISTEN-NOTES) · [PostgreSQL 18: NOTIFY, Transaktionen und identische Hinweise](https://www.postgresql.org/docs/18/sql-notify.html), geprüft 14.12.2026. **Testentwurf, nicht ausgeführt:** Eine Listener-Verbindung beenden, in der Pause zwei synthetische Jobs speichern, Listener erneut registrieren und beide offenen IDs aus der Tabelle finden. Danach bei bestehender Anmeldung zwei Jobs mit identischem Hinweis in einer Transaktion speichern und genau zwei Claims, aber nur einen Hinweis erwarten. Keine Aussage zu Failover oder produktiver Latenz.

## Advisory Lock: Transaktionsende und Lease nicht verwechseln

**Quellenprüfung PostgreSQL 18, 14.12.2026:** [Advisory Locks](https://www.postgresql.org/docs/18/explicit-locking.html#ADVISORY-LOCKS) koordinieren kooperierende Anwendungen über einen vereinbarten Schlüssel. Ein Session-Lock bleibt bei einem Rollback bestehen; er endet erst durch vollständige Freigabe oder das Ende der Datenbanksitzung. Ein transaktionsgebundener Lock endet dagegen mit der Transaktion. Keiner der beiden belegt nach Ende der Sitzung, wem ein Auftrag fachlich gehört oder ob ein externer Effekt bereits eingetreten ist. Für diesen Nachweis sind der gespeicherte Auftrag und seine Zustandsübergänge maßgeblich; siehe auch [Handbuch: Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md).

**Geplante Gegenprobe, nicht ausgeführt:** Sitzung A nimmt in einer Transaktion einen Session-Lock und rollt zurück; Sitzung B versucht denselben Schlüssel mit `pg_try_advisory_xact_lock` und muss weiterhin `false` erhalten. Nach dem Ende von A muss B den Schlüssel erwerben können. Kontrollfall mit einem von A transaktionsgebunden genommenen Lock: B muss ihn bereits nach dem Rollback von A erwerben können. Beide Fälle getrennt vom Test eines persistenten Claims auswerten. Kein Pooling- oder Produktionsnachweis.

## .NET: Ein Timer-Tick ist kein gespeicherter Auftrag

**Quellenprüfung vom 14.12.2026:** [`PeriodicTimer.WaitForNextTickAsync`](https://learn.microsoft.com/en-us/dotnet/api/system.threading.periodictimer.waitfornexttickasync?view=net-10.0) fasst mehrere Ticks zwischen zwei Warteaufrufen zu einem Signal zusammen. Ein Abbruchtoken beendet nur den einzelnen Wait, nicht den Timer. `Dispose()` beendet den Timer und verwirft ein noch nicht abgeholtes Signal. Gleichzeitige Warteaufrufe mehrerer Consumer sind für dieselbe Instanz nicht vorgesehen. [Gepinnter .NET-Quellcode v10.0.15](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/System.Private.CoreLib/src/System/Threading/PeriodicTimer.cs#L118-L150).

**Folge:** Ein Timer eignet sich, einen Worker zum Prüfen fälliger Aufträge zu wecken. Wenn jedes Zeitfenster fachlich einzeln nachweisbar sein muss, braucht es einen dauerhaften Termin- oder Auftragsdatensatz und eine explizite Regel für verpasste Termine. Für eine Gegenprobe einen Worker absichtlich über drei Ticks beschäftigen: Nach seinem Ende darf er nicht aus einem einzigen Timer-Signal auf drei abgearbeitete Termine schließen. Danach den Prozess bei zwei gespeicherten fälligen Aufträgen neu starten und deren tatsächlichen Wiederanlauf getrennt prüfen. Kein neuer Laufzeittest.
