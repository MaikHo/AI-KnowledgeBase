---
title: "Plato’s Key: Übertragbare Modellaktivierungen sind kein gemeinsames Gedächtnis"
kind: guide
updated: 2026-12-07
tags: [llm, interpretierbarkeit, aktivierungen, agentengedächtnis, rag]
---

# Plato’s Key: Übertragbare Modellaktivierungen sind kein gemeinsames Gedächtnis

**Befund:** In ausgewählten Basismodellen lässt sich der Abruf bekannter Fakten durch eine übersetzte interne Aktivierung eines anderen Modells verändern. Das ist stärkere Evidenz als der bloße Vergleich ähnlicher Vektoren, aber **kein Beweis für einen universellen Wissensraum aller Modelle**.

## Was das Forschungsteam geprüft hat

Frei zugängliche Primärquelle: [Cheng, Liu, Yau und Ré, *Plato’s Key*, Hazy Research, Stanford, 25.11.2026](https://hazyresearch.stanford.edu/blog/2026-11-25-platos-key). Der Bericht baut auf [Huh et al., *The Platonic Representation Hypothesis*, ICML 2024](https://proceedings.mlr.press/v235/huh24a.html) auf. Der ICML-Beitrag ist ein Positionspapier zur Hypothese; er ist nicht die Veröffentlichung des neueren Versuchs.

Die Forschenden nahmen einen Hidden State am letzten Token des Subjekts in einer ausgewählten Schicht. Sie zentrierten die Aktivierungen und passten zwischen Spender und Empfänger eine orthogonale Procrustes-Abbildung mit globaler Skalierung an. **Keine Modellgewichte wurden neu trainiert**, aber die Abbildung wurde aus weniger als 5.000 gepaarten bekannten Trainingsfakten bestimmt. Fakten wurden nach Subjekt in Trainings-, Validierungs- und Testteile getrennt; die Schichten wurden per Validierung ausgewählt. Anschließend ersetzten sie an genau dieser Position den Hidden State beim Empfänger. Dessen restliche Schichten erzeugten die Antwort. Beispiel: Ein Schlüssel für Frankreich lässt im manipulierten Abruf die Anfrage nach Deutschlands Hauptstadt mit Paris fortsetzen. Das demonstriert kausalen Einfluss auf die Ausgabe, nicht deren Wahrheit.

## Zahlen richtig lesen

Alle Angaben sind von den Autor:innen berichtete Ergebnisse, keine eigenen Messwerte. Versuchsrahmen: 12 Basismodelle aus acht Modellfamilien (1,5B–27B), 20 Modellpaare, Korpus mit 8.800 Fakten aus 16 Relationstypen. Die Kernvergleichsfälle wurden pro Modellpaar auf Fakten beschränkt, die **beide** Modelle vorher direkt abrufen konnten.

| Messung | Berichteter Wert | Bezug |
| --- | ---: | --- |
| Transfer zwischen zwei Modellen | 41 % Median | Anteil der Eingriffe, nach denen der Empfänger die Spenderantwort erzeugt. Kein allgemeiner Frage-Antwort-Score. |
| Austausch innerhalb desselben Modells | 55 % Median | Referenz, die auch ohne Modellwechsel nicht jeden Abruf verändert. |
| Abbildung über ein drittes Modell | 99 % Median | **Relativ** zur direkt angepassten Abbildung auf Fakten, die alle drei kennen; nicht 99 % absolute Trefferquote. |
| 256 Hauptkomponenten | 74 % Median | **Relativ** zum Transfer mit allen Dimensionen, kein Beweis, dass 256 Zahlen das gesamte Wissen speichern. |
| Abruf ausgewählter „dark memories“ | 18 % (267 von 1.463 Fällen) | Untermenge zuvor verfehlter Fakten, die der Empfänger nach mindestens einer alternativen Prüfung schon abrufen bzw. korrekt einordnen konnte. Kein Beleg für das Einpflanzen neuer Fakten. |

Ein wichtiger Gegenpunkt: Schichten nur nach geometrischer Nachbarschaftsähnlichkeit auszuwählen ergab auf dem Validierungsschnitt laut Autor:innen nur **4,5 % Median**. Ein Vektorvergleich ist nicht dasselbe wie funktionelle Austauschbarkeit.

## Was das für Agenten und RAG bedeutet

- **Forschungsrichtung, kein Betriebsbaustein:** Die Methode setzt Zugriff auf konkrete interne Schichten sowie die Möglichkeit voraus, Aktivierungen zu ersetzen. Ein gewöhnlicher Chat-/Embedding-Endpunkt reicht nicht. Post-Training, mehrstufiges Schlussfolgern und andere Modalitäten nennt der Bericht als offene Fragen. Am 07.12.2026 fand ich in der Primärveröffentlichung keinen Link zu einem begutachteten Paper, dem Versuchsdatensatz oder offiziellem Reproduktionscode für *Plato’s Key*.
- **Kein austauschbarer Vektorindex:** Der kontrollierte Transfer eines Schichtzustands ist kein Nachweis dafür, dass zwei Embedding-Modelle dieselben Dokumentvektoren oder Ähnlichkeitsschwellen nutzen können. Beim Wechsel weiterhin [neu indexieren und die Suchqualität prüfen](../rag/lokale-embeddings.md).
- **Kein Projektgedächtnis:** Versionierte Aufgaben, Entscheidungen, Belege und Rechte bleiben außerhalb des Modells. Ein versteckter Aktivierungszustand hat hier keinen überprüfbaren Quellenanker, keine explizite Aktualität und keine eigene Zugriffspolitik. Für nachvollziehbare Fakten zuerst [Retrieval und datierte Quellen](../rag/lokale-embeddings.md#praxisprobe-git-zitat-ist-nicht-automatisch-aktuell) prüfen. Eine spätere Replikation wäre Forschung an der Modellruntime, nicht Voraussetzung für RAG oder Orchestrierung.
