---
title: "Hugging Face: Werkzeuglandkarte für Agenten, Daten und lokale Modelle"
kind: guide
updated: 2026-12-09
tags: [hugging-face, navigation, local-ai]
---

# Hugging Face: Werkzeuglandkarte für Agenten, Daten und lokale Modelle

Ein Einstieg nach **Aufgabe**, keine Empfehlung, alle Komponenten einzusetzen. Die Fachartikel tragen Versionsbezug, Prüfnachweise und Grenzen. Für eine lokale .NET-Anwendung sind diese Python-Bibliotheken oft Werkzeuge zur Vorbereitung oder separate Worker, nicht automatisch Teil des .NET-Produkts.

| Öffentliche Quelle | Wann lohnt sie sich? | Fachartikel |
| --- | --- | --- |
| [Hugging Face Hub](https://github.com/huggingface/huggingface_hub) | Eine konkrete Modellrevision samt Dateisatz kontrolliert beschaffen und offline übergeben. | [Modellartefakte und Prüfsummen](../dotnet/modellartefakte-hugging-face-hub.md) |
| [Diffusers](https://github.com/huggingface/diffusers) | Eine lokale Bildpipeline integrieren, ohne sie mit Textinferenz und Jobverwaltung zu vermischen. | [Bildworker und gemeinsame GPU](../dotnet/diffusers-lokaler-bildworker.md) |
| [Discord-Bots](https://github.com/huggingface/discord-bots) | Host und Modell-Backend als getrennte Komponenten verstehen und für einen privaten Bot das Cloud-Modell durch lokales Ollama ersetzen. | [Discord-Werkbank mit C# und Ollama](../dotnet/discord-werkbank-lokaler-ollama-bot.md) |
| [Speech-to-Speech](https://github.com/huggingface/speech-to-speech) | Einen lokalen Echtzeit-Sprachkanal entwerfen: erzeugtes, gesendetes und abgespieltes Audio sowie Task-Effekte getrennt behandeln. | [Unterbrechung, Wiedergabe und Task-Vertrag](../dotnet/speech-to-speech-unterbrechung-und-wiedergabe.md) |
| [Open TTS Leaderboard](https://github.com/huggingface/open-tts-leaderboard) | Deutsche Stimmen eingrenzen und Verständlichkeit, Fehlerkappung und Dialoglatenz getrennt prüfen. | [Deutsche Sprachausgabe abnehmen](../dotnet/open-tts-leaderboard-deutsche-sprachausgabe.md) |
| [Accelerate](https://github.com/huggingface/accelerate) | PyTorch-Modelle auf Geräte verteilen oder Speicher auslagern. Löst nicht das Serving für mehrere Nutzer. | [Modellplatzierung und Serving trennen](../dotnet/accelerate-geraeteplatzierung.md) |
| [Optimum ExecuTorch](https://github.com/huggingface/optimum-executorch) | Ein Modell für die eingebettete Inferenz exportieren; tatsächliches Backend gesondert nachweisen. | [Export und Zielgerät abnehmen](../agentic/executorch-export-und-backend-nachweis.md) |
| [timm](https://github.com/huggingface/pytorch-image-models) | Ein PyTorch-Bildmodell auswählen und denselben Bildvorverarbeitungs- und Ausgabevertrag beim .NET-Export erhalten. | [timm, ONNX und Bildvorverarbeitung](../dotnet/timm-onnx-bildvorverarbeitung.md) |
| [LeRobot](https://github.com/huggingface/lerobot) | Episoden als Prüfdaten strukturieren und Offline-Replay von echten Effekten unterscheiden. | [LeRobot und Agenten-Replay](../agentic/lerobot-episoden-und-agenten-replay.md) |
| [Datasets](https://github.com/huggingface/datasets) | Eine Auswertung an einen versionierten Datenstand und eine reproduzierbare Auswahl binden. | [Revision und Streaming-Replay](../dotnet/datensatz-revision-und-streaming-replay.md) |
| [Dataset Viewer](https://github.com/huggingface/dataset-viewer) | Einen Datensatz vorab verstehen, ohne die Vorschau mit Vollständigkeit zu verwechseln. | [Datensatzvorschau und Vollständigkeit](../dotnet/datensatzvorschau-und-vollstaendigkeit.md) |
| [Notebooks](https://github.com/huggingface/notebooks) | Lehrbeispiele auf API-Brüche, Messbedingungen und tatsächliche Laufnachweise prüfen, bevor man sie übernimmt. | [Vom Notebook zum Versuchsnachweis](../agentic/hugging-face-notebooks-versuchsnachweis.md) |
| [Cookbook](https://github.com/huggingface/cookbook) | RAG-Experimente aufsetzen: Retrieval, Reranking, Eval-Cache und Belege getrennt prüfen. | [Drei RAG-Notebooks im Quellenreview](../rag/hugging-face-cookbook-rag-evaluation.md) |
| [smolagents](https://github.com/huggingface/smolagents) | Tool Calling und modellgenerierte Codeausführung vergleichen; Run-Ende nicht mit bestätigtem Effekt gleichsetzen. | [Run- und Effektnachweis](../agentic/smolagents-run-und-effektnachweis.md) |
| [Hugging Face MCP Server](https://github.com/huggingface/hf-mcp-server) | Identitätsabhängigen Tool-Katalog gegen tatsächliche Freigabe und Ergebnisse abgrenzen. | [Tool-Liste, Freigabe und Ergebnis](../mcp/hugging-face-mcp-server.md) |
| [Hugging Face Skills](https://github.com/huggingface/skills) und [NVIDIA SkillSpector](https://github.com/NVIDIA/SkillSpector) | Skills als wiederverwendbare Arbeitsanleitungen prüfen. Ein Scanner ist ein Prüfschritt, keine Ausführungsfreigabe. | [Hugging Face Skills](../skills/hugging-face-skills.md) · [NVIDIA SkillSpector](../skills/nvidia-skillspector.md) |
| [Transformers](https://github.com/huggingface/transformers) | Modellklasse, Tokenizer und Chat-Template als Referenz prüfen; Import in Ollama getrennt abnehmen. | [Transformers v5 und der lokale Modellvertrag](transformers-v5-lokaler-modellvertrag.md) |
| [Transformers CI](https://github.com/huggingface/transformers-ci) | Einen Fix gegen die tatsächlich fehlschlagende Basis belegen und fehlende Testergebnisse erkennen. | [CI-Reproduktion und Fixnachweis](../agentic/ci-reproduktion-und-fixnachweis.md) |

## Dazu passend: zwei Software-Fabrik-Ansätze

- [factory](https://github.com/ingo-eichhorst/factory): Rust-Daemon und Sitzungssteuerung im Quellcode. Interessant für Scheduler, Lock und Abschlussereignisse. [Fallstudie](../agentic/factory-rust-daemon-herdr.md)
- [FLK: Zusammenarbeit mit Claude](https://flk-consulting.de/zusammenarbeit-mit-claude/): Erfahrungsbericht plus nachvollziehbare Arbeitsartefakte; geeignet, um Behauptungen über den Ablauf von echten Freigabenachweisen abzugrenzen. [Fallstudie](../agentic/claude-software-factory-flk.md)
