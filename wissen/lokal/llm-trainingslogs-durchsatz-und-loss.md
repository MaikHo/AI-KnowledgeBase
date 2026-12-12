---
title: "LLM-Training: Was Durchsatz und sinkender Loss tatsächlich zeigen"
kind: guide
updated: 2026-12-12
tags: [llm, training, throughput, evaluation]
description: "Trainingslogs lesen: Tokenmenge, Samples, Optimizer-Schritte und Qualität getrennt prüfen."
---

# LLM-Training: Was Durchsatz und sinkender Loss tatsächlich zeigen

[Kai Scheddin berichtet](https://de.linkedin.com/posts/kai-scheddin-aa716bb1_ki-machinelearning-deeplearning-activity-7536946314685718528-u3e-) aus einem laufenden Training von ungefähr 283.000 Tokens/s, 196 Samples/s und 0,1 s pro Schritt. Den Loss beziffert er nach rund 2.500 Schritten mit 1,63 statt anfangs 9,70. Das sind veröffentlichte Eigenangaben aus einem Trainingslauf, kein reproduzierbarer Benchmark. Der Beitrag belegt weder die Wirkung jeder genannten Optimierung einzeln noch die Eignung des Modells für einen bestimmten Anwendungsfall.

| Zahl | Was für einen Vergleich zusätzlich fehlt |
| --- | --- |
| Tokens/s | Welche Tokens? Nicht-Padding, tatsächlich in die Loss-Berechnung eingegangene Positionen oder alle verarbeiteten Positionen? Eine GPU oder alle Geräte? Welches Messfenster? |
| Samples/s | Originalbeispiele oder bereits gepackte bzw. unterteilte Sequenzen? Bei gleicher Sample-Rate können verschieden lange Samples sehr unterschiedliche Tokenmengen bedeuten. |
| Sekunden/Schritt | Mini-Batch oder Optimizer-Update? Gerätezahl und Gradientenakkumulation angeben. |
| Loss | Training oder getrennte Validierung? Gleiche Zieldefinition, Datenaufteilung und Tokenizer? Einen sinkenden Trainings-Loss nicht mit Antworten auf neuen Aufgaben gleichsetzen. |

**Plausibilitätsrechnung, kein Benchmark:** Falls beide Durchsatzangaben dieselbe Zeitspanne und dieselbe Zählbasis meinen, ergeben `283.000 / 196 ≈ 1.444` gezählte Tokens je gezähltem Sample. Das ist keine bestätigte Sequenzlänge oder Batch-Größe. Schon ein anderer Nenner oder ein anderes Messfenster macht die Rechnung irreführend. Trainingsdurchsatz ist auch nicht die Ausgaberate beim Chatten.

**Für die eigene Abnahme:** Batch und Sequenzlängen, Padding/Packing, Präzision, Hardware, Gradientenakkumulation und Zählfenster dokumentieren. Trainings- und Validierungs-Loss separat benennen. Auf zurückgehaltenen Daten prüfen und für den Zweck des Modells passende Aufgaben auswerten, etwa brauchbare Antworten oder korrekte strukturierte Ausgaben. Für eine Aussage über eine Optimierung nur eine Einstellung zwischen Vergleichsläufen ändern. Kein eigener Trainings- oder Inferenzlauf.

**Primärdokumentation, geprüft am 12.12.2026:** [Transformers Trainer](https://huggingface.co/docs/transformers/main_classes/trainer) unterscheidet Trainings- und Evaluierungseinstellungen einschließlich Gradientenakkumulation. [Hugging Face TRL: Packing und Padding](https://huggingface.co/docs/trl/en/reducing_memory_usage) erläutert, wie sich Sequenzen für die Verarbeitung bündeln lassen und bei welchen Strategien Tokens abgeschnitten werden können. Das belegt die Mechanik für diese Frameworks, nicht Scheddins Implementierung. Weiterführend: [LoRA/QLoRA und Evaluation](lora-qlora-vram-und-evaluation.md).
