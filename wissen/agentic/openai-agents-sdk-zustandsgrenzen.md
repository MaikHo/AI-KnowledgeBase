---
title: "OpenAI Agents SDK: Session, RunState und eigene Projektakte"
kind: guide
updated: 2026-12-09
tags: [openai, agents, python, workflow, approvals, persistence]
---

# OpenAI Agents SDK: Session, RunState und eigene Projektakte

Das Agents SDK übernimmt die **Laufzeit innerhalb eines Agentenlaufs**: Modell und Tools aufrufen, delegieren, einen Lauf anhalten und fortsetzen. Das [OpenAI Python SDK](../lokal/openai-python-lokale-api-vertraege.md) liefert den API-Client. Weder ein Modell-Client noch eine Agentenlaufzeit ist automatisch ein dauerhaft arbeitender persönlicher Assistent. Relevant ist, welche Zustände sich wiederverwenden lassen, ohne sie zur Autorität für Projekte oder Tool-Freigaben zu machen.

**Geprüft:** [Agents SDK v0.26.2](https://github.com/openai/openai-agents-python/releases/tag/v0.26.2) vom 01.12.2026, [MIT](https://github.com/openai/openai-agents-python/blob/24c238d28c9910d78d6166a91ddb3cc3c3b2efd0/LICENSE), Commit `24c238d28c99`; Quellenabruf 09.12.2026. Statischer Quellenreview, kein SDK- oder Modelllauf.

## Welche Instanz besitzt welche Daten?

| Ebene | SDK-Funktion | Verantwortung im eigenen Host |
| --- | --- | --- |
| Gespräch | [Session](https://github.com/openai/openai-agents-python/blob/24c238d28c9910d78d6166a91ddb3cc3c3b2efd0/docs/sessions/index.md), etwa `SQLiteSession`, holt und speichert Items für Folgeturns. | Identität und Zugriff prüfen, Session-ID nicht vom Modell vertrauen lassen, Retention und erlaubte Daten bestimmen. Session-Daten sind weder Task-Status noch Berechtigungsquelle. |
| Unterbrochener Run | [Human-in-the-loop](https://github.com/openai/openai-agents-python/blob/24c238d28c9910d78d6166a91ddb3cc3c3b2efd0/docs/human_in_the_loop.md#how-the-approval-flow-works): `needs_approval`, `result.to_state()`, `state.approve` / `reject`, `Runner.run(agent, state)`. [Quellcode](https://github.com/openai/openai-agents-python/blob/24c238d28c9910d78d6166a91ddb3cc3c3b2efd0/src/agents/run_state.py#L1968-L1995) serialisiert RunState; [from_json](https://github.com/openai/openai-agents-python/blob/24c238d28c9910d78d6166a91ddb3cc3c3b2efd0/src/agents/run_state.py#L2493-L2525) lädt ihn zurück. | Nur serverseitig kontrollierte Snapshots annehmen, passend zu Nutzer, Projekt, Ablaufversion und offener Freigabe. Tool-Argumente können im Snapshot stehen. Der Browser liefert eine Entscheidung zu einer Anfrage-ID, nicht den zu deserialisierenden RunState. |
| Projekt und fachlicher Effekt | Kein fachlicher Projekt-, Berechtigungs- oder Erfolgsvertrag ergibt sich aus der Serialisierung. | Autoritative Issue-/Task-Referenz, Owner, Plan, Run-/Toolzustand, Audit und unabhängiger Ergebnisnachweis. Auslöser, Queue, Lease, Wiederaufnahme und Rechteprüfung außerhalb des Modells. |

**Wichtig bei Freigaben:** `always_approve` kann laut [SDK-Doku](https://github.com/openai/openai-agents-python/blob/24c238d28c9910d78d6166a91ddb3cc3c3b2efd0/docs/human_in_the_loop.md#how-the-approval-flow-works) im wiederverwendeten Kontext bzw. wiederhergestellten RunState weiterwirken. Das ist keine Delegation an die Datenbank, und eine neue Einzelentscheidung löscht nicht automatisch eine frühere dauerhafte Freigabe. Für folgenreiche Tools standardmäßig **pro Aufruf** entscheiden, Fachrecht und Revision kurz vor Wiederaufnahme neu prüfen und die Anfrage atomar einmalig beanspruchen. Das [Server-Beispiel und seine Grenzen](https://github.com/openai/openai-agents-python/blob/24c238d28c9910d78d6166a91ddb3cc3c3b2efd0/docs/human_in_the_loop.md#keep-approval-state-on-the-server) ersetzen keine produktive Identitäts- und Recovery-Schicht.

Beispiel: Ein Agent möchte ein Ticket anlegen. Der Host speichert Run-Snapshot, Zielrepository, freizugebenden Payload-Hash und Entscheidungs-ID. Eine berechtigte Person entscheidet; ein Worker beansprucht die Entscheidung atomar. Geht die Antwort des Zielsystems nach Annahme verloren, bedeutet die einmalig eingelöste Freigabe **nicht**, dass ein Retry sicher ist. Der Worker braucht Ziel-Idempotenz oder einen verbindlichen Abgleich. Bei unklarem Resultat Zustand **unbekannt** statt automatisch nochmals anlegen. Diese Trennung erläutert auch der [SDK-Hinweis zu Tool-Nebenwirkungen](https://github.com/openai/openai-agents-python/blob/24c238d28c9910d78d6166a91ddb3cc3c3b2efd0/docs/human_in_the_loop.md#recovering-after-a-crash).

## Lokale Modelle: Modellroute und Tracing getrennt absichern

Das SDK dokumentiert einen [expliziten Chat-Completions-Adapter](https://github.com/openai/openai-agents-python/blob/24c238d28c9910d78d6166a91ddb3cc3c3b2efd0/docs/models/index.md#non-openai-models) über `OpenAIChatCompletionsModel` mit eigener Client-URL. Die [Implementierung](https://github.com/openai/openai-agents-python/blob/24c238d28c9910d78d6166a91ddb3cc3c3b2efd0/src/agents/models/openai_chatcompletions.py#L590-L613) weist serververwalteten Gesprächszustand über diesen Adapter ab. Nur die benötigten Features freigeben, insbesondere Tool-Schemas und strukturierte Ausgabe separat testen. Ein Python-Adapter ist kein Nachweis für jedes Ollama- oder LM-Studio-Modell.

[Tracing ist laut SDK-Doku standardmäßig aktiv](https://github.com/openai/openai-agents-python/blob/24c238d28c9910d78d6166a91ddb3cc3c3b2efd0/docs/tracing.md); sensible Span-Inhalte sind standardmäßig eingeschlossen. **Vor** dem ersten Lauf Export deaktivieren oder eine geprüfte lokale Tracing-Pipeline einsetzen. Nachträgliches Abschalten verwirft laut Doku bereits gepufferte Daten nicht. Redaktion der Nutzlast und Kontrolle des Exportziels sind verschiedene Maßnahmen. Ein lokaler Modell-Endpunkt allein macht den Prozess nicht netzfrei.

## Kleinste sinnvolle Abnahme

Als künftige, noch nicht ausgeführte Fixture: Ein künstlicher Lese- und ein Freigabe-Tool, ein gültiger und ein veralteter Aufruf, zwei gleichzeitige Einlöseversuche und ein absichtlich verlorenes Zielergebnis. Prüfen: keine Ausführung ohne Freigabe, höchstens eine Beanspruchung, bei Widerruf null Zielaufrufe und bei Ergebnisunklarheit kein blindes Replay. Session-Folgeturn und Wiederaufnahme aus gespeichertem RunState **getrennt** messen. Keine externen Tools oder Unternehmensdaten nötig.

- [Technisches Handbuch 7.6: Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) grenzt Checkpoint und Atomarität externer Effekte ab.
- [.NET: menschliche Freigaben einmalig einlösen](freigaben-einmalig-dotnet.md), [Run- und Effektnachweis](smolagents-run-und-effektnachweis.md), [OpenAI-.NET-Client für lokale Chat-Endpunkte](../dotnet/openai-dotnet-lokaler-chat-adapter.md).
