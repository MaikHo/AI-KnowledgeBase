---
title: "Hugging Face Datasets: Datenrevision, Cache und Streaming-Replay"
kind: guide
updated: 2026-12-09
tags: [datasets, ml, reproducibility, streaming]
description: "Warum ein Cache-Fingerprint und ein Streaming-Checkpoint keine unveränderte Folge von Beispielen garantieren."
---

# Hugging Face Datasets: Datenrevision, Cache und Streaming-Replay

Die Python-Bibliothek **Datasets** lädt, transformiert und streamt Trainings- und Evaluationsdaten. Sie ist nicht der [Dataset Viewer](datensatzvorschau-und-vollstaendigkeit.md): Der Viewer zeigt oder filtert einen Ausschnitt; die Bibliothek ist ein Baustein der Datenpipeline.

**Quellenstand: 09.12.2026.** [Release 5.2.0](https://github.com/huggingface/datasets/releases/tag/5.2.0) vom 09.11.2026, Code-Revision `e45c5b38100d`; [Apache-2.0 für die Bibliothek](https://github.com/huggingface/datasets/blob/e45c5b38100d0a39f7d29e31431075051b97485b/LICENSE). Rechte, Zweckbindung und Weitergabe je Datensatz separat prüfen.

## Drei getrennte Verträge

| Frage | Befund aus dem Release-Quellcode |
| --- | --- |
| Welche Eingabe wurde geladen? | [`load_dataset`](https://github.com/huggingface/datasets/blob/e45c5b38100d0a39f7d29e31431075051b97485b/src/datasets/load.py#L1446-L1475) nimmt unter anderem Konfiguration, Split, Dateiauswahl, Revision und Streaming-Modus entgegen. Hub-Revision bewusst auf einen Commit pinnen; bei zusätzlichen lokalen oder externen Dateien auch deren konkrete Inhalte und Reihenfolge im Manifest festhalten. Beides entscheidet über die tatsächliche Eingabe, nicht der Dataset-Name allein. |
| Kann ein Transformationsresultat aus dem Cache kommen? | [`update_fingerprint`](https://github.com/huggingface/datasets/blob/e45c5b38100d0a39f7d29e31431075051b97485b/src/datasets/fingerprint.py#L235-L299) kombiniert vorhandenen Fingerprint, Transform und Argumente. Scheitert das Hashen, erzeugt der Code einen Zufallswert; Wiederverwendung ist dann nicht verlässlich. Schon der Ausgangsfingerprint verarbeitet bei Cache-Dateien auch Änderungszeiten. Er ist ein Cache-Hinweis, keine unabhängige Prüfsumme über einen freigegebenen Datensatz und keine Zusicherung deterministischer Transformationen. |
| Kommen nach Neustart dieselben nächsten Beispiele? | [Streaming-Shuffle](https://github.com/huggingface/datasets/blob/e45c5b38100d0a39f7d29e31431075051b97485b/src/datasets/iterable_dataset.py#L3961-L3995) arbeitet mit Shard-Reihenfolge und begrenztem Puffer, nicht automatisch mit einer globalen Permutation. [`state_dict()`](https://github.com/huggingface/datasets/blob/e45c5b38100d0a39f7d29e31431075051b97485b/src/datasets/iterable_dataset.py#L2747-L2760) nennt zwei Einschränkungen: Shuffle-Pufferinhalte gehen beim Wiederaufnehmen verloren und werden neu gefüllt; `with_format("arrow")` zusammen mit batched `map()` kann einen Batch überspringen. Der [Puffer-Code](https://github.com/huggingface/datasets/blob/e45c5b38100d0a39f7d29e31431075051b97485b/src/datasets/iterable_dataset.py#L2034-L2057) warnt beim Laden eines fortgeschrittenen Zustands ohne Pufferinhalt. Der gleiche Seed behebt diese Zustandslücke nicht. |

## Für .NET und eigene Evaluationspipelines

**Für eine Abnahme, bei der dieselben Beispiele zählen:** Quellenrevision und konkreten Split pinnen. Aufbereitete Eingabe oder stabile Beispiel-IDs mitsamt Reihenfolge als versioniertes Artefakt festhalten. Format kann Parquet oder JSONL sein; Programm- und Datenvertrag sind getrennt. Hash pro Eingabedatei bzw. Manifest/Output, Transformation und Toolversion, Seed und tatsächlich geordnete Beispiel-IDs erfassen. Referenzdaten nach einem Fehler nicht aus einer veränderten Streaming-Reihenfolge stillschweigend neu definieren.

**Für große Trainingsströme:** Streaming und näherungsweise Durchmischung sind sinnvolle Optionen, wenn exakt dieselbe Reihenfolge nach Ausfall kein Muss ist. Dort Worker-/Shard-Zuschnitt, Seed/Epoche und Wiederanlaufregeln dokumentieren. Falls exaktes Replay erforderlich ist, anwendungsseitig ein materialisiertes bzw. deterministisch adressierbares Fenster bevorzugen. Eingelesen und erfolgreich ausgewertet getrennt quittieren; ein Iterator-Checkpoint sagt nichts über eine außerhalb des Iterators verbuchte Auswertung.

## Kleines Prüforakel, nicht ausgeführt

1. Einen synthetischen Datensatz mit stabilen IDs und mehreren Shards zweimal verarbeiten. Pro Lauf die geordneten IDs und die Hashes des kanonisch exportierten Inhalts vergleichen; ein passender Cache-Fingerprint allein zählt nicht.
2. Nach einer festen Anzahl Beispiele anhalten und den Zustand in einer neuen Instanz laden. Verbleibende IDs gegen den unterbrechungsfreien Referenzlauf prüfen. Ohne Shuffle sowie mit aktivem Shuffle-Puffer getrennt auswerten. Arrow plus batched Map als eigenen Fall prüfen und keine exakte Fortsetzung voraussetzen.
3. Eine Eingabedatei oder Konfiguration bewusst ändern. Das Manifest muss eine neue Eingabebasis erkennen. Ein Split- oder Rechtewechsel darf nicht auf denselben Evidenzstand abgebildet werden.

**Prüfumfang:** Dokumentation und Quellcode des Tags geprüft; kein Dataset heruntergeladen, Bibliothek nicht installiert und keine Wiederanlaufprobe ausgeführt.
