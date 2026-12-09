---
title: "Transactional Outbox: Auftrag gespeichert, Worker noch nicht geweckt"
kind: guide
updated: 2026-12-09
tags: [postgresql, outbox, agentic, persistenz, testing]
description: "Eine lokale PostgreSQL-Übung prüft, ob die Zustellung nach einem Prozessende noch auffindbar ist."
---

# Transactional Outbox: Auftrag gespeichert, Worker noch nicht geweckt

Die Anwendung speichert einen Auftrag, beendet sich aber, bevor sie den Worker weckt. Wenn die Information zum Wecken nur im Arbeitsspeicher stand, ist sie weg. Eine **Transactional Outbox** speichert den Auftrag und die noch ausstehende Zustellung gemeinsam in einer Datenbanktransaktion. Ein späterer Prozess kann ausstehende Einträge wiederfinden.

## Was die Übung prüft

Die [Python-Probe mit PostgreSQL 19 und `psql`](../../beispiele/postgresql-auftragsaufnahme/outbox_probe.py) legt zwei Tabellen an: Aufträge und ausstehende Nachrichten. Auch bei einer Wiederholung soll für denselben Auftrag nur ein Eintrag vom Typ `worker-ready` existieren.

| Unterbrechung | Erwartetes und beobachtetes Ergebnis |
| --- | --- |
| SQL-Sitzung endet, ohne den Commit auszuführen. | Eine neue Sitzung findet weder den Auftrag noch den Outbox-Eintrag. |
| Der Testprozess endet absichtlich nach dem Commit, bevor er eine Quittung ausgibt. | Die neue Sitzung findet Auftrag und Outbox-Eintrag gemeinsam. |
| Der Aufrufer reicht denselben Auftrag nochmals ein. | Dieselbe Auftrags-ID, weiterhin genau ein Outbox-Eintrag. |

**Gemessen am 09.12.2026:** Debian 13 x64, PostgreSQL 19.0, Python 3.12.16; zwei frische Datenbanken, je drei Prüfungen, gleiche Konsolenausgabe. Der Testserver wurde danach gestoppt.

**Selbst ausprobieren:** Python 3.12 und `psql` 19; einen frischen und wegwerfbaren PostgreSQL-19-Cluster auf Loopback verwenden. Lege eine leere Datenbank mit Namen `intake_lab_…` an. Setze `PGHOST=127.0.0.1`, den lokalen `PGPORT` ab 20000, `PGDATABASE`, `PGUSER` und `ALLOW_DISPOSABLE_PG=1`. Aus dem Repo starte `python3 beispiele/postgresql-auftragsaufnahme/outbox_probe.py` ohne `-O`, damit die Prüfungen aktiv sind. Das Konto benötigt Rechte zum Anlegen der beiden Testtabellen. Keine vorhandene Datenbank verwenden.

## Was die Anwendung danach noch tun muss

- **Ausstehende Einträge suchen und bearbeiten.** Das Labor findet sie über eine frische Verbindung. Ein produktiver Relay braucht darüber hinaus Zustandsübergänge, begrenzte Wiederholungen und Beobachtbarkeit.
- **Empfang und Wirkung getrennt quittieren.** Ein Outbox-Eintrag belegt, dass eine Nachricht noch zuzustellen ist. Er belegt weder, dass ein Worker gestartet wurde, noch dass dessen Tool eine Wirkung erzielt hat.
- **Eine erneute Zustellung einplanen.** Wenn ein Relay nach dem Senden, aber vor seiner Quittung ausfällt, kann es dieselbe Nachricht erneut senden. Der Empfänger braucht einen eigenen Idempotenzvertrag. Der [Crash nach dem Ziel-Commit](../agentic/crash-nach-ziel-commit.md) zeigt diese zweite Grenze getrennt.

Die Probe prüft keine Worker-Ausführung, keinen Versand, keinen Broker, keinen Stromausfall und keine mehrere Systeme überspannende Transaktion. Der [PostgreSQL-Test zur Auftragsannahme](postgresql-auftragsaufnahme-mit-do-select.md) beschreibt, welche Auftrags-ID bei konkurrierenden Aufrufen zurückkommt.

## Quellen

- [PostgreSQL 19: Transaktionen](https://www.postgresql.org/docs/19/tutorial-transactions.html), geprüft am 09.12.2026.
- [AWS Prescriptive Guidance: Transactional Outbox Pattern](https://docs.aws.amazon.com/prescriptive-guidance/latest/cloud-design-patterns/transactional-outbox.html) zum Muster und zu wiederholten Zustellungen. Das Labor nutzt keine AWS-Dienste.
