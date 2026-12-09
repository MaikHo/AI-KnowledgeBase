---
title: "Hugging Face Cookbook: Reranking, Eval-Cache und Belege getrennt prüfen"
kind: guide
updated: 2026-12-09
tags: [rag, hugging-face, evaluation]
---

# Hugging Face Cookbook: Reranking, Eval-Cache und Belege getrennt prüfen

**Quellenreview, 09.12.2026:** [Apache-2.0 am geprüften Cookbook-Stand](https://github.com/huggingface/cookbook/blob/b23df069425fe24cd9a38f8a86c5cb9e163917a0/LICENSE); Modelle, Datensätze und Bibliotheken separat prüfen. Die Notebooks wurden gelesen, nicht installiert oder ausgeführt.

- **Reranking isolieren.** [Advanced RAG](https://github.com/huggingface/cookbook/blob/b23df069425fe24cd9a38f8a86c5cb9e163917a0/notebooks/en/advanced_rag.ipynb) holt standardmäßig 30 Kandidaten und gibt nach optionalem Reranking höchstens fünf an den Reader. Bei der Übergabe wird auf reinen Text reduziert und die Quelle durch eine laufende Nummer im Prompt dargestellt. Für zitierfähige Dokumente stattdessen `(SourceId, Revision, Seite/Offset, Text)` durch Retrieval, Ranking und Antwort tragen. Nicht nur nach Text deduplizieren: Identischer Text kann aus Quellen mit unterschiedlichen Rechten oder Revisionen stammen.
- **Eval und Cache revisionsbinden.** [RAG Evaluation](https://github.com/huggingface/cookbook/blob/b23df069425fe24cd9a38f8a86c5cb9e163917a0/notebooks/en/rag_evaluation.ipynb) generiert Fragen synthetisch und filtert nach Belegbarkeit, Relevanz und Verständlichkeit. Der eigentliche Vergleich lädt später ein vorerzeugtes Dataset und variiert im gezeigten Loop bei festem Chunkwert und Embedding-Modell nur Reranking an/aus. Der lokale Indexname enthält Chunkgröße und Modellname, nicht die Korpusrevision. Ein wiederaufgenommener Antwortlauf überspringt vorhandene Fragen nach Fragetext, der Judge nach gespeichertem Score-Feld. Für wiederholbare Läufe Korpus- und Prüffallversion, Chunker/Tokenizer, Modell-/Promptrevision, Reranker und Bewertungsrubrik pinnen. Der gezeigte Judge sieht Frage, generierte und Referenzantwort, nicht die tatsächlich abgerufenen Belege. Sein Score ersetzt weder Recall@k noch eine Beleg- oder ACL-Prüfung.
- **Visuelle Suche als Testzweig, nicht als Pflicht.** Das [multimodale Notebook](https://github.com/huggingface/cookbook/blob/b23df069425fe24cd9a38f8a86c5cb9e163917a0/notebooks/en/multimodal_rag_using_document_retrieval_and_reranker_and_vlms.ipynb) demonstriert Bild-Retrieval mit ColQwen2, bildbasiertes Reranking und Antwort mit einem Vision-Modell. Die zusammengesetzte Funktion gibt Antworttext aus, keine gebundene Seitenreferenz. Für Scans, Diagramme und Tabellen gegen PDF-Text/OCR+FTS unter gleicher Kandidatenzahl und auf denselben Fixtures vergleichen.

**Eigene kleine Strukturprobe:** JavaScript, drei synthetische Belegmetadaten, keine Dokumente, Indexe oder Modellaufrufe. Zwei Scopes haben denselben Text; eine weitere Revision ändert den Grenzwert. Acht Strukturprüfungen erfolgreich: Text-Dedupe mit dem zuerst fremden Treffer verliert die erlaubte Quelle, zusammengesetzte Identität erhält alle drei, der kleine Revisionsfilter hält nur die vorgesehene Fassung, und Korpus-/Judge-Version bzw. Reranker-Wahl ändern den Eval-Schlüssel. Das zeigt nur die Konsequenz der Schlüsselfelder in dieser Fixture, keine produktive Zugriffskontrolle oder Ranking-/Antwortqualität.

**Praxisabnahme für .NET:** gleiche synthetische Fragen und Referenzseiten, dieselbe ACL/Korpusrevision und dieselbe Latenzmessung für FTS, Vektorsuche und Reranking. Vier Ergebnisse getrennt ausweisen: null unzulässige Treffer, Recall der Referenzseiten vor/nach Ranking, korrekte Zitate bzw. Belegverzicht sowie Antwortqualität. Visuelle oder externe Evaluatoren erst hinzufügen, wenn sie im Vergleich eine konkrete Lücke schließen. Keine Cookbook-Benchmarks auf eigene Dokumente oder lokale Modelle übertragen.

[Zurück zum Grundlagenartikel](lokale-embeddings.md).
