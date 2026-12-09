---
title: "timm in .NET: ONNX-Modell und Bildvorverarbeitung gemeinsam abnehmen"
kind: guide
updated: 2026-12-09
tags: [dotnet, onnx, computer-vision, timm]
description: "Warum ein ladbares ONNX-Modell noch nicht garantiert, dass C# dieselben Pixel und Klassen wie PyTorch verarbeitet."
---

# timm in .NET: ONNX-Modell und Bildvorverarbeitung gemeinsam abnehmen

**Prüfstand 09.12.2026:** [timm v1.0.32](https://github.com/huggingface/pytorch-image-models/releases/tag/v1.0.32), Commit `b8ad33f27aa0`. [Apache-2.0 für den Bibliothekscode](https://github.com/huggingface/pytorch-image-models/blob/b8ad33f27aa0a46ee015c24ba3f104249accaeec/LICENSE); Gewichte, Drittkomponenten und Datensatzbedingungen separat anhand der gewählten Variante prüfen. Die [Hinweise des Projekts](https://github.com/huggingface/pytorch-image-models/blob/b8ad33f27aa0a46ee015c24ba3f104249accaeec/README.md#licenses) rechtfertigen keine pauschale kommerzielle Freigabe aller Checkpoints.

## Drei Dinge, die das Repo trennt

1. **Modell und Zweck.** Eine Architektur kann mehrere Checkpoints und Klassifikationsköpfe besitzen. Mit `num_classes=0` wird bei den dafür dokumentierten Modellen der Klassifikationskopf durch eine Identität ersetzt. Bei aktivem Pooling kommen dann Merkmale statt Klassen-Logits zurück. Vor einem Export entscheiden, ob die .NET-App klassifizieren oder Bildmerkmale weiterverarbeiten soll. [Versionierte Modell-API](https://github.com/huggingface/pytorch-image-models/blob/b8ad33f27aa0a46ee015c24ba3f104249accaeec/hfdocs/source/model_api.mdx#L44-L60)
2. **Checkpoint- und aktuelle Eingabedaten.** `pretrained_cfg` beschreibt die Quelle; eine geänderte Auflösung oder Kanalzahl überschreibt nicht einfach die Quellmetadaten. [`get_model_input_config`](https://github.com/huggingface/pytorch-image-models/blob/b8ad33f27aa0a46ee015c24ba3f104249accaeec/timm/models/_input.py#L158-L174) meldet die aktuelle Größe/Kanalzahl, [`resolve_input_data_config`](https://github.com/huggingface/pytorch-image-models/blob/b8ad33f27aa0a46ee015c24ba3f104249accaeec/timm/data/model_config.py#L13-L61) stimmt die effektive Vorverarbeitung darauf ab und lehnt widersprüchliche feste Eingaben ab. Bildgröße, Resize, Interpolation, Crop und Normalisierung nicht aus `224x224` oder dem Architekturnamen erraten.
3. **Export und Ausführung.** [Das ONNX-Beispiel](https://github.com/huggingface/pytorch-image-models/blob/b8ad33f27aa0a46ee015c24ba3f104249accaeec/onnx_export.py#L68-L122) verwendet `exportable=True`, verlangt aber bei manchen Window-Modellen eine geeignete Beispielgröße und Validierung der vorgesehenen Laufzeitformen. [Der Exporter](https://github.com/huggingface/pytorch-image-models/blob/b8ad33f27aa0a46ee015c24ba3f104249accaeec/timm/utils/onnx.py#L65-L100) verwendet ohne explizite Beispieleingabe einen Tensor, keinen vollständigen Bilddecoder. [Optionaler Forward-Vergleich](https://github.com/huggingface/pytorch-image-models/blob/b8ad33f27aa0a46ee015c24ba3f104249accaeec/timm/utils/onnx.py#L164-L181) prüft denselben Beispieltensor gegen ONNX; das testet nicht, ob .NET dieselbe Bilddatei zu denselben Tensorwerten verarbeitet.

## Abnahme zwischen Python und C#

**Artefaktvertrag:** Checkpoint-Revision, exportiertes ONNX inkl. ggf. externer Gewichtedateien, Opset, Namen/Typ/Layout der Tensoren, erlaubte Größen/Batches, Decoder-/Orientierungsregel, Farbraum und Kanalanordnung, Skalierung, Resize/Interpolation/Crop, Mean/Std und Ausgabeart festhalten. Klassifikationslabels samt Reihenfolge mit versionieren; Embedding-Ausgang dagegen nach Dimension, Pooling und beabsichtigtem Distanzmaß beschreiben. Die [C#-API](https://onnxruntime.ai/docs/api/csharp-api.html) kann Input-/Outputtypen und Dimensionen abgleichen, verrät daraus aber nicht zuverlässig die semantische Bedeutung der Pixel oder Klassen.

| Geplante Probe | Prüforakel |
| --- | --- |
| Dieselbe Bilddatei, Python und C# bis zum Tensor | Ein asymmetrisches Farbbild deckt Kanal-/Crop-Verwechslung auf; Tensorwerte innerhalb vorab erklärter Toleranz vergleichen. |
| Derselbe fest gespeicherte Tensor in PyTorch und ONNX Runtime | Logits bzw. Merkmale separat vergleichen; ein Shape-/Namenscheck genügt nicht. Bei Klassifikation abschließend Labels und Schwellen an einem datierten Holdout prüfen. |
| Bewusst vertauschte Kanäle oder Labels | Die passende Stufe muss fehlschlagen, selbst wenn Form, Datentyp und Inferenz gültig bleiben. |
| Export mit angeblich dynamischen Größen | Alle erlaubten realen Größen und Batch-Varianten auf dem gewünschten Runtime-/Provider-Profil ausführen; nicht unterstützte Varianten bewusst ablehnen. |

**Empfehlung:** Für einen ersten .NET-Durchstich einen konkreten, zulässig lizenzierten Checkpoint mit fester Eingabegröße und CPU-Runtime auswählen. Python für reproduzierbaren Export und Referenz, C# für den versionierten Paritätscheck und die Inferenz. Dynamische Größen und GPU erst getrennt qualifizieren. Das ergänzt die [ONNX-Vertragsprobe für Merkmale](mlnet-klassifikation.md#praxisprobe-onnx-gültige-form-falsche-merkmalreihenfolge). Quellen und Release-Code geprüft; kein Modell geladen, exportiert oder ausgeführt.
