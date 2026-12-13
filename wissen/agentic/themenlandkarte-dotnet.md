---
title: "Themenlandkarte: Agentic AI mit C# und .NET"
kind: guide
updated: 2026-12-13
tags: [dotnet, agentic, lernpfad, evaluation, architektur]
---

# Themenlandkarte: Agentic AI mit C# und .NET

Das ist eine Orientierung nach **Fähigkeiten**, keine Einkaufsliste. Für einen ersten Agenten reicht ein .NET-Host mit einem Modellzugang, einem schmalen Werkzeug und Tests. Für einen wiederanlaufbaren Workflow kommen persistenter Zustand und Autorisierungsregeln hinzu. Framework, Vektordatenbank oder zweiter Agent lösen jeweils ein konkretes Problem; keines davon ist eine Voraussetzung für alle anderen.

## Von der Idee zur überprüfbaren Fähigkeit

Die Abnahmen in der rechten Spalte sind Vorschläge. Ausgeführte Versuche stehen mit ihrer tatsächlichen Umgebung in den verlinkten Notizen.

| Gebiet | Mit C#/.NET beginnen | Woran man erkennt, dass es funktioniert |
|---|---|---|
| Grundlagen & Schnittstellen | C#, Git, JSON, HTTP, Async/Streaming und Cancellation. Python oder TypeScript nur dort, wo ein konkreter Client, ein Tutorial oder eine Bibliothek davon profitiert. | Abbruch und Timeout enden kontrolliert; fehlerhaftes JSON wird getrennt von einem Transportfehler sichtbar. |
| Modelle, Laufzeiten & Provider | Modellfamilien wie Qwen oder Llama von Laufzeiten wie Ollama und LM Studio trennen. Im Client bewusst zwischen HTTP-Adapter und [direkter C#-Inferenz mit LLamaSharp](../dotnet/llamasharp-lokale-inferenz.md) wählen. | Pro Modell **und** Laufzeit einfacher Chat, Streaming und Tool Calling getrennt prüfen. Ein austauschbarer Endpoint ist kein austauschbares Modellverhalten. |
| Agenten & Orchestrierung | Erst einen nachvollziehbaren Ablauf mit klaren Phasen testen. Einen Agent Loop nur verwenden, wo das Modell tatsächlich zwischen mehreren sinnvollen Folgeschritten entscheiden muss. Microsoft Agent Framework ist eine .NET-Option; ein expliziter Workflow bleibt eine Alternative. [Vergleich und Crash-Labor](workflow-checkpoints.md) | Bei absichtlicher Unterbrechung wird der richtige Schritt fortgeführt, ohne einen fachlichen Effekt doppelt auszulösen. Erst dann zusätzlichen Agenten oder Worker erwägen. |
| Context Engineering & Tools | Kontext je Phase klein halten; Werkzeugvertrag und Persistenz nicht dem Prompt überlassen. [Fallstudie mit kleinen Modellen](tool-calling-kleine-modelle.md) | Getrennt nachweisen: richtige Werkzeugwahl, gültige Argumente, fachliche Zulässigkeit, erfolgreich beobachteter Effekt. Auch „kein Werkzeug“ kann richtig sein. |
| Daten, Retrieval & Gedächtnis | Autoritativen Arbeitszustand separat speichern. Erst dann dokumentbasiertes Retrieval ergänzen; Embeddings und einen Index nur einsetzen, wenn ein Suchtest ihren Nutzen zeigt. [Lokale Embeddings und gefiltertes Retrieval](../rag/lokale-embeddings.md) | Keine fremden Treffer; Recall@k separat gegen exakte Suche in der erlaubten Teilmenge messen. Index und KV-Cache sind nicht der autoritative Zustand. |
| Protokolle & APIs | Interner C#-Port als Ausgangspunkt; HTTP-API oder MCP erst an einer echten Integrationsgrenze. Webhooks, MCP und Agent-zu-Agent-Kommunikation nicht als austauschbare Schnittstellen behandeln. [MCP-Protokollzustand](../mcp/protokoll-2026-07-28.md) | Versionsverhandlung, Abbruch, Fehlercodes und Wiederaufnahme separat vom fachlichen Zustand testen; kein impliziter Zugriff durch eine Verbindung. |
| Evals & Tracing | Testfälle mit erwarteten Ergebnissen und hostseitig beobachteten Effekten. [Konkreter .NET-Versuchsplan](agenten-evals-tracing-dotnet.md) | Ein Trace erklärt, wo etwas scheiterte; der Eval entscheidet am festgelegten Soll, ob der Ablauf korrekt war. |
| Sicherheit & Kontrolle | Freigaben, Scope und Ressourcenlimits im Host erzwingen. Kontext aus Dokumenten und Tools bleibt Daten, keine Autorisierung. [Revisionsgebundene einmalige Freigaben](freigaben-einmalig-dotnet.md) | Kein Schreibvorgang ohne passende, aktuelle Freigabe. Negative Fälle für fehlende Freigabe, veraltete Revision und Wiederholung gehören in die Tests. |
| Ausführung & Deployment | Zuerst lokaler CLI-Host; dann CI und bei echtem Bedarf eigener Worker oder Container. Für Avalonia separat [Headless-Tests](../dotnet/avalonia-headless.md) nutzen. Keinen Cluster nur wegen eines lokalen Modellaufrufs einführen. | Sauberer Start nach Neustart, reproduzierbarer Restore, kein Secret oder Modellgewicht im Repo und klare Aussagen dazu, welche Plattform bzw. Runtime tatsächlich getestet wurde. |

## Ein sinnvoller Lernpfad

1. **Ein lokaler Modellaufruf in C#.** Modell, Runtime, Backend und Version notieren. [LLamaSharp](../dotnet/llamasharp-lokale-inferenz.md) zeigt einen echten CPU-Smoke-Test; er belegt noch kein Tool Calling.
2. **Ein lesendes Werkzeug, eine bewusst verweigerte Aktion.** Einen deterministischen Fake bauen und separat kleine Modelle testen. Tool-Erfolg nicht am Antworttext messen.
3. **Zustand und Wiederanlauf.** Einen unterbrochenen Auftrag mit stabiler Operations-ID neu aufnehmen. Die Tests für den lokalen Commit und für einen externen Seiteneffekt ausdrücklich trennen.
4. **Dasselbe Szenario als Eval durchspielen.** Erst Prüfmaßstab und Trace stabilisieren; dann zwei echte Modell-/Runtime-Profile vergleichen. Frameworks anhand dieser Anforderungen auswählen, nicht andersherum.

**Vertiefung:** [Architekturentscheidungen aus GitHub wiederfinden](../rag/projektgedaechtnis-entscheidungen-relore.md) trennt historische Belege, aktuellen Code und autoritativen Arbeitszustand.

**Coding-Harnesses im Vergleich:** [Erinnerung, Nachweis und Freigabe](coding-harness-erinnerung-nachweis-freigabe.md) ordnet sechs Praxisquellen ein und zeigt, welche Nachweise ein Abschluss-Gate braucht.

**Bezug zum Handbuch:** [Kap. 2.6 Provider und APIs](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/02_KI-Entwicklungswerkzeuge/06_Provider_und_APIs.md), [Kap. 7.6 Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) und [Kap. 8.4 Vektordatenbanken](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/04_Vektordatenbanken.md) behandeln die Schichten im Detail. Die Praxisnotizen trennen ausdrücklich belegte Befunde von Lern- und Testvorschlägen.

Für lange Projekte: [Ereignisgesteuerte Agenten und fortsetzbare Aufgaben](ereignisgesteuerte-agenten-fortsetzbare-aufgaben.md) trennt Chat, Kontext, Projektakte, Task-State und Inferenzkapazität.

## Sieben Übungen: vom Streaming zum Handoff

**Ergänzung 09.12.2026.** Die Reihenfolge ist ein Lernvorschlag, keine Framework-Pflicht und keine Schätzung von sieben Wochen. Ein durchgängiges Beispiel reicht: ein lokaler Assistent für synthetische technische Dokumente. Jede Übung hat ein eigenes Prüfkriterium und erweitert denselben Assistenten. Microsoft.Extensions.AI ist ein sinnvoller Einstieg für 1–3; für 4–7 ist Microsoft Agent Framework ein Kandidat, kein Muss. Die Belege unten stammen aus den jeweiligen Originaldokumentationen; die Übungen wurden dafür nicht ausgeführt.

| Schritt | Kleines Projekt | Abnahmevorschlag |
| --- | --- | --- |
| 1 · LLM-API | Konsolenchat mit [`IChatClient.GetStreamingResponseAsync`](https://learn.microsoft.com/de-de/dotnet/ai/ichatclient); zuerst Fake, dann bewusst konfigurierter lokaler Provider. | Teilantworten erscheinen vor Ende; Abbruch stoppt die Verarbeitung kontrolliert. |
| 2 · Tool Calling | Eine lesende C#-Methode über [`AIFunctionFactory`](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/ai-tools) bereitstellen, etwa Stichwort → Dokument-ID. | Richtiger Tool-Aufruf, korrekte Parameter und bewusstes Nichtaufrufen prüfen; ungültige Argumente lösen keine Operation aus. |
| 3 · PDF-RAG | Eine PDF-Frage mit wenigen synthetischen PDFs und Seitenbeleg beantworten; [Microsoft-Quickstart](https://learn.microsoft.com/dotnet/ai/quickstarts/quickstart-ai-chat-with-data) belegt RAG-Grundmechanik, nicht PDF-Auslesequalität. Separat: [PDF-Inhaltssuche](../rag/dotnet-pdf-inhaltssuche.md). | Zitat zeigt die richtige PDF-Revision und Seite; fehlender Beleg führt zu Nichtwissen, nicht erfundener Seitenzahl. |
| 4 · Gesprächsgedächtnis | [AgentSession speichern und laden](https://learn.microsoft.com/en-us/agent-framework/agents/conversations/storage), getrennt von Projektgedächtnis und Aufgabenledger. | Neue Anwendung lädt nur die berechtigte Session; ein neuer Nutzer sieht nichts davon. Kein Produktauftrag gilt wegen einer Chat-Zeile als erledigt. |
| 5 · Workflow | Recherche in ausgeprägte Schritte teilen: Fundstellen → Belege prüfen → Entwurf. [MAF Workflows](https://learn.microsoft.com/en-us/agent-framework/concepts/workflows/) oder kleiner typisierter Ablauf. | Nach Neustart setzt der Host an der passenden Stufe fort; kein bestätigter Effekt wird doppelt ausgelöst. |
| 6 · Evals | [Microsoft.Extensions.AI.Evaluation](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/libraries) für Antwortkriterien prüfen; Tool, Parameter und beobachtete Wirkung separat deterministisch testen. | Gute Formulierung kann falsche ID, fehlenden Nachweis oder einen unzulässigen Effekt nicht als Erfolg markieren. |
| 7 · Multi-Agent | Recherche- und Prüferrolle koppeln, etwa mit [MAF Handoff](https://learn.microsoft.com/en-us/agent-framework/workflows/orchestrations/handoff). | Handoff hat klaren Scope, Budget und Ergebnisformat. Gleiche Fixtures gegen die Ein-Agenten-Baseline prüfen; nur bei belegtem Vorteil übernehmen. |

Evals stehen in der Reihenfolge als eigene Übung, **einfache Prüforakel kommen aber ab Schritt 1 mit**. Die kleine Übungsreihe ersetzt weder [Revisionsfreigabe](freigaben-einmalig-dotnet.md) noch [Wiederanlaufnachweis](workflow-checkpoints.md).

## .NET-Einstieg ohne Cloud- oder Sprachwechsel

[Sandeep Pal: .NET-Lernroadmap](https://www.linkedin.com/posts/sandeeppal_dotnet-csharp-generativeai-share-7537024538153324544-WoBC/), öffentlicher Lernvorschlag, geprüft am 11.12.2026. Übertragbar sind Modellgrundlagen, Integration, Retrieval, Agenten und Betrieb. Der 90-Tage-Plan ist eine Empfehlung des Autors, kein Nachweis für Dauer oder Produktionsreife. Semantic Kernel, Agent Framework, Azure und Gemini sind keine gemeinsame Voraussetzung für die erste lokale Übung.

**Praktischer Einstieg:** Einen Dokumentenassistenten auf synthetischen Daten stufenweise ausbauen. Zuerst eine C#-Konsolenanwendung mit `IChatClient` gegen Ollama; dann Belege mit Seitenverweis zurückgeben; danach genau ein lesendes Werkzeug ergänzen und falsche Argumente im Host ablehnen. [Microsofts lokaler Quickstart](https://learn.microsoft.com/en-us/dotnet/ai/quickstarts/chat-local-model) zeigt den Modellanschluss. [Microsoft.Extensions.AI](https://learn.microsoft.com/en-us/dotnet/core/extensions/artificial-intelligence) dokumentiert die Schnittstellen für Chat und Embeddings. Das Agent Framework ist erst dann zusätzlich interessant, wenn Agenten oder explizite Workflows ein konkretes Problem lösen. [Framework-Übersicht](https://learn.microsoft.com/agent-framework/overview).

**Python bleibt eine zweite Option:** Dasselbe Fachbeispiel mit denselben Testdaten beurteilen, etwa Dokument-ID, Fundstelle und „kein belegter Treffer“. Für Tool-Aufrufe gibt es bereits ein [gemeinsames Offline-Eval in Python und C#](openai-cookbook-tool-eval-python-und-csharp.md). Der Test weist dieselben Erwartungen nach, nicht gleiches Modellverhalten. Für einen geteilten lokalen Server beim Lernprojekt zusätzlich die Wartezeit eines parallelen kurzen Requests erfassen; ein erfolgreicher Einzellauf ist kein Kapazitätsnachweis. Kein neuer Lauf für diese Einordnung.

**Fachartikel zu den Roadmap-Stichwörtern:** [Structured Outputs mit Ollama](../dotnet/ollama-structured-outputs.md) trennt JSON-Ausgabe, Schema und fachliche Prüfung. [Weitere Themen im Backlog](https://github.com/MaikHo/AI-KnowledgeBase/issues/90).

[Chunking und Hybrid Search](../rag/chunking-und-hybrid-search.md) zeigt, wie Stichwort- und Vektorsuche dieselben prüfbaren Fundstellen verwenden.

[Sampling und Modellparameter](../lokal/ollama-sampling-und-modellparameter.md) trennt Temperatur, Top-p und Seed von Kontext- und Laufbudgets.

[Streaming, Abschluss und Abbruch](../lokal/ollama-streaming-abschluss-und-abbruch.md) erklärt den nativen Ollama-Vertrag und gemeinsame Prüffälle für C# und Python.

[Semantic Kernel, Microsoft.Extensions.AI oder Agent Framework?](../dotnet/semantic-kernel-extensions-ai-agent-framework.md) grenzt Modellanschluss, bestehende Plugins und Agenten-Workflows ab.

## Primärquellen

- [Microsoft.Extensions.AI](https://learn.microsoft.com/en-us/dotnet/ai/ai-extensions) und [Agent Framework: Observability](https://learn.microsoft.com/en-us/agent-framework/agents/observability/).
- [Ollama Chat-API](https://docs.ollama.com/api/chat) und [SciSharp LLamaSharp v0.30.0](https://github.com/SciSharp/LLamaSharp/releases/tag/v0.30.0).
- Ergänzende versionsbezogene Primärquellen stehen in den verlinkten Fachnotizen.

## Backend-Grundlagen zuerst, Cloud-Dienste bei Bedarf

[Kanaiya Katarmals Roadmap-Vorschau](https://lnkd.in/p/eQADaERt) ergänzt die Lernliste um APIs, Authentifizierung, Datenzugriff und Hintergrundarbeit. Diese Grundlagen sind auch für lokale Anwendungen sinnvoll. Kubernetes, Azure-Dienste und mehrere Datenbanken sind dagegen **keine Pflicht** für den lokalen Einstieg. Die Roadmap ist eine Empfehlung des Autors, kein Beleg für eine notwendige Reihenfolge oder Produkteignung.

**Kleine Lernschritte mit gleichem Ergebnisvertrag:** Erst den lokalen Chat in C# und Python mit demselben Ollama-Vertrag prüfen. Danach einen lesenden Dokumentendienst so ergänzen, dass beide Clients dieselben synthetischen Testfälle, berechtigten Fundstellen und Fehlermeldungen sehen. Erst wenn ein Auftrag wirklich außerhalb der Anfrage weiterlaufen muss, Hintergrundverarbeitung ergänzen. [Microsoft Learn: lokaler Chat](https://learn.microsoft.com/en-us/dotnet/ai/quickstarts/chat-local-model) · [Ollama Chat-API](https://docs.ollama.com/api/chat) · [ASP.NET Core: Background Services](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services?view=aspnetcore-10.0). Ein Background Service allein ist noch kein dauerhaft gespeicherter Job. Kein eigener Lauf für diesen Nachtrag.

## Selbstcheck: Wer erzeugt Vektoren, wer antwortet?

Nimm zwei Fassungen derselben synthetischen Dienstanweisung. Der Embedder (`IEmbeddingGenerator`) erzeugt Suchvektoren; die Anwendung wählt zugängliche und gültige Fundstellen; `IChatClient` liefert die Antwort, bei Bedarf gestreamt. Wenn die gültige Fassung fehlt, lautet das Soll „keine gültige Quelle gefunden“, nicht die alte Fassung flüssig ausgeben. Beide Schnittstellen sind getrennte Abstraktionen in [Microsoft.Extensions.AI](https://learn.microsoft.com/de-de/dotnet/ai/microsoft-extensions-ai). Dieselbe Rollenaufteilung gilt für einen Python-Adapter, auch wenn dort die .NET-Schnittstellennamen nicht verwendet werden. Das ist eine eigene Übung zum Themencheck, kein nachgesprochenes Interview und kein ausgeführter Test.
