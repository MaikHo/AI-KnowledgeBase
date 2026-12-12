---
title: "LoRA und QLoRA: Was die Speicherzahlen bedeuten und wann ein Adapter hilft"
kind: guide
updated: 2026-12-10
tags: [fine-tuning, lora, qlora, lokale-llms, evaluation, rag]
description: "Die Originalversuche hinter 35 MB, 48 GB und 99,3 Prozent einordnen und Adapter fair mit der Ausgangsversion vergleichen."
---

# LoRA und QLoRA: Was die Speicherzahlen bedeuten und wann ein Adapter hilft

**Faustregel:** Ändert sich das Wissen, ist Suche mit nachvollziehbaren Quellen der erste Kandidat. Wiederholt das Modell trotz richtiger Informationen denselben Verhaltensfehler, etwa ein falsches Ausgabeformat, kann ein Adapter helfen. Ein Adapter ist kein besser durchsuchbarer Dokumentbestand und kein Ersatz für die Validierung einer Ausgabe.

## Drei Zahlen, drei verschiedene Messgrößen

| Zahl | Was tatsächlich belegt ist | Was daraus nicht folgt |
| --- | --- | --- |
| **35 MB** | Im [LoRA-Paper, Abschnitte 4.2 und 7.1](https://arxiv.org/pdf/2106.09685#page=5), ist das ein Adapter-Checkpoint für GPT-3 175B: Rang 4 auf den Query- und Value-Projektionen. Die rund 350 GB vergleichen die Autoren mit dem vollständigen Checkpoint. Der dort berichtete etwa dreifach geringere Trainingsspeicher ist eine **andere** Messgröße. | Dass der Adapter ohne Basismodell läuft oder jedes Modell mit LoRA denselben Speicherfaktor erreicht. |
| **48 GB** | [QLoRA (Dettmers et al., 2023)](https://proceedings.neurips.cc/paper_files/paper/2023/file/1feb87871436031bdc0f2beaa62a049b-Paper-Conference.pdf) trainiert einen Adapter über einem eingefrorenen, quantisierten LLaMA-65B-Basismodell auf einer 48-GB-GPU. Zum Ansatz gehören NF4, Double Quantization und ein Paged Optimizer. Das Paper beziffert den viel teureren Volltrainingsvergleich bei 16 Bit für dieses Setup mit über 780 GB. | Dass 65B grundsätzlich auf jede einzelne GPU passen. Auch der direkte Qualitätsvergleich gegen vollständiges Fine-Tuning und die Vergleiche gegen 16-Bit-LoRA sind im Paper unterschiedliche Experimente mit unterschiedlichen Modellgrößen. |
| **99,3 %** | In [Abschnitt 5 und Tabelle 6 der QLoRA-Arbeit](https://arxiv.org/pdf/2305.14314#page=10) ist das Guanacos relativer Score gegenüber dem damaligen ChatGPT (GPT-3.5 Turbo) auf dem Vicuna-Benchmark. GPT-4 beurteilte die Antworten; die Autoren mittelten beide Antwortreihenfolgen, weil die Reihenfolge das Urteil beeinflusste. Die Tabelle nennt für den Mittelwert ein 95-%-Intervall mit einer Breite von ±4,4 Prozentpunkten. | Dass das Modell 99,3 % der Fähigkeiten einer ChatGPT-Version erreicht oder bei eigenen Aufgaben ähnlich abschneidet. |

Beim normalen Voll-Fine-Tuning werden die Modellgewichte trainiert. LoRA friert sie ein und lernt kleine Matrizen für ausgewählte Schichten. QLoRA hält zusätzlich die Basis quantisiert und trainiert die Adapter darüber. Das sind Entscheidungen darüber, **welche Parameter sich ändern und wie viel Speicher das Training braucht**. Sie sind nicht dasselbe wie die Wahl der Trainingsdaten oder des Lernziels. Die [PEFT-Dokumentation](https://huggingface.co/docs/transformers/en/peft) zeigt, wie Adapter in ein Basismodell eingebunden werden.

## Daten, Distillation und Präferenzen sind andere Entscheidungen

- **Synthetische Daten:** [Stanford Alpaca](https://crfm.stanford.edu/2023/03/13/alpaca) berichtet 52.000 generierte Beispiele und weniger als 500 USD für deren Erzeugung. Der getrennte 7B-Trainingslauf soll unter 100 USD gekostet haben, lief aber etwa drei Stunden auf **acht A100 mit je 80 GB**. Das sind historische Projektangaben, keine Einzel-GPU- oder heutige Preiszusage. Prüfe Rechte für Lehrermodell, Daten, Ausgabe und beabsichtigte Nutzung separat.
- **Distillation:** [Hsieh et al., ACL 2023](https://aclanthology.org/2023.findings-acl.507/) zeigten, dass ein 770M-T5 mit zusätzlicher Aufsicht aus Lehrerbegründungen einen mit wenigen Beispielen geprompteten 540B-PaLM auf einem konkreten Benchmark mit 80 % der Daten übertraf. Das ist ein Ergebnis zur Aufgabenübertragung, kein Ersatz des Lehrermodells für beliebige Aufgaben.
- **DPO:** [Rafailov et al., NeurIPS 2023](https://proceedings.neurips.cc/paper_files/paper/2023/hash/a85b405ed65c6477a4fe8302b5e06ce7-Abstract-Conference.html) optimieren aus bevorzugten und nicht bevorzugten Antworten, ohne ein separates Reward Model zu trainieren oder im Optimierungsschritt Antworten aus dem Lernmodell zu ziehen. Die Autoren vergleichen gegen eine Referenzpolitik. Eine pauschale Aussage wie „DPO braucht immer zwei Modelle statt vier“ ist kein zuverlässiges Betriebsbudget.

## Eine lokale Entscheidung ohne Hardware-Orakel

Für 27 Milliarden Parameter ergeben reine 4-Bit-Werte rechnerisch **13,5 GB**: `27e9 × 4 ÷ 8`. Das ist nur eine idealisierte Rechnung für Gewichtsdaten, **kein** Nachweis für Training oder Inferenz auf einer GPU mit 32 GB. Quantisierungsmetadaten, unquantisierte Tensoren, Adapterzustand, Aktivierungen und temporäre Puffer fehlen. Kontextlänge, Batchgröße und Trainingstechnik sind separat zu begrenzen. Auch ein lokal lauffähiger quantisierter Inferenzstand belegt keinen kompatiblen Trainings- und Exportpfad. [Qwen nennt Trainingswerkzeuge für seine Modellfamilie](https://github.com/QwenLM/Qwen3.8); die tatsächlich eingesetzte Modellrevision, das Adapterformat und die Inferenz-Runtime müssen separat zusammenpassen.

**Prüfplan, nicht ausgeführt:**

1. Zuerst eine überschaubare Zielaufgabe mit überprüfbarem Soll festlegen, etwa ein fachliches JSON-Schema mit zulässigen Feldwerten. Setze einen unberührten Testbestand beiseite, bevor Trainingsdaten entstehen. Varianten einer Quelle oder eines Prompts gehören zusammen in denselben Split.
2. Dieselben Fälle zuerst mit Ausgangsmodell und klarer Instruktion lösen. Bei fehlenden Fakten dieselbe Basis mit passendem Retrieval vergleichen. Erst wenn das Problem damit bestehen bleibt, einen Adapter für genau diese Aufgabe prüfen.
3. Ausgangsmodell und Adapter mit derselben Modellrevision, demselben Template, derselben Laufzeitquantisierung wo technisch möglich und gleichem Ausgabe-Budget vergleichen. Wenn ein Merge oder Export die Quantisierung verändert, diese Variante getrennt messen. Zusätzlich harmlose Aufgaben außerhalb des Trainingsziels, korrekte Verweigerung bei fehlenden Belegen und unerwünschte Ausgabeänderungen prüfen. Der [Befund von Biderman et al.](https://arxiv.org/abs/2405.09673) zeigt an untersuchten Aufgaben, warum Lernfortschritt und Verlust bereits vorhandener Fähigkeiten getrennte Kennzahlen sind.
4. Übernahme nur bei Verbesserung der Zielaufgabe und ohne vorab definierte Rückschritte. Für JSON kann dasselbe Prüfschema in Python oder C# gelten; es braucht keinen zweiten Modellserver. Quellenbezug und fachliche Korrektheit getrennt protokollieren. [Handbuch Kap. 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) unterscheidet genau diese Bewertungsdimensionen. Der [Qwen-Routing-Vergleich](qwen-modellrouting-und-kontextlaenge.md) zeigt ergänzend, warum auch unterschiedliche Hardwareprofile keine faire Qualitäts- oder Tempoaussage erlauben.

**Prüfstatus:** Originalarbeiten und Quellen gesichtet, Speicherbeispiel gerechnet. Kein Adapter trainiert oder geladen; keine VRAM-Messung, keine Aussage zum Durchsatz eines bestimmten Servers.

Anlass für die Quellenprüfung: [öffentlicher Methodenüberblick zu LLM-Fine-Tuning](https://www.linkedin.com/posts/sivasankar-natarajan_llm-finetuning-generativeai-share-7535578672263675904-5S-u/).

Für die Einordnung von Durchsatz, Schrittzeit und Verlustkurven siehe [LLM-Trainingslogs lesen](llm-trainingslogs-durchsatz-und-loss.md).
