---
title: "Semantic Kernel, Microsoft.Extensions.AI oder Agent Framework?"
kind: guide
updated: 2026-12-11
tags: [dotnet, python, agentic, ollama, workflows]
description: "Modellanschluss, bestehende Kernel-Plugins und Agenten-Workflows unterscheiden und für eine lokale Anwendung gezielt auswählen."
---

# Semantic Kernel, Microsoft.Extensions.AI oder Agent Framework?

Du willst eine Frage zu einem lokalen Handbuch beantworten. Dafür brauchst du zunächst Zugriff auf das Modell und einen belastbaren Seitenbeleg. Wenn später ein Auftrag nach einem Neustart weiterlaufen und auf eine Freigabe warten soll, hast du eine andere Aufgabe. Die drei Bibliotheken sind deshalb keine Pflichtstationen auf demselben Lernpfad.

| Baustein | Was er dir abnimmt | Wann er sinnvoll ist |
| --- | --- | --- |
| **Microsoft.Extensions.AI** | Gemeinsame .NET-Schnittstellen wie `IChatClient` und `IEmbeddingGenerator`; konfigurierbare Middleware etwa für Telemetrie oder Funktionsaufrufe. Der Adapter verbindet die Schnittstelle mit dem konkreten Provider. | Neu anfangen mit Chat, Streaming oder Retrieval. Für einen festen Ablauf reicht oft Anwendungscode; dazu ist weder Kernel noch Agent Framework nötig. [Microsoft: AI-Abstraktionen](https://learn.microsoft.com/en-us/dotnet/core/extensions/artificial-intelligence) |
| **Semantic Kernel** | Bindet unter anderem Modellservices, Prompt-Vorlagen und als Plugins registrierte Funktionen in einen `Kernel` ein. Die Bibliothek hat auch eigene Agententypen; sie ist nicht bloß ein Modellclient. | Bestehende Kernel-Plugins und ihre Tests weiterverwenden. Bei einer Migration zuerst ein Plugin am neuen Aufrufvertrag prüfen, statt alles neu zu schreiben. [Semantic-Kernel-Quellprojekt](https://github.com/microsoft/semantic-kernel) · [Microsoft: Migrationsleitfaden](https://learn.microsoft.com/en-us/agent-framework/migration-guide/from-semantic-kernel/) |
| **Microsoft Agent Framework (MAF)** | Agenten, Sessions und explizite Workflows aus Code und Agenten. `ChatClientAgent` kann in .NET auf einem `IChatClient` aufbauen, ohne einen Semantic Kernel vorauszusetzen. Der Workflow-Builder verbindet Verarbeitungsschritte und bietet Checkpoints; er ist keine vollständige Aufgabenverwaltung. | Wenn Sessions, Verzögerungen, Rückfragen oder ein überprüfbarer mehrstufiger Ablauf zusätzlichen Code rechtfertigen. [Agenten](https://learn.microsoft.com/en-us/agent-framework/concepts/agents/) · [Workflows](https://learn.microsoft.com/en-us/agent-framework/concepts/workflows/) |

**Prüfstand 11.12.2026:** [Microsoft.Extensions.AI 11.1.0](https://www.nuget.org/packages/Microsoft.Extensions.AI/11.1.0), Semantic Kernel [.NET 1.83.0](https://github.com/microsoft/semantic-kernel/releases/tag/dotnet-1.83.0) und [Python 1.48.0](https://github.com/microsoft/semantic-kernel/releases/tag/python-1.48.0), Agent Framework [.NET 1.29.0](https://github.com/microsoft/agent-framework/releases/tag/dotnet-1.29.0) und [Python 1.27.0](https://pypi.org/project/agent-framework-core/1.27.0/). Das sind einzeln belegte Referenzversionen, kein zusammen getesteter Paket-Lock. Der Reifegrad zusätzlicher Pakete und Schnittstellen ist separat zu prüfen.

## Ein Beispiel, zwei Sprachwege

Aufgabe: **„Finde im Handbuch den Absatz zum Abbrechen einer Vorschau und nenne Seite und Revision.“** Lass die Anwendung zuerst in einem freigegebenen Testbestand suchen. Der Modellaufruf fasst die zurückgelieferten Treffer zusammen. Die Anwendung prüft danach, ob der Beleg tatsächlich zu den Treffern gehört. Kein Treffer bedeutet „nicht belegt“, nicht „frei ergänzen“.

- **C#:** Zunächst `IChatClient.GetResponseAsync` am Provider-Adapter. Wenn ein Agent eine eigene Sitzung oder Werkzeugschleife braucht, kann ein passender Client mit `AsAIAgent` eingebunden werden. Microsoft zeigt dafür [OllamaSharp mit lokalem Endpoint](https://learn.microsoft.com/en-us/agent-framework/integrations/by-component/model-providers/ollama).
- **Python:** Dieselbe Prüfung lässt sich mit einem direkten lokalen HTTP-Client beginnen. Bei Bedarf dokumentiert MAF einen eigenen `OllamaChatClient` – und separat einen OpenAI-kompatiblen Client mit bewusst gesetztem lokalem Endpoint. Das ist keine Python-Ausgabe von Microsoft.Extensions.AI. [Lokale MAF-Anbindung](https://learn.microsoft.com/en-us/agent-framework/integrations/by-component/model-providers/ollama) · [Python-Adapter und Endpoints](../lokal/openai-python-lokale-api-vertraege.md)

Für beide Wege genügen zum Vergleich zunächst dieselben Fixtures: **gültige Fundstelle** → richtige Dokumentrevision und Seite; **kein Treffer** → keine erfundene Seite; **fremde Revision** → Beleg zurückweisen. Das misst den Fachvertrag, nicht die Qualität oder Geschwindigkeit eines konkreten Modells. Die lokale Modellanbindung setzt keinen Cloud-Dienst voraus; gehostete Extras werden damit nicht automatisch lokal verfügbar. Ob ein bestimmtes Modell zuverlässig Tools aufruft, muss separat geprüft werden.

## Der Python-Kern und sein Ollama-Adapter haben eigene Versionen

Der stabile Python-Kern `agent-framework-core` 1.27.0 macht den nativen Adapter nicht stabil. Im [Paketstatus desselben Tags](https://github.com/microsoft/agent-framework/blob/python-1.27.0/python/PACKAGE_STATUS.md) ist `agent-framework-ollama` als **Beta** und `agent-framework-openai` als **released** geführt. Das [native Manifest](https://github.com/microsoft/agent-framework/blob/python-1.27.0/python/packages/ollama/pyproject.toml) und [PyPI](https://pypi.org/project/agent-framework-ollama/1.0.0b261112/) nennen die separate Vorabversion `1.0.0b261112`. Die dortige Abhängigkeit `ollama>=0.5.3,<0.7` betrifft das **Python-Clientpaket**, nicht die Version des Ollama-Servers. Das [kompatible OpenAI-Clientpaket](https://github.com/microsoft/agent-framework/blob/python-1.27.0/python/packages/openai/pyproject.toml) hat ebenfalls eine eigene Version. Ein stabiler Client macht eine explizit umgeleitete lokale Route nicht automatisch funktionsgleich mit einem gehosteten Endpoint.

**Praktische Folge:** Beim Aufsetzen eines Versuchs Kern, Adapter, Server und Modell jeweils getrennt festhalten. Kein projektweites Umschalten auf Vorabpakete nur wegen eines Adapters. Wer die Beta nicht übernehmen will, kann zunächst den vorhandenen lokalen HTTP-Adapter nutzen und später beide Wege mit denselben Fixtures vergleichen. [Handbuch: Provider und APIs](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/02_KI-Entwicklungswerkzeuge/06_Provider_und_APIs.md). Quell- und Paketprüfung vom 11.12.2026; keine Installation und kein Versionsmix praktisch ausgeführt.

## Erst dann einen Workflow einführen

Angenommen, der Assistent soll später einen Änderungsvorschlag **vorbereiten**, darin belegte und unbelegte Aussagen trennen und erst nach einer Entscheidung weiterarbeiten. Das sind nachvollziehbare Stufen. Ein expliziter Graph kann diese Reihenfolge abbilden. Die [bereits eingeordnete Planner-Writer-Demo](../agentic/design-patterns-maf-planner-writer.md) zeigt den Übergang zwischen Verarbeitungsschritten, aber keinen Nachweis für Produktivbetrieb oder Wiederanlauf. Die [Tool- und Freigabe-Notiz](agent-framework-tool-aufrufe-und-freigaben.md) zeigt, wer Funktionsaufrufe in .NET ausführt.

Ein [Workflow-Checkpoint](https://learn.microsoft.com/en-us/agent-framework/workflows/checkpoints) hält für die Fortsetzung den Ablaufzustand fest. Ob eine Freigabe noch gültig ist oder ein externes System eine Änderung bereits übernommen hat, muss die Anwendung davon getrennt prüfen. Sonst kann ein Neustart nach einem externen Erfolg denselben Auftrag erneut auslösen. Siehe [Checkpoints und Crash-Grenzen](../agentic/workflow-checkpoints.md).

**Wiederanlauf ist je SDK zu prüfen:** Python ab Agent Framework 1.13.0 zeichnet bei aktivierter Checkpoint-Funktion die Eingabe vor dem ersten Superstep auf. Eine zugestellte Antwort wird vor dem verarbeitenden Superstep ebenfalls gespeichert. Dieser Antwort-Checkpoint kann dieselbe `iteration_count` wie der Checkpoint der offenen Anfrage haben. Zur Reihenfolge die `previous_checkpoint_id`-Kette verfolgen; den jüngsten Stand über die Speicher-API abrufen. Für .NET ist das kein Nachweis derselben zusätzlichen Checkpoint-Grenzen. Ein Prüffall für beide SDKs: mit einer synthetischen Freigabe am Checkpoint neu starten, die fachliche Operation mit derselben ID abgleichen und sicherstellen, dass sie nicht zweimal wirksam wird. [Python-Migrationsleitfaden](https://learn.microsoft.com/en-us/agent-framework/support/upgrade/python-1-13-0-workflow-checkpoint-upgrade-guide#update-checkpoint-handling), geprüft 15.12.2026; Prüffall nicht ausgeführt.

**Empfehlung:** Für neue .NET-Projekte beim Modellclient beginnen. Einen vorhandenen Kernel wegen funktionierender Plugins behalten, nicht wegen des Namens migrieren. MAF für einen klar umrissenen Agenten oder Ablauf ergänzen, sobald der zusätzliche Nutzen an denselben Testfällen sichtbar wird. Kein Paket löst automatisch Fachprüfung, Zugriffsrechte oder Betrieb.

**Nachweisgrenze:** Dokumentations-, Paket- und Releaseprüfung; kein Build, Modelltest, Migrationslauf oder Serverzugriff für diesen Vergleich.
