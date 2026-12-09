---
title: "PostgreSQL: Eine Lease erst nach der Sperrwartezeit prüfen"
kind: guide
updated: 2026-12-09
tags: [postgresql, workers, lease, agentic]
description: "Eine echte Zeilensperre zeigt, wie alte Zeitstempel einen abgelaufenen Heartbeat durchlassen."
---

# PostgreSQL: Eine Lease erst nach der Sperrwartezeit prüfen

Ein Worker meldet sich rechtzeitig, aber die Berechtigungsprüfung wartet auf eine Zeilensperre. Als sie weiterlaufen kann, ist seine Reservierung bereits abgelaufen. Soll der Worker trotzdem verlängern dürfen? Wenn die Regel „beim Prüfen noch gültig“ lautet, ist der Start des SQL-Befehls zu früh als Bezugspunkt.

## Drei Uhren im selben Befehl

| Funktion | Liefert laut PostgreSQL-Dokumentation |
| --- | --- |
| `now()` / `transaction_timestamp()` | Start der aktuellen Transaktion |
| `statement_timestamp()` | Zeitpunkt, an dem PostgreSQL die letzte Befehlsnachricht empfangen hat |
| `clock_timestamp()` | Aktuelle Systemzeit bei der Auswertung, auch innerhalb eines Befehls veränderlich |

Quelle: [PostgreSQL 19: Current Date/Time](https://www.postgresql.org/docs/19/functions-datetime.html#FUNCTIONS-DATETIME-CURRENT). Die Funktion allein legt nicht fest, **wann** die Abfrage sie auswertet. Für den geprüften Ablauf sperrt der Store die Zeile ausdrücklich zuerst und misst in einem Folgebefehl derselben Transaktion. Ohne diese Reihenfolge sollte man nicht davon ausgehen, dass der Zeitwert erst nach einer möglichen Sperrwartezeit entsteht.

## Reproduzierbare Probe

Der [Python-Test](../../beispiele/postgresql-auftragsaufnahme/lease_clock_probe.py) benötigt `psql`, Python und eine frische lokale PostgreSQL-19-Testdatenbank mit den [Verbindungsvariablen der Outbox-Übung](postgresql-transactional-outbox.md#was-die-übung-prüft). Ohne Python-Option `-O` ausführen:

```sh
python3 beispiele/postgresql-auftragsaufnahme/lease_clock_probe.py
```

1. Sitzung A sperrt die Jobzeile. Sitzung B versucht, dieselbe Zeile zu sperren.
2. Eine dritte Sitzung bestätigt mit `pg_blocking_pids`, dass tatsächlich A aufhält. A gibt die Zeile erst frei, nachdem die dritte Sitzung den Lease-Ablauf in der Datenbank beobachtet hat.
3. B vergleicht alle drei Uhren innerhalb des wartenden Befehls. Transaktions- und Befehlsstart liegen vor dem Ablauf, die nach dem Sperrerwerb ausgewertete aktuelle Datenbankzeit nicht.
4. B misst im abschließenden `UPDATE` einmal die aktuelle Zeit und verwendet denselben Wert für Prüfung und Verlängerung. Das Update ändert keine Zeile. Nach dem Commit bestätigt eine dritte Verbindung, dass die ursprüngliche Lease weiterhin abgelaufen ist.

**Gegenprobe:** Im abschließenden `UPDATE` nur die Zeile `SELECT clock_timestamp() AS checked_at` durch `SELECT now() AS checked_at` ersetzen. Die abgelaufene Lease wird fälschlich aktualisiert. Der Test bricht mit `ABGELAUFENE-LEASE: ['1']` ab; diese Testtransaktion wird nicht committet.

**Ausgeführt am 09.12.2026:** Zwei frische Datenbanken unter PostgreSQL 19.0 (Debian 13 x64) lieferten dieselben drei Prüfmeldungen. Eine dritte Datenbank wurde für die Gegenprobe genutzt. Sie scheiterte wie vorgesehen.

## Was davon in die Anwendung gehört

Der Store prüft Auftrags-ID, Besitzer, Generation und Ablauf zusammen. Wenn er null Zeilen aktualisiert, darf der Worker nicht so weiterarbeiten, als wäre die Verlängerung erfolgt. Die [Generation schützt zusätzlich gegen alte Versuche](postgresql-worker-skip-locked-und-leases.md#folgeprobe-ein-heartbeat-kann-keine-abgelaufene-lease-wiederbeleben). Die Datenbanktransaktion bleibt kurz und umschließt keinen Modell- oder Netzwerkaufruf.

Der Befund betrifft eine einzelne Datenbank und kontrollierte Sperrreihenfolge. Er ist kein Nachweis für eine monotone Systemuhr, garantierte Heartbeat-Intervalle, Gültigkeit bis zum Commit oder das Stoppen bereits laufender externer Arbeit.
