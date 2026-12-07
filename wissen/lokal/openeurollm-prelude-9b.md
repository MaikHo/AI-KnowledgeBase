---
title: "OpenEuroLLM Prelude 9B: Beim Training nachsehen können"
kind: release
updated: 2026-12-07
tags: [lokale-llms, openeurollm, modelllizenz, training, europaeische-llms]
---

# OpenEuroLLM Prelude 9B: Beim Training nachsehen können

**Kurzurteil:** Als nachvollziehbare europäische Trainingsreferenz relevant; derzeit **kein Ersatz für ein lokal erprobtes Instruct-/Coding-Modell**. Es ist das erste offizielle Modell des Konsortiums, nicht das erste offene Sprachmodell aus Europa. Quellenstand: 07.12.2026.

| Artefakt | Was der veröffentlichte Stand belegt | Was daraus nicht folgt |
| --- | --- | --- |
| Gewichte und Checkpoints | [Ankündigung des Konsortiums](https://www.openeurollm.eu/blog/prelude-announcement), [offizielle Modellkarte](https://huggingface.co/openeurollm/prelude-base): dichter textbasierter Decoder, rund 9,1 Mrd. Parameter, Qwen3-nahe Architektur, Apache 2.0 für das Basismodell. Basis-, Vor-/Nach-Annealing- und weitere Zwischenstände sind dokumentiert. Die Karte nennt das offizielle `prelude-instruct` noch in Arbeit. | Kein produktiver Chat-/Agentenvertrag, kein belastbarer Tool-Calling-Nachweis. Experimentelle Fine-Tuning-Artefakte sind nicht mit der angekündigten offiziellen Instruct-Ausgabe gleichzusetzen. |
| Trainingsrezept und Messbelege | Die Modellkarte verlinkt [das gepinnte Trainingsrezept](https://github.com/OpenEuroLLM/oellm-autoexp/blob/fb7dd7acf259e6740ea718bbb5aecd88b34bf002/config/experiments/baby/baby_9b_dense.yaml), [Trainingslogs](https://wandb.ai/openeurollm-project/baby_9b_dense) und [Evaluationsergebnisse](https://huggingface.co/datasets/openeurollm/prelude-base-eval-scores). Die Projektangaben nennen rund 10 Billionen Trainingstokens und Leonardo (CINECA). | Verlinkte Logs oder Scores sind Anbieternachweise, keine unabhängig wiederholte Messung und kein vollständig reproduzierter Trainingslauf. Mehrsprachige Benchmarks messen weder zuverlässige Aufgabenbearbeitung noch freigegebene Werkzeuge. |
| Trainingsdaten | [Gepinnte Sammlungsdoku](https://github.com/OpenEuroLLM/training-data-collection/blob/62b1b63aed85ce6d92cf7a83ff6a5d9266f5704e/baby/README.md) trennt Warmup/Stable (~8 Billionen Tokens), Annealing (~2 Billionen) und Kontexterweiterung. Laut Detailstand sind Warmup-/Stable-Daten öffentlich verlinkt, während die Modellkarte die Daten der Decay-Phase noch als in Aufbereitung nennt. Die Datendoku verweist für Annealing und Kontexterweiterung auf eine weitere Sammlung. | Die weit formulierte Presse-/Projektankündigung allein bestätigt nicht, dass die exakten Daten **jeder** Phase bereits herunterladbar sind. Lizenz des Modells und Herkunft bzw. Rechte der einzelnen Datensätze getrennt prüfen. |

## Lokalität und großer Kontext

Die Modellkarte beschreibt Transformers, vLLM und SGLang, bei Serverinferenzen das Completions-Beispiel. Aus Ähnlichkeit zu Qwen3 folgt keine bestätigte GGUF-, Ollama- oder LM-Studio-Kompatibilität. Kein Lauf und kein Download der Gewichte in dieser Quellenprüfung. Für einen späteren Versuch erst Hersteller-/Converter-Support, Artefaktrevision und tatsächliches Kontextprofil prüfen.

**Überschlag, keine Messung:** Die [Architekturkonfiguration](https://github.com/OpenEuroLLM/oellm-autoexp/blob/fb7dd7acf259e6740ea718bbb5aecd88b34bf002/config/backend/megatron/baby/models/qwen3_dense_9b.yaml) und die Modellkarte nennen 36 Attention-Layer, acht KV-Gruppen und Head-Dimension 128. Klassischer unkomprimierter FP16-/BF16-KV-Cache: `36 × 2 × 8 × 128 × 2 Byte = 144 KiB pro Token`; bei 65.536 Tokens **9 GiB**, bei 262.144 Tokens **36 GiB**, je Sequenz. Rund 9,1 Mrd. Gewichte in BF16 addieren rechnerisch rund **17 GiB** vor Runtime-Puffern. Cache-Quantisierung, Offload, gemeinsamer Präfix und konkrete Engine ändern die tatsächlichen Werte; sie sind hier nicht gemessen. 256K Kontextunterstützung ist weder eine Empfehlung für die Standardkonfiguration noch eine Antwortzeitgarantie. Siehe [KV-Budget und Prefill](../dotnet/lokale-inferenz-prefill-und-kv-cache.md).

**Empfehlung:** Für Trainingstransparenz und Evaluation als Referenz beobachten. Ohne offiziell geprüften Instruct-Stand kein Ersatztest für einen vorhandenen Coding-Agenten nötig. Ein späterer lokaler Agentenvergleich müsste deutsches Instruction Following, strukturierte Werkzeugvorschläge, Umgang mit unklarem Auftrag und Ende-zu-Ende-Ergebnis getrennt nachweisen. Die Parameterzahl allein entscheidet diese Fragen nicht.
