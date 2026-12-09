---
title: "PostgreSQL-Worker: Zeilensperre, Lease und Generation auseinanderhalten"
kind: guide
updated: 2026-12-09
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

## Grenzen für den eigenen Worker

Ein leerer Claim kann bedeuten, dass gerade **kein geeigneter, nicht gesperrter Auftrag** gefunden wurde. Er bedeutet nicht zwingend, dass die Queue leer ist. `SKIP LOCKED` garantiert keine strikte Reihenfolge und überspringt keine allgemeine Tabellensperre. Der Test misst weder Durchsatz noch Wartezeit unter Last.

Die Generation schützt den Abschluss **im Auftrags-Store**. Sie verhindert keine bereits laufende externe Wirkung. Dafür muss das Ziel selbst einen gültigen Versuch prüfen oder eine stabile Ereignis-ID deduplizieren. [Outbox und wiederholte Zustellung](postgresql-transactional-outbox.md#folgeprobe-der-empfänger-hat-gespeichert-die-quittung-fehlt) prüfen diesen anderen Teil.

**Quelle:** [PostgreSQL 19: SELECT und Locking Clause](https://www.postgresql.org/docs/19/sql-select.html#SQL-FOR-UPDATE-SHARE), geprüft am 09.12.2026.
