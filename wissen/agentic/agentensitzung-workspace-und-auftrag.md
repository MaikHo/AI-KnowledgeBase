---
title: "Agentensitzung, Workspace und Auftrag: Was nach einer Unterbrechung weiterlebt"
kind: guide
updated: 2026-12-10
tags: [agentic, harness, sandbox, checkpoint, workflow]
description: "Managed Agents als Architekturbeispiel: Trennen, pausieren und entfernen sind unterschiedliche Vorgänge. Ein eigener Auftragsspeicher bleibt sinnvoll."
---

# Agentensitzung, Workspace und Auftrag: Was nach einer Unterbrechung weiterlebt

Ein Agent kann weiterrechnen, wenn das Handy die Verbindung verliert. Das heißt nicht, dass er nach Ausfall seiner Laufzeit weiß, ob ein externer Dienst die letzte Änderung bereits angenommen hat. **Sitzung, Dateien und fachlicher Auftrag brauchen getrennte Zustände.**

## Was der Anbieter tatsächlich dokumentiert

Ein [gesponserter Erfahrungsbericht](https://www.linkedin.com/posts/milan-jovanovic_i-run-my-agents-on-a-vps-so-they-can-keep-share-7536786768260419584-7tGd/) beschreibt DigitalOcean Managed Agents als Alternative zu einem selbst betreuten VPS mit Terminalmultiplexer. DigitalOcean bezeichnet das Angebot als [Public Preview](https://docs.digitalocean.com/products/managed-agents/). Es ist ein Kontrastmodell für den Betrieb, keine Empfehlung für einen Cloud-Wechsel.

| Aktion | Dokumentierte Wirkung | Was sie nicht belegt |
| --- | --- | --- |
| **Verbindung trennen** | Die lokale Terminalverbindung endet, die laufende Sitzung bleibt bestehen. Sie kann von einem Client wieder geöffnet werden. | Schutz vor Host-Ausfall, fachlich abgeschlossener Auftrag oder automatische Weiterarbeit bei einer offenen Freigabe. |
| **Pausieren und fortsetzen** | Rechenarbeit ruht. Arbeitsstand, Workspace und Gesprächsverlauf bleiben nach Anbieterangaben erhalten. | Dass ein externer Tool-Aufruf genau einmal ausgeführt wird oder eine Freigabe nach geänderter Eingabe noch gültig ist. |
| **Entfernen** | Die Sandbox wird abgebaut. Ein ausdrücklich eingerichteter persistenter Workspace kann für eine neue Sitzung erhalten bleiben. | Dass alle Sitzungsdaten mitkopiert werden. Ein Datei-Workspace ist kein vollständiger Auftrags-, Freigabe- oder Gesprächsspeicher. |

Quellen: [Sitzungen verwalten](https://docs.digitalocean.com/products/managed-agents/agent-harness-runtime/how-to/manage-sessions/) und [persistente Workspaces](https://docs.digitalocean.com/products/managed-agents/agent-harness-runtime/how-to/use-persistent-workspaces/), geprüft am 10.12.2026.

## Isolierte Sitzung heißt nicht automatisch eingeschränkter Auftrag

Eine MicroVM trennt Laufzeiten. Welche Projekte der Agent lesen und welche Dienste er erreichen kann, hängt zusätzlich von Arbeitskopie, Netzregeln, Zugangsdaten und erlaubten Operationen ab. Die [Anbieter-Sicherheitsdokumentation](https://docs.digitalocean.com/products/managed-agents/agent-harness-runtime/how-to/secure-sessions/) unterscheidet zwei Fälle:

- Ein Gateway kann einen Schlüssel außerhalb der Sandbox halten und für eine freigegebene Aktion einsetzen. Der Schlüssel ist dann nicht im Agentenprozess sichtbar, **die erlaubte Wirkung der Aktion bleibt aber möglich**.
- Als Umgebungsvariable in die Sandbox gelieferte Anmeldedaten sind laut Dokumentation für Prozesse dort lesbar. Ein Secret Store ist in diesem Fall kein Schutz vor dem ausgeführten Prozess. Auch bei strengem Netzwerkprofil bleiben dokumentierte Plattformkanäle wie Workspace-Transfer und Action Gateway gesondert zu prüfen.

Die [Permission Policies](https://docs.digitalocean.com/products/managed-agents/agent-harness-runtime/concepts/permissions/) haben je Adapter unterschiedliche Geltungsbereiche. Die Sicherheitsanleitung nimmt `codex-agentapi` explizit von diesen Plattformregeln und Freigaben aus. Ein Tool-Katalog oder ein Systemprompt ist kein Ersatz für die technischen Grenzen des tatsächlich eingesetzten Adapters.

## Übertragbare Arbeitsteilung für einen selbst betriebenen Agent Host

1. **Der Host verwaltet den Auftrag.** Er speichert Auftrag, Projektfreigabe, Status, Arbeitsrevision und Nachweise in einem dauerhaften Store. Handy, Browser und Terminal sind Clients. Ihr Verbindungszustand entscheidet nicht, ob der Auftrag laufen darf.
2. **Der Worker führt aus.** Der Worker erhält eine isolierte, begrenzte Arbeitskopie genau des freigegebenen Projekts. Ergebnisse wie Diff und Testbericht werden unter einer Auftrags-ID außerhalb des Workers hinterlegt. Die Arbeitskopie ist nicht das Auftragsbuch.
3. **Eine getrennte Schnittstelle führt externe Aktionen aus.** Sie prüft Berechtigung und Freigabe für konkrete Operation, Ziel und Revision. Bei verlorenem Ergebnis erst anhand des externen Zustands prüfen, ob die Aktion Wirkung hatte. Ein wiederhergestelltes Terminal ist kein Grund, dieselbe Änderung blind zu wiederholen.

**Kleine Abnahme, noch nicht ausgeführt:** Einen synthetischen Auftrag mit eindeutigem Prüfartefakt starten, Client trennen und später den Fortschritt aus dem Host lesen. Danach den Worker nach dem Ablegen des Artefakts beenden und aus dem gespeicherten Zustand fortsetzen. Als dritte Probe eine absichtlich verspätete Quittung an einem lokalen Testdienst simulieren: Der Auftrag darf dieselbe fachliche Schreibwirkung nicht doppelt auslösen und muss eine Freigabe bei geänderter Revision erneut anfordern.

Weiterlesen: [Werkzeuge einzeln auf Isolation prüfen](externe-sandboxes-coding-agenten.md) und [Checkpoints vom Workflow-Zustand unterscheiden](workflow-checkpoints.md). In diesem Quellenreview wurden weder ein Cloud-Konto noch Dienste gebucht, eingerichtet oder getestet.
