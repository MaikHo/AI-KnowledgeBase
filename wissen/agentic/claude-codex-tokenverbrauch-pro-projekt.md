---
title: "Claude Code und Codex: Tokenverbrauch pro Projekt zuordnen"
kind: guide
updated: 2026-12-12
tags: [agentic, claude-code, codex, kosten, observability]
description: "Modellaufrufe und Subagenten erfassen, ohne Nutzungsdaten mit einer Abrechnung zu verwechseln."
---

# Claude Code und Codex: Tokenverbrauch pro Projekt zuordnen

[Markus Joos](https://de.linkedin.com/posts/markus-joos-0084a6264_claudecode-codex-ki-activity-7537283136565604352-xidA) beschreibt zentrale Hooks für Modelle, Tokens und Projektkosten einschließlich Subagenten. Der Beitrag belegt, dass er diesen Ansatz beschreibt, aber nicht die Vollständigkeit seines Collectors oder die Zahl der enthaltenen Tokens eines Abos.

| Laufzeit | Dokumentierter Messpunkt | Grenze |
| --- | --- | --- |
| Codex | [PreModelRequest/PostModelRequest](https://learn.chatgpt.com/docs/hooks#premodelrequest-and-postmodelrequest) melden Modellversuche mit `turn_id` und Subagent-Kennung, sofern vorhanden. `PostModelRequest` liefert `token_usage` oder `null`. | Subagenten-Hooks teilen die Session-ID mit dem Parent; die Session-ID allein identifiziert keinen Versuch. Ein Turn kann mehrere Versuche enthalten. `null` ist kein gemeldeter Nullverbrauch. |
| Claude Code | [API-Request-Ereignis](https://code.claude.com/docs/en/monitoring-usage#api-request-event) dokumentiert Modell, Request-ID soweit vorhanden, `query_source`, Input, Output, Cache-Reads und Cache-Writes sowie geschätzte Kosten. | Der bei [SubagentStop](https://code.claude.com/docs/en/hooks#subagentstop) dokumentierte Transcript-Pfad ist kein eigener Usage-Zähler. Ein Modellname oder Subagent-Typ belegt noch keine lückenlose Zuordnung. `cost_usd` ist laut Anbieter eine Schätzung, keine Rechnung. |

**Kleiner gemeinsamer Vertrag für C# und Python:** Auftragsprojekt beim Start explizit setzen und an Kindläufe vererben. Pro Versuch kontrolliert eine Identität verwenden, etwa projektintern aus Run, Turn, Agent und Attempt, sofern diese sauber korrelierbar sind. Persistiere nur Projektkennung, Lauf-/Versuchskennung, Modell, Zählwerte, Status und Belegqualität. Keine Prompts, Antworten, Transcript-Dateien oder lokalen Projektpfade für diese Zählung speichern. Nimm eine Datenquelle pro Modellversuch als führend; addiere nicht Request-Events, Transcripttotale und Sitzungssumme übereinander. Bei nicht auflösbarer Zuordnung als unbekannt ausweisen.

**Prüfidee, nicht ausgeführt:** Ein Hauptlauf erzeugt einen Modellversuch, ein Subagent zwei (davon einer fehlgeschlagen ohne Tokenfeld), und ein Telemetrieereignis wird doppelt zugestellt. Erwartung: drei Versuche, ein Tokenbeleg fehlt, kein doppelter Kosteneintrag. Abopreis, interne Verteilung, geschätzter API-Gegenwert und tatsächliche Zusatzkosten getrennt ausweisen. So lässt sich Verbrauch vergleichen, ohne ein universelles Abo-Kontingent zu behaupten. Quellen geprüft am 12.12.2026; keine Hooks installiert oder privaten Protokolle gelesen.
