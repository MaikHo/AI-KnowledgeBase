---
title: "Accelerate: Modellplatzierung ist kein Serving"
kind: guide
updated: 2026-12-09
tags: [hugging-face, pytorch, local-llm]
---

# Accelerate: Modellplatzierung ist kein Serving

**Geprüfter Stand (09.12.2026):** Hugging Face [Accelerate v1.16.0](https://github.com/huggingface/accelerate/releases/tag/v1.16.0), Quellcode `f938aab2a89a`, [Apache-2.0 für die Bibliothek](https://github.com/huggingface/accelerate/blob/f938aab2a89a8822101937446057211b8059527b/LICENSE). Modellgewichte und Trainingsdaten separat prüfen.

| Aufgabe | Was der geprüfte Stand dafür bereitstellt |
| --- | --- |
| PyTorch trainieren | Das Trainingsskript übergibt Modell, Optimizer und DataLoader an `Accelerator.prepare()` und nutzt `accelerator.backward()`. `accelerate launch` startet das Skript für die gewünschte Umgebung; Mixed Precision sowie FSDP und DeepSpeed sind konfigurierbare Trainingsoptionen, keine Inferenzprofile. [Trainingsbeispiel und Launcher](https://github.com/huggingface/accelerate/blob/f938aab2a89a8822101937446057211b8059527b/README.md) |
| Großes Modell für Inferenz laden | `load_checkpoint_and_dispatch()` kann aus einem Speicherbudget eine `device_map` ableiten. Die dokumentierte automatische Platzierung nutzt GPU-Speicher zuerst, danach CPU und ggf. Datenträger. Die Hooks stellen ausgelagerte Gewichte für den jeweiligen Forward-Schritt bereit. Bei der hier dokumentierten sequentiellen Geräteaufteilung verarbeitet für einen Forward-Pass nur eine GPU zur selben Zeit. [Quellcode](https://github.com/huggingface/accelerate/blob/f938aab2a89a8822101937446057211b8059527b/src/accelerate/big_modeling.py#L500-L632), [Big-Model-Inference-Leitfaden](https://github.com/huggingface/accelerate/blob/f938aab2a89a8822101937446057211b8059527b/docs/source/usage_guides/big_modeling.md#L39-L76) |
| Training fortsetzen | `save_state()` und `load_state()` sind für Trainingszustand wie Modell, Optimizer, RNG und ggf. GradScaler gedacht; die Doku erwartet dasselbe Trainingsskript. Das ist weder ein Checkpoint für Agentenaufträge noch ein Nachweis, dass externe Aktionen beim Wiederanlauf genau einmal passieren. [Checkpoint-Doku](https://github.com/huggingface/accelerate/blob/f938aab2a89a8822101937446057211b8059527b/docs/source/usage_guides/checkpoint.md#L17-L30), [Workflow-Checkpoints](../agentic/workflow-checkpoints.md) |
| Mehrere Benutzer bedienen | Aus der Geräteplatzierung folgen weder eine Anfragewarteschlange noch ein Budget pro Nutzer oder eine belastbare Aussage zur Parallelität. Diese Eigenschaften müssen am tatsächlich verwendeten Inferenzdienst und gegebenenfalls an einer zentralen Warteschlange separat geprüft werden. |

**Wichtige Grenze im Code:** `Accelerator.prepare()` lehnt im verteilten Standardpfad ein Modell mit einer erkannten mehrteiligen `hf_device_map` ab. Der Guard prüft die tatsächliche Map und nicht bloß, ob irgendwo der String `"auto"` steht. Ein Inferenzprofil mit CPU-/Disk-Offload daher nicht als Ausgangspunkt für verteiltes Training übernehmen. [Guard](https://github.com/huggingface/accelerate/blob/f938aab2a89a8822101937446057211b8059527b/src/accelerate/accelerator.py#L1430-L1441), [Prüfung der Map](https://github.com/huggingface/accelerate/blob/f938aab2a89a8822101937446057211b8059527b/src/accelerate/accelerator.py#L4223-L4231)

**Einordnung für lokale Systeme:** Für gezieltes Training oder einen separaten Transformers-Versuch ist Accelerate eine Option. Für einen bestehenden Ollama-/Open-WebUI-Dienst würde ich es nicht als zusätzliche Schicht einführen. Falls ein Modell ohne Offload nicht lädt, kann Offload einen Einzelversuch ermöglichen; ob die Latenz brauchbar bleibt, ist dann eine eigene Messfrage. Falls ein Modell ohne Offload lädt, kann der gleiche Versuch mit und ohne Offload bei identischem Modell, Datentyp und Prompt VRAM, RAM, Zeit bis zur ersten sichtbaren Ausgabe und Decode-Rate getrennt erfassen. Mehrbenutzerbetrieb ist ein separater Lasttest mit festen Ankunftszeiten und Messung der Wartezeit. Release, Quellcode und Dokumentation geprüft; kein eigener Trainings-, Inferenz- oder GPU-Test.

[Zurück zum Grundlagenartikel](lokale-inferenz-prefill-und-kv-cache.md).
