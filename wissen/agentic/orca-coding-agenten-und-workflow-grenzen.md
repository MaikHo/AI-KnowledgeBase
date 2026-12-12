---
title: "Orca: Coding-Agenten delegieren, ohne den Agent Host zu ersetzen"
kind: guide
updated: 2026-12-12
tags: [agentic, orca, opencode, n8n]
---

# Orca: Coding-Agenten delegieren, ohne den Agent Host zu ersetzen

Gemeint ist [stablyai/orca](https://github.com/stablyai/orca), die Desktop-Umgebung für Coding-Agenten mit Git-Worktrees und optionalen entfernten Hosts. Nicht gemeint ist das ähnlich benannte Kubernetes-Projekt Orka.

| Frage | Was die Originalquellen belegen |
| --- | --- |
| Kann ein Agent delegieren? | Die [Orchestrierungsdokumentation](https://orca.dev/docs/cli/orchestration) beschreibt Runs, Tasks, Dispatches, beaufsichtigte Worker, Nachrichten und Entscheidungspunkte. Ein Run ist Gruppierung und persistenter Posteingang; er plant oder platziert nicht selbst. Ein Dispatch ist ein Ausführungsversuch; das Abschlussereignis gehört zu diesem Versuch. |
| Geht das ohne manuelles Starten jedes Worktrees? | [Scheduled automations](https://orca.dev/docs/cli/automations) können Prompts nach Cron oder einem begrenzten RRULE-Schema für Zielrepo oder Workspace starten. Die Dokumentation zeigt, welcher Rechner den Zeitplan betreibt. Ein Zeitplan ersetzt keinen Nachweis für Wiederaufnahme nach einem Hostausfall. |
| Sind alle Funktionen schon im normalen Dialog verfügbar? | Der [geprüfte Dokumentationsstand](https://github.com/stablyai/orca/blob/f8f6b128ab0ce51846edde87b0d1641a524200fa/docs/site/content/docs/cli/orchestration.mdx) beschreibt die CLI gegen eine laufende Orca-Runtime. Er kennzeichnet die Oberfläche für Orchestrierung als experimentell bzw. vorübergehend nicht verfügbar. Gespeicherte Nachrichten sind nicht automatisch gelesen; die Dokumentation unterscheidet Terminal- und Chat-Zustellung. |
| Ersetzt es n8n? | Für wiederkehrende **Repo-Aufträge** gibt es Überschneidungen. [n8n](n8n-workflows-kein-agent-host.md) hat einen anderen Schwerpunkt: Integrationen und definierte Abläufe zwischen Systemen. Aus Orcas Coding-Worker-Steuerung folgt kein gleichwertiger Ersatz für diese Integrationen oder ein persönlicher Unternehmensagent. |

**Einordnung für lokale Systeme:** Orca ist als Kandidat für die Coding-Arbeitsumgebung oder Delegationsschicht interessant. Ob die vorhandene lokale OpenCode-/Modellkonfiguration tatsächlich im gewünschten Worker läuft, ist separat zu verifizieren. Ein Worktree trennt Arbeitskopien, ist aber für sich allein keine Prozess-, Netzwerk- oder Berechtigungsisolation. Fachliche Rechte, dauerhaftes Projektgedächtnis und Autorisierung nach einem Neustart nicht aus der Existenz persistenter Run-Daten ableiten. Kein eigener Orca-Lauf und kein Nachweis zur behaupteten Star-Wachstumsrate.
