---
title: "Apple Knack: Kleine Modelle für Tagging und Reranking"
kind: guide
updated: 2026-12-13
tags: [rag, reranking, tagging, distillation, small-language-model]
---

# Apple Knack: Kleine Modelle für Tagging und Reranking

Knack beantwortet eine enge Frage: Kann ein kleines Modell vorhandene Optionen bewerten, statt frei zu antworten? Beispiele sind die Auswahl einer Dokumentkategorie, das Vergeben mehrerer Tags oder das Umsortieren bereits gefundener RAG-Textstellen. Der [Preprint v1 vom 9. Dezember 2026](https://arxiv.org/html/2612.14239v1) untersucht dafür ein angepasstes Qwen3.5-0.8B. Das ist kein Vergleich allgemeiner Chat- oder Coding-Agenten.

## Was das kleine Modell übernimmt

Beim Tagging speichert Knack Zwischenrepräsentationen der verfügbaren Optionen vorab. Für einen Text wählt es daraus 50 Kandidaten und bewertet sie gemeinsam in einem Modelldurchlauf. Ein größeres Teacher-Modell bewertet ausgewählte Beispiele im Hintergrund. Mit dessen Bewertungen aktualisiert Knack die trainierbaren Teile. Eine korrekte Option außerhalb der Kandidatenliste lässt sich in diesem Durchlauf nicht zurückholen. „Ohne menschliche Labels“ beschreibt das Training, nicht die Eignung zur Freigabe: Der Autor empfiehlt dafür einen unabhängig geprüften Referenzsatz. [Preprint, Abschnitte 2–3, Limitations und Anhang H](https://arxiv.org/html/2612.14239v1)

## Was die Messwerte tatsächlich vergleichen

| Aufgabe | Ergebnis im Preprint | Grenze |
| --- | --- | --- |
| 19 Datensätze für Klassifikation und Tagging | Score 0,675 gegenüber 0,664 für den separat ausgeführten 27B-Teacher. 196 Dokumente/s/GPU bei Knack, rund 18-mal dessen Durchsatz und rund 69-mal der von GLM-5.3-Flash. | Der Gesamtscore fasst verschiedene Aufgabenmetriken zusammen. Keine Aussage über freie Antworten, Tool Calls oder eine konkrete lokale GPU. |
| 14 Reranking-Splits | nDCG@10: 0,572 gegenüber 0,589 bei BM25-Vorsuche, 0,616 gegenüber 0,650 bei hybrider Vorsuche. Vergleich mit Qwen3-Reranker-8B, bei 9,1-fachem berichteten Durchsatz. | Das kleine Modell war schneller, lag aber bei beiden Suchvarianten in der Ranking-Qualität darunter. Hier war Qwen3-Reranker-4B der Teacher, nicht das 27B-Modell. |

Quelle: [Preprint, Abschnitte 4–6 und Anhang A](https://arxiv.org/html/2612.14239v1). Die Arbeit berichtet auch klare Nachteile bei Wissensfragen und mehrstufiger Logik. Der schnelle Ausführungspfad enthält nicht die gesamte Arbeit fürs Nachtrainieren. Anhang H beschreibt getrennte GPU-Worker für das Training; auf einer gemeinsam genutzten GPU wäre zusätzlich zu prüfen, wie sich Teacher und Training auf Wartezeiten auswirken.

### Durchsatz, Antwortzeit und Speicher getrennt lesen

Im Reranking-Vergleich mit dem 8B-Modell nennt Abschnitt 5 rund **19× für den GPU-Teil** und **9,1× für den gesamten gemessenen Suchpfad**. Das sind Durchsatzvergleiche. Abschnitt 6.3 nennt zusätzlich eine andere Messgröße: Für die BM25-Variante auf H100 bei Batchgröße 1 lag der Median bei 377 ms für den gemessenen Pfad und bei 64 ms im Modell. Keiner dieser Werte ist die Wartezeit einer Chat-Anfrage auf einem gemeinsam genutzten Rechner.

Für ein größeres Korpus fällt außerdem Speicher außerhalb der GPU an. Beim Reranking auf MS MARCO berichtet die Arbeit gut 2 TB Host-Speicher für die Passage-Bank und 45 GB für deren Suchschlüssel. Das ist ein Befund zu diesem Korpus und Aufbau, keine generelle Mindestanforderung. Die Kostenschätzung mit Teacher und Nachtraining vergleicht andere Baselines und darf nicht aus dem Durchsatzfaktor extrapoliert werden. [Preprint, Abschnitte 5 und 6.3, Anhang A](https://arxiv.org/html/2612.14239v1)

### Beim Tagging: Vorauswahl und Bewertung getrennt vergleichen

Die Werte 0,675 und 0,664 aus Tabelle 1 vergleichen komplette Systeme. Knack bewertet seine gelernten 50 Kandidaten, der separat ausgeführte 27B-Vergleich dagegen eine lexikalisch-dichte Vorauswahl. Daraus geht nicht hervor, welcher Ranker bei derselben Liste besser ist. Der Preprint prüft diese andere Frage separat: In Anhang C bewerten die verglichenen Modelle dieselbe von Knack gelieferte Kandidatenliste. Für eine eigene Auswertung heißt das: einmal mit eingefrorener Kandidatenliste vergleichen und einmal den gesamten Suchpfad messen. [Preprint v1, § 2, § 4.1 und Anhang C](https://arxiv.org/html/2612.14239v1); Quellenprüfung 13.12.2026.

## Empfehlung für lokale Systeme

Erst einen **festen Reranker ohne laufendes Training** gegen die bisherige Suchreihenfolge prüfen. Ein verfügbarer Vergleichskandidat ist [Qwen3-Reranker-0.6B](https://huggingface.co/Qwen/Qwen3-Reranker-0.6B); das ist ein eigenständiges Modell, nicht Knack. Fälle mit Ergebnis und ohne passende Quelle getrennt auswerten. Kandidaten-Recall vor dem Reranking und nDCG@10 danach erfassen. Dazu p95-Wartezeit, Durchsatz und VRAM unter paralleler Chatlast messen. Zugriffsfilter gelten schon vor der Kandidatenauswahl; der Ranker erteilt keine Berechtigungen. Die ursprüngliche Reihenfolge kann als Rückfall dienen.

Der Preprint kündigt Open Source an. Eine veröffentlichte, versionierte Knack-Implementierung mit Lizenz und eine Integration in Ollama wurden bei dieser Quellenprüfung nicht bestätigt. Kein eigener Modelltest, keine Installation, keine Kapazitätszusage. Eine Umsetzung ist nicht Teil dieses Befunds.

Weiterlesen: [Lokale Embeddings und gefilterte Suche](lokale-embeddings.md) · [Kleine Modelle beim Tool Calling](../agentic/tool-calling-kleine-modelle.md)

## Quellen

- [Apple Machine Learning Research: Knack, Dezember 2026](https://machinelearning.apple.com/research/knack-sample-efficient-learning)
- [Khalid Shaikh: Knack, arXiv:2612.14239v1, 09.12.2026](https://arxiv.org/html/2612.14239v1)
- [Qwen: Modellkarte Qwen3-Reranker-0.6B](https://huggingface.co/Qwen/Qwen3-Reranker-0.6B)
