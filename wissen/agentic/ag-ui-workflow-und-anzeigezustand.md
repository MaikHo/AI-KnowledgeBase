---
title: "AG-UI: Eine wiederhergestellte Anzeige ist kein fortgesetzter Workflow"
kind: guide
updated: 2026-12-13
tags: [ag-ui, agentic-ai, workflow, checkpoint]
---

# AG-UI: Eine wiederhergestellte Anzeige ist kein fortgesetzter Workflow

_Quellenstand: 13.12.2026. Dokumentations- und Schemaabgleich, kein eigener Lauf._

Ein Browser kann nach einem Verbindungsabbruch wieder „Wartet auf Freigabe“ anzeigen, obwohl der Server nach einem Neustart nicht mehr weiß, welchen Schritt er fortsetzen soll. Dafür sind drei Zustände zu unterscheiden:

| Zustand | Was er belegt | Was er nicht belegt |
| --- | --- | --- |
| Protokoll-Lauf | Wie dieser Lauf endete, etwa Erfolg, Unterbrechung für Eingabe oder absichtlicher Abbruch. | Dass der Fachauftrag abgeschlossen ist oder eine externe Aktion stattgefunden hat. |
| AG-UI-Thread-Snapshot | Nachrichten, sichtbarer Zustand und ggf. die letzte Unterbrechung für die Oberfläche. | Dass Executor und ausstehende Requests nach einem Neustart wiederhergestellt werden können. |
| Workflow-Checkpoint | Ausführungszustand für den Wiedereinstieg, sofern gespeichert und für den Aufrufer zulässig. | Eine vollständige Anzeigehistorie oder eine bereits verbuchte externe Wirkung. |

[AG-UI 1.0: Laufereignisse](https://docs.ag-ui.com/spec/1.0/events/lifecycle) unterscheidet bei `RUN_FINISHED` die Resultate `success`, `interrupt` und `cancelled`; fehlt das Outcome, gilt es auf **Protokollebene** als Erfolg. Ein erfolgreich abgeschlossener Lauf kann zudem unbeantwortete Frontend-Tool-Aufrufe melden. Darum nicht allein anhand des Event-Namens einen Auftrag im Dashboard als erledigt markieren. [Versionierter Schema-Stand](https://github.com/ag-ui-protocol/ag-ui/blob/74560babde4db3e801065688e92d1469ce5a8ea1/docs/spec/1.0/schema.json).

**Kompatibilitätsgrenze:** Ein älterer AG-UI-1.0-Verbraucher kann einen unbekannten späteren Outcome-Typ verwerfen. Weil ein fehlendes Outcome als Protokollerfolg gilt, kann sein Endstatus dann erfolgreicher aussehen, als der Sender es gemeint hat. Das ist laut [gepinntem Lebenszyklusvertrag](https://github.com/ag-ui-protocol/ag-ui/blob/74560babde4db3e801065688e92d1469ce5a8ea1/docs/spec/1.0/events/lifecycle.mdx#run_finished) eine Grenze der Erweiterbarkeit, kein Nachweis eines bestimmten Clients. Der fachliche Abschluss muss im Host separat bestätigt werden. Quellenprüfung, kein Interoperabilitätstest.

## Microsoft Agent Framework: Python und .NET getrennt prüfen

Microsoft dokumentiert für **Python** den `AgentFrameworkWorkflow`-Adapter mit getrennten Checkpoints und Thread-Snapshots. Bei einer offenen Unterbrechung gehören laut Dokumentation der passende Checkpoint und die Antwort auf den Interrupt in denselben Resume-Aufruf. `InMemoryCheckpointStorage` reicht nicht über einen Prozessneustart. Die Zuordnung von Checkpoint zu Scope und Thread ersetzt keine Autorisierung des Endpunkts.

Für **.NET** beschreibt Microsoft die Übertragung eines als `AIAgent` eingebundenen Workflows mit Standard-Text und Tool-Aufrufen. Die workflowspezifischen AG-UI-Abbildungen für Schritte, Aktivitäts-Snapshots, Unterbrechung und Resume sind laut dieser Dokumentation nicht gleichwertig verfügbar. Das ist eine Grenze des dokumentierten Adapters, kein Urteil über .NET-Workflows oder deren Checkpoints allgemein. [Microsoft Learn: Workflows mit AG-UI](https://learn.microsoft.com/en-us/agent-framework/integrations/by-component/ui/ag-ui/workflows) · [offenes Tracking #2494](https://github.com/microsoft/agent-framework/issues/2494).

## Was sollte man sich merken?

Wenn eine Person nach einem Neustart eine Freigabe bestätigt, muss der Host anhand des autoritativen Auftrags und eines gültigen Checkpoints entscheiden. Der sichtbare Verlauf allein ist kein Wiederanlaufbeleg. Sinnvolle Abnahme mit synthetischen Daten: Unterbrechung anzeigen, Prozess neu starten und getrennt prüfen, ob (a) die Anzeige wieder erscheint, (b) der richtige Schritt fortgesetzt wird und (c) eine testweise Wirkung bei doppelter Antwort nur einmal verbucht wird. Diese Abnahme ist hier ein Entwurf, kein Testresultat. [Workflow und Wiederanlauf vertiefen](workflow-checkpoints.md).
