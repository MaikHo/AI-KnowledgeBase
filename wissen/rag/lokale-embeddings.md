---
title: "Lokale Embeddings mit Ollama und LM Studio wechseln"
kind: guide
updated: 2026-12-04
tags: [rag, embeddings, ollama, lm-studio, postgresql, pgvector]
---

# Lokale Embeddings mit Ollama und LM Studio wechseln

## Fakten

Ollama dokumentiert `POST /api/embed` mit einem Text oder einer Liste als Eingabe. LM Studio dokumentiert den OpenAI-kompatiblen Endpunkt `POST /v1/embeddings`. pgvector unterstützt exakte Vektorsuche und approximative HNSW- und IVFFlat-Indizes. Ein gleiches API-Format oder eine gleiche Dimension garantiert keinen gemeinsamen Embedding-Raum.

## Einordnung

Implementiere eine kleine Provider-Grenze. Speichere pro Index eine feste Kombination aus Modell-ID und Revision, Dimension, Distanzmetrik und Version der Chunking-Strategie. Indexiere Dokumente und Suchanfragen konsistent. Ein neues Embedding-Modell kommt in einen separaten Index; erst nach Vergleich der Treffer umschalten. Anwendungsseitig jede gelieferte Vektordimension prüfen. API-, Runtime-, Modell- und Datenlizenzen getrennt bewerten.

Ein Retrieval-Index ist kein vollständiges Agentengedächtnis: Für langlebige Entscheidungen sind Herkunft, Gültigkeit und Änderungen wichtiger als Ähnlichkeit allein. Ableitungen bei einer gelöschten oder korrigierten Quelle gezielt entfernen bzw. neu berechnen.

## Praxischeck

1. Zehn öffentliche Markdown-Dateien an Überschriften aufteilen; Dateipfad, Abschnitt und Commit-SHA mitführen.
2. Zwanzig Fragen mit erwarteten Quellenabschnitten erfassen, darunter Fragen ohne Antwort im Korpus.
3. Mit exakter Suche beginnen. `Recall@5` für Fragen mit erwarteter Quelle und Fehlantworten bei den übrigen Fragen getrennt messen; danach erst prüfen, ob ein ANN-Index nötig ist.
4. Bei Wechsel des Modells dieselben Fragen erneut laufen lassen. Keine inhaltliche Gleichwertigkeit aus der technischen API-Kompatibilität ableiten.

## Gefilterte Suche: Zugriff und Recall getrennt messen

Das [Handbuchlabor](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/vector_search.py) filtert vor der exakten Suche. Bei [pgvector mit ANN](https://github.com/pgvector/pgvector#filtering) kann ein restriktiver Filter nach dem Indexscan dazu führen, dass weniger als k zulässige Kandidaten übrig bleiben. Iterative Scans können zusätzliche Kandidaten sammeln. Sie sind kein Ersatz für Zugriffskontrolle: Die Datenbankabfrage muss die zulässigen Dokumente begrenzen, bevor Ergebnisse an einen Reranker oder ein Modell gehen. Als Baseline exakte Suche derselben zulässigen Teilmenge verwenden, nicht globale Nachbarn. Miss Recall, p95 und zu kurze Trefferlisten; **unzulässige Treffer sind ein separates Fail-Kriterium**. Details im [Quellenreview](../agentic/handbuch-quellenreview.md#stichprobe-2-exakte-acl-suche-ist-keine-garantie-für-ann-recall).

## Quellen

- [Ollama: Generate embeddings](https://docs.ollama.com/api/embed)
- [LM Studio: Embeddings](https://lmstudio.ai/docs/developer/openai-compat/embeddings)
- [pgvector: Indexing und Lizenzhinweise](https://github.com/pgvector/pgvector#indexing)
