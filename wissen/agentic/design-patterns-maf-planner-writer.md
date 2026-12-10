---
title: "Agentic Design Patterns mit MAF: Was der Planner-Writer-Workflow wirklich leistet"
kind: guide
updated: 2026-12-10
tags: [agentic, dotnet, python, workflows]
---

# Agentic Design Patterns mit MAF: Was der Planner-Writer-Workflow wirklich leistet

Ein Planner entwirft einen Plan, ein Writer formuliert daraus einen Text. In der Demo nutzen beide denselben Modellclient. Das ist ein nützlicher **Ablauf**, aber noch kein Agent, der Aufgaben speichert, nach einem Neustart weiterarbeitet oder Softwareänderungen freigibt. Die C#-Sammlung von Cédric Mendelin macht diese Grenze an einem gut überprüfbaren Beispiel sichtbar.

**Prüfstand 10.12.2026:** [Demo-Commit `0c2f46425f486f3fa88d4a4627fcf3d901feb9f4`](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/tree/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4). Der [Paketkatalog](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/dotnet/Directory.Packages.props) pinnt die MAF-Kern- und Workflow-Pakete auf 1.22.0; das Hosted-Paket hat einen separaten Preview-Pin. Der Artikel beruht auf einer Quellcode- und Dokumentationsprüfung. Kein Modellaufruf, kein Demo-Testlauf, keine Bereitstellung.

## Fünf Familien als Orientierung, nicht als Standard

Die Bezeichnungen stammen aus [Mendelins Artikel](https://medium.com/@cedric.mendelin/agentic-design-patterns-a-shared-language-for-building-agentic-systems-in-net-51fd30b9aa47) und seiner [Musterübersicht](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/docs/design-patterns.md#the-five-pattern-families). Er ordnet Muster aus Gullís Buch und Ergänzungen der Demos nach Architekturfragen. Die fünf Familien sind weder ein MAF-Standard noch die ursprünglichen Kapitel des Buchs.

| Familie | Frage bei der eigenen Anwendung |
| --- | --- |
| Flow | Welche Schritte sind fest, wo gibt es eine Verzweigung oder Parallelität? |
| Reason & Improve | Was wird vor dem nächsten Schritt geprüft oder noch einmal überarbeitet? |
| Knowledge & Action | Welche Quellen und Werkzeuge bekommt das Modell, und wozu? |
| Collaboration | Wer liefert einen Teil des Ergebnisses, und wer muss entscheiden? |
| Trust & Operations | Wie werden Fehler, Limits, Nachweise und zulässige Wirkungen kontrolliert? |

Die Grenzen überlappen: Ein Planner-Writer-Ablauf gehört zu **Flow**, die Rollenteilung berührt **Collaboration**. Ein Tool-Aufruf gehört zu **Knowledge & Action**; prüft er Rechte und braucht eine explizite Freigabe, kommt **Trust & Operations** hinzu. Eine Reflection-Schleife kann unter **Reason & Improve** fallen, braucht aber wie jeder geplante Ablauf einen Stopp. Das ist eine eigene Anwendung der Kategorien, keine zusätzliche Taxonomie.

## Codepfad: vom Thema zum strikten Workflow-Ausgang

1. **Planner:** [`PlanningWorkflow`](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/dotnet/src/Planning/PlanningWorkflow.cs) verbindet zwei typisierte Executors mit einer festen Kante und ruft `InProcessExecution.RunAsync` auf. Der erste Executor fragt `RunAsync<PlanningPlan>` ab. Der [Prompt](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/dotnet/src/Planning/PlanningAgents.cs) bittet um **vier bis fünf** Schritte; die Anwendung lässt tatsächlich **drei bis sechs** nichtleere Einträge zu und entfernt Rand-Leerzeichen. Für die beobachtbare Grenze zählt die Codeprüfung, nicht der Prompt.
2. **Übergabe:** `PlannedTopic` trägt das ursprüngliche Thema und die geprüfte Schrittliste zum Writer. Der Writer erhält davon eine Textdarstellung und schreibt eine Zusammenfassung. Er führt keine freie Liste von Aufgaben oder Werkzeugoperationen aus. „Approved plan“ im Prompt bedeutet an dieser Stelle nur *formal geprüft*, nicht durch einen Menschen oder eine Policy freigegeben.
3. **Abschluss:** Der Writer muss nichtleeren Text liefern. Länge, tatsächliche Planbefolgung und Faktenrichtigkeit prüft der Ablauf nicht. Der Aufrufer akzeptiert **genau ein** als `PlanningResult` lesbares Output-Ereignis. Ein Executor-/Workflowfehler, kein Ergebnis, ein nicht passendes Ergebnis oder mehr als ein Endergebnis führen zum Fehler. Ein Abbruchtoken wird durch den Workflow und die Agentenaufrufe weitergegeben. Der Konsolenhost behandelt u. a. `InvalidOperationException`, `HttpRequestException` und `TimeoutException` als Fehlschläge mit Exitcode 1. [Konsolenhost](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/dotnet/src/Planning/Program.cs).
4. **Prüfgrenze:** Die [vorhandenen Tests](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/dotnet/tests/Planning.Tests/PlanningWorkflowTests.cs) skripten Antworten über `IChatClient`: drei bzw. sechs Schritte, mehrere ungültige Pläne ohne Writer-Aufruf und ein Hosted-Smoke-Test. Das ist ein Nachweis darüber, **was im Testcode steht**, nicht über einen eigenen Testlauf oder die Qualität eines Modells. Die Demo speichert keinen dauerhaften Task oder Checkpoint und belegt weder Wiederanlauf noch eine unabhängige Freigabe.

Der Kontrast zum [Handbuchkapitel über deterministische Workflows](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/01_Deterministische_Workflows.md) ist lehrreich: Die Reihenfolge und der Fehlerpfad können durch Programmcode feststehen, ohne dass Modelltexte reproduzierbar sind. Für persistente Freigaben und Neustart sind [Workflow-Checkpoints und Fachwirkung](workflow-checkpoints.md) die nächste Lesestufe.

## Prozess, Provider und Hosting getrennt betrachten

| Ebene | Geprüfter Pfad im Beispiel | Bedeutung für lokale Nutzung |
| --- | --- | --- |
| Workflow | `PlanningWorkflow` nimmt zwei `AIAgent`-Instanzen. `PlanningAgents.Create` baut sie als `ChatClientAgent` über einen `IChatClient`. | Die Kante Planner → Writer und die Validierung benötigen kein bestimmtes Hostingprodukt. |
| Konsolenhost | [`Planning/Program.cs`](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/dotnet/src/Planning/Program.cs) baut für `plan-write` einen `IChatClient` über die [Foundry-Factory](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/dotnet/src/Shared/FoundryChatClientFactory.cs). Sie nutzt einen API-Schlüssel und per `AsIChatClient` einen OpenAI-SDK-Chatclient für das Azure-Deployment. Die [Endpoint-Auflösung](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/dotnet/src/Shared/FoundrySettings.cs) erwartet Azure-Hosts. | Lokal gestartet heißt hier nicht lokal inferiert. Eigene Verdrahtung am Client-Port ist der Ansatz, nicht eine lokale URL in genau diese Factory einzutragen. Der separate `deep-research`-Pfad ist nicht Gegenstand der Übertragbarkeit. |
| Hosted-Variante | [`Planning.Hosted/Program.cs`](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/dotnet/src/Planning.Hosted/Program.cs) registriert einen Foundry-Responses-Endpunkt. [`PlanningAgent`](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/dotnet/src/Planning.Hosted/PlanningAgent.cs) verwendet denselben In-Process-Workflow. Die [Hosted-Konfiguration](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/dotnet/src/Shared.Hosting/HostedFoundryConfiguration.cs) unterscheidet Schlüssel und Azure-Identität; [`azure.yaml`](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/blob/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4/dotnet/src/Planning.Hosted/azure.yaml) beschreibt eine Foundry-Bereitstellung. | Server und Protokolladapter sind nicht nötig, um das Entwurfsmuster zu nutzen. Der zustandslose Wrapper schafft für dieses Beispiel keine dauerhafte Aufgabenakte. |

Microsoft dokumentiert [den `IChatClient`-Port und Ollama als Provider](https://learn.microsoft.com/en-us/agent-framework/integrations/by-component/model-providers/) mit strukturierten Antworten und Function Tools auf SDK-Ebene. **Das ist keine 1:1-Kompatibilität mit dem konkreten Pin, Client und Modell dieser Demo.** Die Plan/Writer-Variante selbst verwendet kein Tool Calling. Wer Werkzeuge ergänzt, muss deren Fähigkeiten, valide Argumente, Autorisierung und die Reaktion auf Ablehnungen separat prüfen. Schlägt die lokale Route fehl, nicht automatisch an einen externen Anbieter senden.

## Gleiches Prüfraster für C# und Python

Für C# ist das interessante Stück der fachliche Vertrag, nicht die API-Key-Konfiguration. Der [offizielle Python-Einstieg zu sequenziellen Workflows](https://learn.microsoft.com/en-us/agent-framework/workflows/orchestrations/sequential) zeigt `SequentialBuilder`; in einem eigenen Python-Workflow kann ein terminierender Executor sein Ergebnis explizit mit `ctx.yield_output(...)` ausgeben. Das ist eine alternative Umsetzung desselben Grundgedankens, **kein Python-Port** der C#-Demos. Prüfe bei Python wie bei C# die dokumentierte API für die tatsächlich eingesetzte Version.

| Synthetischer Fall | Erwartung in beiden Varianten |
| --- | --- |
| Gültiger Plan, nichtleerer Text | Ein typsicherer Endausgang. Ob der Text fachlich stimmt, ist ein eigener Test. |
| Ungültiges JSON, falscher Typ oder zu wenige Schritte | Writer läuft nicht; der Fehler wird sichtbar. |
| Nicht erreichbarer Provider, Timeout oder Abbruch | Kein erfolgreiches Ergebnis und kein stiller Providerwechsel; Ursachen unterscheidbar machen. |
| Werkzeug oder dauerhafter Auftrag ergänzt | Separate Prüfung: Rechte, doppelte Zustellung, Neustart und Wirkungsquittung. Ein gültiges JSON ist keine Freigabe. |

**Empfehlung:** Für kurze, klar begrenzte Textaufgaben genügt ein kleiner Workflow mit getypter Übergabe. Auftragszustand, Wiederanlauf und unabhängige Freigabe erst ergänzen, wenn der Anwendungsfall sie braucht. Das Prüfraster ist ein Vorschlag, kein ausgeführter Kompatibilitätstest.

## Quellen und Lizenzgrenzen

- [Mendelins Originalartikel](https://medium.com/@cedric.mendelin/agentic-design-patterns-a-shared-language-for-building-agentic-systems-in-net-51fd30b9aa47) und [Demo-Quellstand](https://github.com/cedricmendelin/Agentic-Design-Patterns-MAF/tree/0c2f46425f486f3fa88d4a4627fcf3d901feb9f4): eigene Analyse und Verweise. Im gepinnten Demo-Baum und in der Projekt-README ist keine allgemeine Freigabelizenz für den gesamten Demo-Code belegt. Öffentlich lesbar heißt nicht frei übernehmbar.
- [Microsoft Agent Framework: MIT-Lizenz](https://github.com/microsoft/agent-framework/blob/dotnet-1.22.0/LICENSE), [Workflow-Konzepte](https://learn.microsoft.com/en-us/agent-framework/concepts/workflows/) und [Providerübersicht](https://learn.microsoft.com/en-us/agent-framework/integrations/by-component/model-providers/). Die MIT-Lizenz des Frameworks überträgt sich nicht auf die Lehrsammlung.
- [Antonio Gullí: Agentic Design Patterns, Springer](https://link.springer.com/book/10.1007/978-3-032-01402-3). Der Verlagsdatensatz nennt eine exklusive Lizenz an Springer Nature Switzerland AG. Daraus folgt keine Nachnutzung der Buchgrafiken oder Texte für die KnowledgeBase; hier wurden weder Grafiken noch Demo- oder Buchcode übernommen.
