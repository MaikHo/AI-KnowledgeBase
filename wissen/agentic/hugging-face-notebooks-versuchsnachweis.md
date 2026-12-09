---
title: "Hugging Face Notebooks: Vom Lehrbeispiel zum reproduzierbaren Versuch"
kind: guide
updated: 2026-12-09
tags: [hugging-face, notebooks, evaluation, reproducibility]
---

# Hugging Face Notebooks: Vom Lehrbeispiel zum reproduzierbaren Versuch

Die [Notebook-Sammlung](https://github.com/huggingface/notebooks/blob/6c36adbeccebd8a7bb9837384b81d35e0639aea8/README.md) ist eine gute Fundstelle für kleine Versuchsaufbauten, aber kein gemeinsamer Satz geprüfter, heute lauffähiger Referenzumgebungen. Anders als beim [Cookbook-Quellenreview](../rag/hugging-face-cookbook-rag-evaluation.md) geht es hier darum, **welche Zellen als Methode übertragbar sind und welchen Nachweis ein daraus abgeleiteter Versuch liefern muss**.

**Geprüfter Stand:** Commit `6c36adbeccebd8a7bb9837384b81d35e0639aea8` vom 03.12.2026, Quellenprüfung am 09.12.2026. Das Repository hat eine [Apache-2.0-Lizenzdatei](https://github.com/huggingface/notebooks/blob/6c36adbeccebd8a7bb9837384b81d35e0639aea8/LICENSE). Das ist keine pauschale Lizenz für verwendete Gewichte, Datensätze, externe Bilder oder Dienste.

## Vier Stichproben auf Zellebene

| Notebook | Befund aus den Zellen | Was sich übernehmen lässt |
| --- | --- | --- |
| [smolagents: RAG](https://github.com/huggingface/notebooks/blob/6c36adbeccebd8a7bb9837384b81d35e0639aea8/smolagents_doc/en/rag.ipynb) | Zelle 23 nennt semantische Suche, nutzt aber `BM25Retriever` ohne Embedding-Suche. Sie gibt Text mit temporären Listennummern aus, ohne die zuvor gebildeten Metadaten als Herkunft mitzuliefern. Das Beispiel lädt Daten ohne Revisions-Pin; Zelle 27 legt kein explizites Modell fest. | BM25 als lexikalische Baseline. Jeden Treffer mit stabiler Dokument-ID, Pfad, Revision und Fundstelle ausgeben. Recall@k mit bekannten Fundstellen messen und ein Embedding-Verfahren nur bei eigenem Mehrwert ergänzen. |
| [smolagents: Inspect Runs](https://github.com/huggingface/notebooks/blob/6c36adbeccebd8a7bb9837384b81d35e0639aea8/smolagents_doc/en/inspect_runs.ipynb) | Verschiedene Instrumentierungswege für verschachtelte Agenten. Der Langfuse-Zweig trägt in Zelle 22 explizit einen Cloud-Endpunkt ein; Zellen 10/14/29 nutzen Web-Tools und Inferenz. Die Platzhalter sind keine echten Zugangsdaten. | Korrelation zwischen Hauptagent, delegierter Arbeit und Tool-Lauf. Für einen lokalen Versuch zuerst Stub-Tools und einen lokalen Collector mit Nutzlasten aus; den Cloud-Zweig nicht unverändert übernehmen. Die [smolagents-Dokumentation](https://huggingface.co/docs/smolagents/en/tutorials/inspect_runs) beschreibt die Instrumentierung. |
| [Diffusers: Evaluation](https://github.com/huggingface/notebooks/blob/6c36adbeccebd8a7bb9837384b81d35e0639aea8/diffusers/evaluation.ipynb) | Feste Prompts und teilweise Seed 0. Für den Vergleich in Zellen 17 und 19 wird bei v1.4 explizit ein Generator übergeben, bei v1.5 nicht; es fehlt also eine symmetrische, pro Modellaufruf dokumentierte Initialisierung. Dazu kommen ungebundene Checkpoint-IDs und CUDA als fest gewähltes Gerät. | Dieselben Fälle, vorab definierte Seeds jeweils neu initialisieren, Raster mit Ergebnissen **pro Fall** erzeugen. CLIP-Score als Proxy für Text-Bild-Übereinstimmung behandeln, nicht als alleinige Qualitätsabnahme. |
| [Transformers: Text Classification](https://github.com/huggingface/notebooks/blob/6c36adbeccebd8a7bb9837384b81d35e0639aea8/examples/text_classification.ipynb) | Zellen 17/19 erwarten `datasets.load_metric`. [Datasets 3.0.0](https://github.com/huggingface/datasets/releases/tag/3.0.0) entfernte diese API; Zelle 4 verlangt außerdem einen Hub-Login. | Tokenisierung, Trainings-/Validierungstrennung und Metrik als Struktur übernehmen. Für einen neuen Versuch `evaluate.load` bzw. einen lokalen, versionierten Metrik-Adapter nutzen. Kein Login oder Publizieren für eine rein lokale Abnahme. [Evaluate-Schnellstart](https://huggingface.co/docs/evaluate/en/a_quick_tour). |

Die Zellnummern zählen alle Notebook-Zellen ab 1, einschließlich Markdown. Das sind gezielte Stichproben, keine Aussage über jedes Notebook im Repository.

## So wird daraus ein belastbarer Versuch

1. **Eine Hypothese und eine Referenz festlegen.** Beispiel: Erhöht ein dichtes Retrieval beim gleichen Dokumentbestand den Recall@5 gegenüber reinem BM25? Erwartete Fundstellen vor dem Versuch festschreiben, einige Fälle ohne passende Quelle einbauen und Retrieval-Qualität getrennt von der generierten Antwort prüfen.
2. **Manifest ablegen.** Repository-Commit und Notebook-Pfad, Paket-Lock, Python-Version, Dataset- und Modellrevision, Hash lokaler Eingaben, Split/Fall-IDs, Metrikrevision, Seed bzw. Seeds, Backend und relevante Hardware festhalten. Ein Seed ersetzt weder eine Versionsbindung noch eine Messung; [PyTorch dokumentiert Grenzen über Releases, Plattformen und CPU/GPU](https://docs.pytorch.org/docs/stable/notes/randomness.html).
3. **Nach Sichtprüfung frisch ausführen.** Fremde Zellen sind Code. Installation und Download aus der Messung trennen; für die Ausführung einen frischen, isolierten Kernel ohne Zugangsdaten und ohne nicht benötigte Netzfreigaben verwenden. [Jupyter nbconvert](https://nbconvert.readthedocs.io/en/stable/execute_api.html) kann Ausgaben neu erzeugen. Ein Fehler oder Timeout muss die Abnahme scheitern lassen; erlaubte Fehler sind bewusst begründete Testfälle, kein globaler Schalter.
4. **Das Ergebnis außerhalb des Notebooks abnehmen.** Maschinenlesbare Fallliste, Ergebnisse und einen harten Test für fehlende oder falsche Nachweise speichern. Bei .NET/RAG bleibt der Test des Retrieval-Adapters oder des Agenten im .NET-Testprojekt. Das Notebook kann Ergebnisse anschauen und erklären, ohne das einzige ausführbare Artefakt zu sein.

## Tatsächlich geprüft

Die vier fixierten `.ipynb`-Dateien als JSON gelesen und die Code-Zellen gezählt: **6 / 9 / 25 / 35**, zusammen **75**. Keine hat einen gesetzten `execution_count` oder gespeicherte Ausgabe. Das belegt nur, dass diese Git-Revision keine Zell-Laufnachweise enthält. Die [Jupyter-Formatspezifikation](https://nbformat.readthedocs.io/en/latest/format_description.html#code-cells) definiert diese Felder; selbst vorhandene Werte wären kein Ersatz für einen frischen Lauf mit Manifest. Keine Notebook-Zelle ausgeführt, keine Modelle, Daten, externen Dienste oder GPU getestet. Der API-Bruch ist anhand der Release Notes belegt, nicht durch einen eigenen fehlgeschlagenen Trainingslauf.

**Empfehlung:** Für lokale Agenten zuerst die RAG-Zellen als Vorlage für eine kleine **BM25-Baseline mit Herkunftsankern** verwenden. Das ist sofort als messbarer Versuchsaufbau brauchbar. Das Trainingsnotebook dagegen nur als Lehrmaterial behandeln, nicht als Installationsrezept.

## Grundlagen und Quellen

- [Technisches Handbuch 11.5: Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md): gleiche Aufgaben und Kontrollbedingungen, getrennte Abnahmedimensionen. Primärbelege stehen jeweils direkt an den Befunden.
- [Datensatzrevision und Streaming-Replay](../dotnet/datensatz-revision-und-streaming-replay.md), [RAG-Evaluation im Cookbook](../rag/hugging-face-cookbook-rag-evaluation.md), [Hugging-Face-Werkzeuglandkarte](../lokal/hugging-face-werkzeuglandkarte.md).
