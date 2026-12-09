# AI-KnowledgeBase

Öffentliche technische Wissensbasis für Agentic AI Engineering, .NET und lokale KI. Der Fokus liegt auf Entscheidungen, reproduzierbaren Experimenten und nachvollziehbaren Quellen. Toolnamen sind Beispiele, keine Vorgaben.

## Einstieg

[Themenlandkarte: Agentic AI mit C# und .NET](wissen/agentic/themenlandkarte-dotnet.md) sortiert den Einstieg nach Fähigkeiten und konkreten Abnahmen.

| Themenfeld | Erste Notiz |
|---|---|
| Vibe Coding und Agentic Software Engineering | [Lesetext](wissen/agentic/vibe-coding-agentic-engineering.md) · [Technische Grundlagen und Labor](wissen/agentic/vibe-coding-agentic-engineering-grundlagen.md) |
| Agentic AI Engineering, Orchestrierung, Agent Factories, Microsoft Agent Framework | [Agent Loop oder Workflow?](wissen/agentic/workflow-checkpoints.md) · [Rust-Factory](wissen/agentic/factory-rust-daemon-herdr.md) · [Claude Software Factory](wissen/agentic/claude-software-factory-flk.md) |
| Projektgedächtnis und Architekturentscheidungen | [Begründungen finden und am Code prüfen](wissen/rag/projektgedaechtnis-entscheidungen-relore.md) |
| Evals und Tracing für Agenten | [Gemeinsames Tool-Eval in Python und C#](wissen/agentic/openai-cookbook-tool-eval-python-und-csharp.md) · [Reproduzierbarer .NET-Versuchsplan](wissen/agentic/agenten-evals-tracing-dotnet.md) |
| Tool Calling, JSON-Schemas und Werkzeugverträge | [Fallstudie mit kleinen lokalen Modellen](wissen/agentic/tool-calling-kleine-modelle.md) · [Kontext- und Run-Budgets](wissen/agentic/kontext-und-run-budgets.md) |
| Human in the Loop, Scope und Wiederanlauf | [Menschliche Freigaben einmalig einlösen (.NET)](wissen/agentic/freigaben-einmalig-dotnet.md) |
| C#/.NET, AvaloniaUI, Softwarearchitektur und Clean Code | [UI-Tests ohne sichtbares Fenster](wissen/dotnet/avalonia-headless.md) · [.NET-Publish: Paket-Lock, Dateiinventar und native Abnahme](wissen/dotnet/dotnet-publish-artefaktnachweis.md) |
| Machine Learning mit C# | [Eigener ML.NET-Klassifikator mit Testdaten](wissen/dotnet/mlnet-klassifikation.md) · [Datensatzvorschau und Vollständigkeit](wissen/dotnet/datensatzvorschau-und-vollstaendigkeit.md) · [timm-Bildmodelle in .NET](wissen/dotnet/timm-onnx-bildvorverarbeitung.md) · [ONNX-Provider nachweisen](wissen/dotnet/onnx-runtime-execution-provider-nachweis.md) |
| Lokale LLMs, Ollama, LM Studio, RAG und persistentes Agentengedächtnis | [Embeddings austauschbar machen](wissen/rag/lokale-embeddings.md), [.NET-PDF-Suche mit Seitenherkunft](wissen/rag/dotnet-pdf-inhaltssuche.md), [Prefill und KV-Budget](wissen/dotnet/lokale-inferenz-prefill-und-kv-cache.md), [OpenEuroLLM Prelude 9B](wissen/lokal/openeurollm-prelude-9b.md), [Plato’s Key und Modellgedächtnis](wissen/agentic/platos-key-modellaktivierungen.md) |
| Modellartefakte für lokale Inferenz | [Hugging Face Hub: Revisionen, Prüfsummen und Offline-Übergabe](wissen/dotnet/modellartefakte-hugging-face-hub.md) |
| Private Bot-Kanäle | [Discord-Werkbank mit C# und Ollama](wissen/dotnet/discord-werkbank-lokaler-ollama-bot.md) |
| Lokale Bilderzeugung | [Diffusers: lokaler Bildworker neben laufender Textinferenz](wissen/dotnet/diffusers-lokaler-bildworker.md) |
| Lokale Inferenz direkt in C# | [LLamaSharp: In-Process, Worker oder Modellserver?](wissen/dotnet/llamasharp-lokale-inferenz.md) |
| Lokale OpenAI-kompatible APIs und SDKs | [Python: Ollama und LM Studio](wissen/lokal/openai-python-lokale-api-vertraege.md) · [.NET: lokaler Chat-Adapter](wissen/dotnet/openai-dotnet-lokaler-chat-adapter.md) · [Agents SDK: Session und RunState](wissen/agentic/openai-agents-sdk-zustandsgrenzen.md) |
| Open WebUI und Ollama | [Release-Notiz und Update-Prüfplan](wissen/lokal/releases-2026-12-04.md) |
| Model Context Protocol | [Grundlagen und Vertiefungen](wissen/mcp/protokoll-2026-07-28.md) · [Transport und Versionswahl](wissen/mcp/protokollverhandlung-und-transporte.md) · [Tool-Schemas und Serialisierung](wissen/mcp/tool-schemas-und-serialisierung.md) |
| Agent Skills | [Kuratierte Sammlungen und lokale Empfehlungen](wissen/skills/kuratierte-skill-sammlungen.md) · [Skills auswählen und sicher freigeben](wissen/skills/skill-auswahl-und-freigabe.md) · [Hugging Face](wissen/skills/hugging-face-skills.md) · [NVIDIA SkillSpector](wissen/skills/nvidia-skillspector.md) |
| OpenCode, Qwen Code und Codex | [Offene Vergleichsfragen](BACKLOG.md#coding-agenten) |

- [Hugging Face: Werkzeuglandkarte und Fachartikel](wissen/lokal/hugging-face-werkzeuglandkarte.md): Daten, Modellartefakte, lokale Inferenz, Agenten und CI; mit zwei Software-Fabrik-Fallstudien.
- [Wochenberichte](wochenberichte/2026-W49.md): Einstieg mit Kalenderwoche 49.
- [Handbuch-Quellenreview](wissen/agentic/handbuch-quellenreview.md): geprüfte Bezüge, Grenzen und vertiefende Experimente.
- [Offene Fragen](BACKLOG.md): Was als Nächstes untersucht werden sollte.
- [Redaktionsregeln](AGENTS.md): Quellen, Deduplizierung und Dokumentformat für Menschen und Agenten.

[Lokaler Sprachkanal für Agenten: Push-to-talk vor Echtzeit](wissen/dotnet/lokaler-sprachkanal-fuer-agenten.md) erklärt die Anbindung ohne Cloud- oder Telefonieanbieter. [Whisper für deutsche Transkription](wissen/dotnet/whisper-deutsche-transkription-abnehmen.md) vertieft die Abnahme von Stille, Negationen und Fachsprache.

## Aufbau

`wissen/<thema>/<slug>.md` enthält je eine fachliche Frage oder einen klar abgegrenzten Release-Befund; `wochenberichte/YYYY-Www.md` verweist auf diese Notizen, statt sie zu kopieren. Der Dateipfad ist die stabile ID. Ein Wiki, eine separate Datenbank oder ein Generator sind für den Einstieg nicht nötig.

Die Lizenzen der besprochenen Projekte gelten unabhängig von diesem Repository. Es werden keine fremden Codebestände übernommen.
