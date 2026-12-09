---
title: "OpenCode Go: Cloud-Anbieter mit gemeinsamem Modellbudget"
kind: guide
updated: 2026-12-09
tags: [opencode, provider, kosten]
---

# OpenCode Go: Cloud-Anbieter mit gemeinsamem Modellbudget

**Für private Coding-Experimente mit öffentlichen oder synthetischen Projekten interessant. Für einen vertraulichen Local-first-Workflow ist Go kein Ersatz für Ollama.** OpenCode ist der Client; Go ist der optionale gehostete Modellanbieter. Der Client braucht kein Go-Abo. Beim Go-Weg werden Modellanfragen extern verarbeitet, auch wenn Terminal und Dateien lokal bleiben.

## Preis und Verbrauch

Laut [Tarifseite](https://opencode.ai/de/console/go) und [Go-Dokumentation](https://opencode.ai/docs/console/go/#usage-limits), geprüft am 09.12.2026: Go $10, Go Plus $40 pro Monat, ggf. zuzüglich Steuer; Go Teams $20 pro Mitglied und Monat, mindestens zwei. Die Modellkontingente sind nicht additiv. Bei einem Modell mit hypothetischem $15-Gegenwert verbrauchen $1.50 Modellnutzung 10 %; bei einem zweiten mit $60-Gegenwert verbrauchen $6 weitere 10 %. Die Summe ist 20 %, unabhängig davon, dass Modelle gewechselt wurden. Genau deshalb sind die auf der Tarifseite geschätzten Anfragen **keine** Zahl nutzbarer Coding-Aufträge. Die Zeitfenster laufen parallel: fünf Stunden (20 %), Woche (50 %, Montag 00:00 UTC), Abrechnungsmonat. **Extra Usage** kann auf zahlungspflichtiges Guthaben ausweichen; bei Teams ist es laut Doku anfänglich aktiv.

## Modellroute und Daten

Go unterstützt laut Dokumentation auch externe Coding-Harnesses. Konkrete Angaben für [Claude Code](https://opencode.ai/docs/console/harnesses/claude-code/) und [Codex](https://opencode.ai/docs/console/harnesses/codex/) unterscheiden sich in API-Format und Endpoint. Transportkompatibilität bedeutet nicht gleiche Tool-, Streaming- oder Session-Semantik; ein explizites Profil pro Provider ist leichter auditierbar als ein globaler Wechsel. Der Anbieter erwartet für Coding-Clients stabile Sitzungskennung zur Zuordnung; das ist kein Ersatz für die eigene Projektakte.

[Training und Aufbewahrung](https://opencode.ai/docs/console/go/#privacy) hängen vom Endpoint ab: etwa Qwen3.8 Max 0 Tage laut Tabelle, GPT‑6 Luna bis zu 30 Tage für Abuse-Monitoring. Die Seite kennzeichnet bestimmte Gratisangebote ausdrücklich als Trainings-/Contributor-Modelle. **Keine Aufbewahrung** und **kein Training** sind verschiedene Angaben und bedeuten beide nicht **keine Datenübermittlung**. Nicht automatisch auf ein anderes Modell oder in einen anderen Datenraum ausweichen.

**Abnahmeidee:** Dieselbe öffentliche .NET-Fixture lokal und optional über ein ausdrücklich freigegebenes Go-Profil ausführen. Akzeptierte Diffs, echte Tests, Nacharbeit und Verbrauch pro akzeptiertem Auftrag zählen. Kein Abo, keine Einrichtungsänderung und kein Live-Aufruf für diese Quellenprüfung.

## Quellen

- [OpenCode Go: Tarife und Beispiele](https://opencode.ai/de/console/go) · [Limits, API und Privacy](https://opencode.ai/docs/console/go/) · [Console Billing](https://opencode.ai/docs/console/billing/).
