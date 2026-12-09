---
title: "ExecuTorch: Export, Backend und Zielgerät getrennt abnehmen"
kind: guide
updated: 2026-12-09
tags: [executorch, edge, deployment]
---

# ExecuTorch: Export, Backend und Zielgerät getrennt abnehmen

**Geprüft am 09.12.2026:** [Optimum ExecuTorch v0.1.0](https://github.com/huggingface/optimum-executorch/releases/tag/v0.1.0) (`7ae7993e4048`, 05.11.2025), zusätzlich Entwicklungsstand `dc779b7fb1f2` (28.10.2026). [Apache-2.0 für den Exporter](https://github.com/huggingface/optimum-executorch/blob/7ae7993e4048b33cbd911f64cfd7eb53dd4d66ea/LICENSE), Modellgewichte und Runtime-Abhängigkeiten separat prüfen. Die [Release-Abhängigkeiten](https://github.com/huggingface/optimum-executorch/blob/7ae7993e4048b33cbd911f64cfd7eb53dd4d66ea/pyproject.toml) sind kein Lockfile der vollständigen Kombination.

**Fakten aus dem Code:** Der Python-Exporter wandelt ein Hugging-Face-/PyTorch-Modell in ein ExecuTorch-Programm um. Rezepte wählen die Zielabstraktion, beispielsweise [XNNPACK](https://github.com/huggingface/optimum-executorch/blob/dc779b7fb1f2185d7c67f5f152e99b2ed8a0e315/optimum/exporters/executorch/recipes/xnnpack.py) oder [Core ML](https://github.com/huggingface/optimum-executorch/blob/dc779b7fb1f2185d7c67f5f152e99b2ed8a0e315/optimum/exporters/executorch/recipes/coreml.py). Der [Exportpfad](https://github.com/huggingface/optimum-executorch/blob/dc779b7fb1f2185d7c67f5f152e99b2ed8a0e315/optimum/exporters/executorch/convert.py#L73-L90) schreibt je nach Rezept benannte `.pte`-Programme. Export auf dem Entwicklungsrechner und Ausführung durch den [ExecuTorch-Runner auf dem Ziel](https://huggingface.co/docs/transformers/en/community_integrations/executorch) sind verschiedene Schritte. `.pte` ist weder ONNX noch ein GGUF-Modell für Ollama; es ist ein eigenes Deployment für eine passende Runtime.

**Lehrreicher Quellcodebefund:** Das [v0.1.0-XNNPACK-Rezept](https://github.com/huggingface/optimum-executorch/blob/7ae7993e4048b33cbd911f64cfd7eb53dd4d66ea/optimum/exporters/executorch/recipes/xnnpack.py) meldet bereits, welche Operatoren an das Backend übergeben werden. Im [neueren Entwicklungsstand](https://github.com/huggingface/optimum-executorch/blob/dc779b7fb1f2185d7c67f5f152e99b2ed8a0e315/optimum/exporters/executorch/recipes/xnnpack.py#L46-L67) prüft der Exporter zusätzlich, ob der installierte Partitioner BF16 tatsächlich berücksichtigt, statt nur auf Versionsstrings oder akzeptierte Flags zu vertrauen. Bei fehlender Unterstützung gibt es im [konkreten Codepfad](https://github.com/huggingface/optimum-executorch/blob/dc779b7fb1f2185d7c67f5f152e99b2ed8a0e315/optimum/exporters/executorch/recipes/xnnpack.py#L110-L142) eine Warnung zum portablen Fallback bzw. einen Abbruch, wenn affine quantisierte Operatoren dafür keinen portablen Kernel haben. Nicht auf den alten Release oder andere Backends verallgemeinern.

**Abnahmevorschlag:** Modell-/Tokenizer-Revision, Rezept, Exporter-/Runtime-Version und Hash des Programms festhalten. Pro Zielplattform getrennt prüfen: (1) Programm lädt, (2) feste Eingabe liefert den erwarteten Output, (3) vorgesehene Operatoren laufen nachweislich im Zielbackend statt im Fallback, (4) reale Latenz und Spitzenspeicher mit einem repräsentativen Kontext bleiben im Budget. Numerische Toleranz bzw. erwartete Tokenfolge je Aufgabe vorab definieren. Keine erfolgreichen GPU-, Accelerator- oder Laufzeittests behaupten, wenn nur das Artefakt geschrieben wurde. Hub-Revision bewusst pinnen; [`trust_remote_code`](https://github.com/huggingface/optimum-executorch/blob/dc779b7fb1f2185d7c67f5f152e99b2ed8a0e315/optimum/exporters/executorch/__main__.py#L40-L90) ausgeschaltet lassen, solange fremder Modellcode nicht ausdrücklich geprüft und nötig ist.

**Einordnung:** Interessant für eine Anwendung, die ein bestimmtes Modell direkt auf einem Endgerät mitliefert. Für eine .NET-App mit vorhandenem lokalem Inferenzdienst würde ich beim HTTP-Adapter bleiben. ExecuTorch erst prüfen, wenn Offline-Einbettung, Modell/Backend und eine wartbare native Integrationsgrenze konkret benötigt werden. Quellcode gelesen, kein Modell exportiert oder ausgeführt.

[Vertiefung: Reproduktion und Fixnachweis über zwei CI-Stände](ci-reproduktion-und-fixnachweis.md).

[Zurück zum Grundlagenartikel](deployment-nachweis.md).
