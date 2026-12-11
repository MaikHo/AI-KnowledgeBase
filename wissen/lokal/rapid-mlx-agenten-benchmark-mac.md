---
title: "Rapid-MLX auf Apple Silicon: Schneller dekodieren ist nicht schneller fertig"
kind: guide
updated: 2026-12-09
tags: [mlx, macos, apple-silicon, ollama, python, dotnet, evaluation]
---

# Rapid-MLX auf Apple Silicon: Schneller dekodieren ist nicht schneller fertig

**Empfehlung:** Für einen privaten Mac mit Apple Silicon als zweiten Modellserver-Kandidaten prüfen, nicht ungeprüft Ollama oder LM Studio ersetzen. Für einen bestehenden Linux-/NVIDIA-Server lässt sich daraus keine Empfehlung ableiten. Die interessante Frage ist nicht nur Token/s, sondern **Zeit bis zur korrekt und vollständig gelösten Aufgabe** samt Tool-Runde.

**Geprüft:** [Rapid-MLX v1.1.6](https://github.com/raullenchai/Rapid-MLX/releases/tag/v1.1.6), [Apache-2.0](https://github.com/raullenchai/Rapid-MLX/blob/650a3cf12e0fc5832004940f7c0c4a87371d8a1a/LICENSE), Commit `650a3cf12e0f`; Release 08.12.2026 UTC, geprüft 09.12.2026. Abhängigkeiten und Gewichte separat lizenzieren. Keine Installation oder Mac-/GPU-Messung auf eigener oder fremder Hardware.

## Was belegt ist

- **Mechanismen:** Das Projekt beschreibt u. a. Continuous Batching, Prompt-Cache und quantisierten KV-Cache. [Apple MLX-LM](https://github.com/ml-explore/mlx-lm/blob/3c5fda5c25b7a0822fbd5db7d4b9223a6f9a18ca/README.md) dokumentiert ebenfalls Prompt-Caching und Batching; Cache-/Batching-Konfiguration ist Teil der Baseline, nicht automatisch ein exklusiver Vorteil.
- **Zwei Tool-Nachweise mit unterschiedlicher Tiefe.** Der [Capability-Benchmark](https://github.com/raullenchai/Rapid-MLX/blob/650a3cf12e0fc5832004940f7c0c4a87371d8a1a/scripts/benchmark_engines.py#L388-L441) prüft in diesem Zweig nur ersten sichtbaren Tool-Call, erwarteten Namen und parsebares JSON. Er misst damit nicht die richtige Bedeutung aller Argumente oder einen Effekt. Der [Tier-1-Releasejob](https://github.com/raullenchai/Rapid-MLX/actions/runs/48175406299/job/147907838931) war grün; die [Workflow-Datei](https://github.com/raullenchai/Rapid-MLX/blob/650a3cf12e0fc5832004940f7c0c4a87371d8a1a/.github/workflows/auto-release.yml#L448-L463) ruft den [Agenten-Smoke-Test](https://github.com/raullenchai/Rapid-MLX/blob/650a3cf12e0fc5832004940f7c0c4a87371d8a1a/tests/integrations/agent_smoke.sh) mit Qwen3.6-35B-8bit auf. Das ist stärkere veröffentlichte CI-Evidenz, **keine eigene Ausführung** und kein Beweis für alle Clients, Modelle oder Mac-Konfigurationen. OpenCode und Qwen Code sind laut [Support-Matrix](https://github.com/raullenchai/Rapid-MLX/blob/650a3cf12e0fc5832004940f7c0c4a87371d8a1a/README.md#agent-support) nicht Teil der fünf Tier-1-Clients.
- **Parser ist keine Ausführungsfreigabe.** [Der generische Parser](https://github.com/raullenchai/Rapid-MLX/blob/650a3cf12e0fc5832004940f7c0c4a87371d8a1a/rapid_mlx/tool_parsers/auto_tool_parser.py) erkennt verschiedene modelltypische Schreibweisen. Dass der Server Text als strukturierten Tool Call ausgibt, sagt noch nichts über Schema, richtige fachliche Argumente oder Berechtigung. Der Host prüft und autorisiert separat.

## Was „bis zu 4×“ nicht bedeutet

Die [Projekt-README](https://github.com/raullenchai/Rapid-MLX/blob/650a3cf12e0fc5832004940f7c0c4a87371d8a1a/README.md) wirbt mit einem Spitzenwert. Ein konkret dokumentierter [DFlash-Teilversuch](https://github.com/raullenchai/Rapid-MLX/blob/650a3cf12e0fc5832004940f7c0c4a87371d8a1a/docs/benchmarks/llm.md#dflash-speculative-decoding-results) meldet **3,24× Decode-Durchsatz** bei 1.024 Ausgabetokens auf M3 Ultra mit 512 GB, Qwen3.6-35B-A3B-8bit, gegen dieselbe Hardware ohne Speculative Decoding. Das ist eine einzelne veröffentlichte Projektmessung und **nicht** der Nachweis, dass Rapid-MLX einen vollständigen Coding-Auftrag um diesen Faktor gegenüber Apple MLX-LM beschleunigt.

In einem [anderen Projektversuch](https://github.com/raullenchai/Rapid-MLX/blob/650a3cf12e0fc5832004940f7c0c4a87371d8a1a/docs/benchmarks/recent-large-models-m3-ultra.md) werden u. a. 24,66 s mediane Zeit bis zum ersten Token und 43,4 Tok/s beim Dekodieren für Qwen3.8-27B-4bit auf M3 Ultra mit 256 GB angegeben. Reine Sensitivitätsrechnung: bei 255 weiteren Tokens ergeben sich näherungsweise 30,54 s; wäre ausschließlich das Dekodieren viermal so schnell, beliefe sich dieselbe Modellantwort rechnerisch auf 26,13 s, also **1,17×**. Nicht aus Rohdaten neu gemessen; kein Beleg, dass der angenommene Decode-Faktor bei diesem Modell erreichbar ist. Mehrere Modellrunden, Werkzeuge, Queueing und Dateitests fehlen in der Rechnung.

## Konkreter Mac-Versuch, Python oder C#

| Schritt | Fester Vertrag |
| --- | --- |
| 1 · Baseline wählen | Rapid-MLX gegen MLX-LM mit derselben MLX-Gewichtsrevision testen, soweit möglich. Ollama/LM Studio zusätzlich als Praxisvergleich, aber abweichendes GGUF, Quantisierung und Backend deutlich ausweisen. Mac-Chip, RAM, macOS, Versionen, Chat-Template, Modell-ID und Leistungsmodus erfassen. |
| 2 · Identische Tool-Fallliste | Ein erlaubtes read-only Stub-Tool, ein Mehrschrittfall mit zurückgegebenem Tool-Ergebnis, falsches JSON, unbekanntes Tool und abgebrochener Stream. Die [bereits ausgeführte Python-/C#-Fixture](../agentic/openai-cookbook-tool-eval-python-und-csharp.md) kann normalisierte Beobachtungen vergleichen. Sie ist selbst **kein** Nachweis für Rapid-MLX. Als Transport kommen der [Python-Client](openai-python-lokale-api-vertraege.md) und der [.NET-Adapter](../dotnet/openai-dotnet-lokaler-chat-adapter.md) infrage. |
| 3 · Last trennen | Kalt/warm, Einzelrequest und wenige parallele Requests, kurze und längere Prompts nicht zusammenwerfen. TTFT, Decode-Rate, Zeit bis letzter Antwort und bis bestandenem fachlichem Gate einzeln erfassen; Speicher/Swap und Fehlerquote dokumentieren. P50/P95 mit Fallzahl und Wiederholungen berichten. |
| 4 · Entscheidung | Erst wenn beide vollständigen Dialoge zuverlässig funktionieren und der Zeit- oder Ressourcenvorteil am Zielgerät relevant ist, zum bevorzugten Backend machen. Für den Speed-Test keine echten Zugänge oder schreibenden Tools. |

Das [Community-Benchmark-Protokoll](https://github.com/raullenchai/Rapid-MLX/blob/650a3cf12e0fc5832004940f7c0c4a87371d8a1a/community-benchmarks/README.md) trennt laut Projektdoku lokalen Lauf und Veröffentlichung. Ein Lauf kann allerdings bei fehlendem Modell einen Download auslösen. Für eine strikt lokale Messung Gewichte vorab prüfen und bereitstellen, erlaubte Endpunkte kontrollieren und Ergebnisse **nicht** automatisch teilen.

[Handbuch 11.3: Hardware](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/03_Hardware.md) und [lokale OpenAI-API-Verträge](openai-python-lokale-api-vertraege.md) ergänzen Leistungs- und Providerabgrenzung. Der A/B-Plan ist dokumentiert, aber auf keinem Mac ausgeführt.

## Praxisbericht: Splash und oMLX unter Einzel- und Parallellast

**Fremdmessung, gesichtet am 11.12.2026:** [Andreas Paehge](https://de.linkedin.com/posts/andreas-paehge-30614446_ki-lokaleki-qwen-activity-7537137463304265730-49je) berichtet auf demselben MacBook bei vier parallelen Anfragen 154 zu 107 Tok/s (oMLX/Splash), bei acht 208 zu 117 Tok/s. In seinen Einzelbeispielen war Splash je nach Aufgabe gleich schnell oder schneller. Die Beiträge nennen keine getrennten Latenzen je Anfrage und keine vollständige, reproduzierbare Konfiguration. Die Zahlen sind keine allgemeine Rangfolge und kein Kapazitätsnachweis für Ubuntu oder NVIDIA.

Beim Coding-Auftrag für eine 3D-Erde meldet der Beitrag 266 Sekunden mit oMLX gegenüber 105–116 Sekunden mit Splash. Es waren aber 13 gegenüber 4–5 Modellaufrufen. Kürzere Laufzeit kann hier auch weniger Modellarbeit bedeuten. Der Agent hatte laut Autor keinen Browser und keinen ausdrücklichen Prüfauftrag; eine unsichtbare Erde kam mit beiden Backends vor. Mehr Aufrufe sind daher kein Beleg für bessere Prüfung und die kürzere Zeit ist kein Beleg für gleiche Ergebnisqualität.

**Technische Einordnung:** [Splash 1.8.0](https://github.com/incoai/splash/releases/tag/1.8.0) ist ein Apple-Silicon-Backend. Das [oMLX-Handbuch am Release-Tag](https://github.com/jundot/omlx/blob/v0.8.6rc1/docs/Splash.md) beschreibt, dass oMLX Splash als externen Inferenzprozess hinter derselben Oberfläche betreiben kann. Für einen Vergleich deshalb den tatsächlich aktiven Engine-Pfad, Modellartefakt, Quantisierung und Cache-Zustand festhalten. Gleiche Modellnamen oder dieselbe URL garantieren nicht, dass die gleichen Bedingungen vorliegen.

**Konkrete Abnahme, nicht ausgeführt:** Zuerst denselben aufgezeichneten Request-Satz gegen beide Engines wiederholen, bei 1/4/8 parallelen Anfragen Zeit bis zum ersten Token, aggregierten Durchsatz und p95 pro Anfrage getrennt erfassen. Danach denselben Coding-Auftrag mit identischem Browser- und Testzugang ausführen. Die Zeit bis zur sichtbar gerenderten Erde nach unabhängigem Browsercheck vergleichen, nicht nur bis zum Ende der letzten Antwort. Fehlversuche, Modellaufrufe und Testnachweise mitprotokollieren. Kein eigener Mac- oder Serverlauf für diesen Nachtrag.
