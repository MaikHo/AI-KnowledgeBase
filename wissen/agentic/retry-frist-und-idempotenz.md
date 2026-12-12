---
title: "Wiederanlauf: Wann dieselbe Operations-ID nicht mehr schützt"
kind: guide
updated: 2026-12-12
tags: [agentic, idempotenz, retry, wiederanlauf]
description: "Warum der Orchestrator die Aufbewahrungsfrist des Zielsystems kennen und späte Wiederholungen stoppen muss."
---

# Wiederanlauf: Wann dieselbe Operations-ID nicht mehr schützt

Der Zielservice hat einen Bericht gespeichert; die Antwort ging verloren. Solange er sich an die Operations-ID erinnert, kann ein erneuter Aufruf das vorhandene Ergebnis liefern. Räumt er seinen Deduplizierungsspeicher auf, kann dieselbe ID plötzlich einen zweiten Bericht erzeugen.

## Was öffentlich dokumentiert ist

- [Stripe API v1](https://docs.stripe.com/api/idempotent_requests): Schlüssel können ab einem Alter von 24 Stunden entfernt werden. Nach tatsächlicher Entfernung behandelt Stripe die Wiederverwendung des Schlüssels als neue Anfrage. Das bedeutet nicht, dass die Entfernung exakt nach 24 Stunden stattfindet.
- [Amazon SQS FIFO](https://docs.aws.amazon.com/AWSSimpleQueueService/latest/SQSDeveloperGuide/FIFO-queues-exactly-once-processing.html): Die dokumentierte Deduplizierung beim erneuten `SendMessage` gilt für ein Fünf-Minuten-Fenster. Sie ist kein Nachweis dafür, dass ein Empfänger seine fachliche Verarbeitung nur einmal ausführt.

Beide Primärquellen geprüft am 09.12.2026. Die Anbieter sind Beispiele für unterschiedliche Verträge, keine Empfehlungen und keine getesteten Dienste.

**HTTP-Grenze (Quellenprüfung 12.12.2026).** Laut [RFC 9110, Abschnitt 9.2.2](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.2.2) soll ein Client einen Request mit nicht idempotenter Methode nicht automatisch wiederholen, außer er kann die für diesen Aufruf tatsächlich idempotente Semantik belegen oder feststellen, dass die ursprüngliche Anfrage nicht angewendet wurde. Ein Verbindungsabbruch ohne Antwort ist nicht dieser Nachweis. Das RFC unterscheidet Client und Proxy: Ein Proxy darf nicht idempotente Requests nicht automatisch wiederholen; der Client soll einen bereits fehlgeschlagenen automatischen Retry nicht erneut automatisch wiederholen. Die Auftragsfrist aus diesem Beispiel ist ein Adaptervertrag, keine HTTP-Garantie. Keine erneute Ausführung des Labors.

## Direkt ausprobieren

```sh
node beispiele/wiederanlauf/retry-frist.js
```

Der [Test](../../beispiele/wiederanlauf/retry-frist.js) simuliert ein Ziel, das sich eine ID zehn synthetische Zeiteinheiten lang merkt. Die Frist gilt exklusiv, also nur für `t < 10`. Es gibt keine Netzwerkverbindung und keine reale Wartezeit.

| Ablauf | Erwartetes und beobachtetes Ergebnis |
| --- | --- |
| Antwort auf den ersten Aufruf fehlt; erneuter Versuch bei `t=9`. | Vorhandene Ergebnis-ID; eine Wirkung. |
| Erneuter Versuch genau bei `t=10`, mit lokaler Fristprüfung. | Keine Zustellung; Zustand `WIRKUNG_UNKLAR`; weiterhin eine Wirkung im Ziel. |
| Erneuter Versuch genau bei `t=10`, ohne Fristprüfung. | Dieselbe Operations-ID erzeugt eine zweite Wirkung. |
| Der erste Aufruf kam nie an; die Frist ist trotzdem abgelaufen. | Ebenfalls `WIRKUNG_UNKLAR`; das Ziel enthält keine Wirkung. |

**Ausgeführt am 09.12.2026:** Zwei Läufe mit Node.js 24.22.3 ergaben dieselben vier Meldungen. In der Gegenprobe wurde nur `>=` zu `>` geändert. Der Test scheiterte am Grenzfall: Der zweite Aufruf ging raus, und im Ziel lagen zwei Wirkungen vor. Das ist eine ausführbare Simulation, kein Anbieter-, Netzwerk- oder Datenbanktest.

## Konsequenz für den Orchestrator

1. **Vor dem ersten möglichen Versand speichern:** Operations-ID, unveränderlichen Nutzdaten-Fingerprint und die lokal berechnete Frist für automatische Wiederholungen. Die Frist leitet der Adapter aus dem dokumentierten Vertrag ab; ein erneuter Versuch oder eine neue Lease setzt sie nicht zurück.
2. **Nur innerhalb der Frist erneut senden:** Nicht darauf vertrauen, dass der Zielservice eine Anfrage noch vor Fristablauf verarbeitet, nur weil der Worker sie noch vorher losschickt. Zeitabweichungen, Warteschlangen, Transportdauer und SDK-Retries berücksichtigen. Fehlt eine belastbare Mindestfrist, nach unklarem Ausgang keinen automatischen Schreib-Retry allein auf die ID stützen.
3. **Nach Fristablauf zuerst abgleichen:** Das Ziel über eine belastbare fachliche Referenz prüfen. Ist die Wirkung nicht sicher feststellbar, den Auftrag mit diesem Grund zur Entscheidung vorlegen. Weder „erledigt“ noch „fehlgeschlagen“ behaupten: Beide Zielzustände sind mit einem verlorenen Beleg vereinbar.

Die [Lease-Generation](../dotnet/postgresql-worker-skip-locked-und-leases.md) bestimmt, welcher Worker im Task-Store schreiben darf. Die [Operations-ID](crash-nach-ziel-commit.md) hilft dem Ziel, einen wiederholten Auftrag zu erkennen. Die Retry-Frist begrenzt, wie lange sich der Orchestrator darauf verlassen darf.
