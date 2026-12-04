---
title: "Agent Loop oder Workflow? Checkpoints in .NET"
kind: guide
updated: 2026-12-04
tags: [agentic-ai, orchestration, dotnet, microsoft-agent-framework]
---

# Agent Loop oder Workflow? Checkpoints in .NET

**Kurzurteil:** Sobald Wiederanlauf, Rollen oder Freigaben fachlich wichtig werden, sollte der Workflow diese Entscheidungen explizit abbilden. Den Agenten nur dort einsetzen, wo er tatsächlich interpretieren oder entscheiden muss.

## Fakten

Microsoft Agent Framework bietet Agents und Workflows für .NET. Workflows können nach Supersteps den Ausführungszustand sichern. Die .NET-Doku demonstriert einen `CheckpointManager` im Speicher. So ein In-Memory-Store demonstriert die API, übersteht aber keinen Prozessneustart. Das Projekt steht unter MIT; die Lizenzen von Providern und Modellen sind davon unabhängig.

## Einordnung

| Begriff | Praktische Abgrenzung |
|---|---|
| Agent Loop | Ein Modell entscheidet pro Runde über Antwort, Werkzeug oder nächsten Schritt. |
| Workflow | Anwendungscode legt Zustände und Übergänge fest; ein Agent kann ein einzelner Schritt darin sein. |
| Agent Factory | Hier: Betriebsbegriff für wiederholbare Aufgabenannahme, Ausführung und Nachweis. Keine standardisierte Framework-Funktion. |

Ein Checkpoint ist kein Nachweis, dass eine externe Nebenwirkung exakt einmal ausgeführt wurde. Wenn ein Prozess zwischen Schreiben und Speichern des Checkpoints abstürzt, kann ein wiederholter Schritt dieselbe Aktion erneut auslösen. In einem einfachen System reichen stabile Operations-IDs, ein Eindeutigkeitsconstraint im Zielspeicher und ein expliziter Status. Geheimnisse gehören nicht in serialisierte Checkpoints.

## Praxischeck

1. Synthetisches Ticket in eine strukturierte Aufgabe normalisieren.
2. Einen begrenzten Agentenschritt einen Vorschlag erzeugen lassen; einen deterministischen Prüfer und einen menschlichen Entscheid separat halten.
3. Einen Prozessabbruch vor und nach dem Schreiben eines lokalen Testartefakts simulieren. Wiederanlauf mit dauerhaftem Store prüfen: kein doppeltes Artefakt, sichtbarer Status und nachvollziehbare Entscheidung.
4. Erst dann parallele Agenten oder eine Queue ergänzen. Diese Notiz dokumentiert das Versuchsdesign, keinen durchgeführten Lauf.

## Drei Fehlerfälle für die Abnahme

| Störung | Was der Test zeigen soll |
|---|---|
| Worker stoppt vor dem Seiteneffekt | Der neue Worker kann den Auftrag abschließen. |
| Zieldienst verarbeitet die Aktion, Antwort oder Bestätigung gehen verloren | Eine stabile Operations-ID oder ein Abgleich verhindert eine zweite fachliche Wirkung. |
| Alter Worker läuft nach Lease-Übernahme weiter | Der Task-Store lehnt seine veraltete Lease-Generation ab. Externe Aktionen brauchen einen eigenen Schutz. |

Das [SQLite-Lehrbeispiel](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/checkpoints.py) zeigt schon den dauerhaften Status und die Bindung an einen Worker, aber noch keine Übernahme nach Ablauf. [Kap. 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) erklärt das Crash-Fenster; der [Quellenreview](handbuch-quellenreview.md#stichprobe-3-reservierungsnachweis-ist-kein-wiederanlaufnachweis) grenzt Beispiel und Abnahmetest ab.

Für die Grenze vor dem Seiteneffekt siehe [Tool Calling mit kleinen lokalen Modellen](tool-calling-kleine-modelle.md): Tool-Auswahl, Vertragsprüfung und dauerhaft gespeicherte Mutation sind getrennte Nachweise.

## Quellen

- [Microsoft Agent Framework: Überblick](https://learn.microsoft.com/agent-framework/overview/)
- [Microsoft Learn: Workflow-Checkpoints](https://learn.microsoft.com/en-us/agent-framework/workflows/checkpoints)
- [Microsoft Learn: Human-in-the-loop](https://learn.microsoft.com/en-us/agent-framework/workflows/human-in-the-loop)
- [Repository-Lizenz](https://github.com/microsoft/agent-framework/blob/main/LICENSE)
