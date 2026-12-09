---
title: "Datensatzvorschau ist keine vollständige Auswertung"
kind: guide
updated: 2026-12-09
tags: [datasets, parquet, dotnet, data-quality]
description: "Was der Hugging Face Dataset Viewer über Revisionen, Abdeckung und Speicherbudgets lehrt."
---

# Datensatzvorschau ist keine vollständige Auswertung

Ein Viewer soll auch bei großen Tabellen schnell einige Zeilen zeigen. Ein Analysewerkzeug muss zusätzlich begründen können, welche Grundgesamtheit es ausgewertet hat.

## Was der Quellcode zeigt

**Quellenstand: 09.12.2026.** [Geprüfter Backend-Commit `2f3d677ff808`](https://github.com/huggingface/dataset-viewer/tree/2f3d677ff808e0ef4aefd787a568a1edb2f94d1f); [Apache-2.0 für den Backend-Code](https://github.com/huggingface/dataset-viewer/blob/2f3d677ff808e0ef4aefd787a568a1edb2f94d1f/LICENSE). Datensatzrechte und Anbieterbedingungen separat prüfen. Der Commit belegt nicht den gerade produktiv eingesetzten Stand des gehosteten Dienstes.

- **Vorschau vorberechnen.** Der [Serveraufbau](https://huggingface.co/docs/dataset-viewer/server) trennt Hintergrundverarbeitung und API: `/first-rows` kann vorbereitete Antworten aus dem Cache liefern. Die [Vorschau-Implementierung](https://github.com/huggingface/dataset-viewer/blob/2f3d677ff808e0ef4aefd787a568a1edb2f94d1f/services/worker/src/worker/job_runners/split/first_rows.py#L64-L75) kennt ein Antwortgrößenlimit mit Textkürzung. Schnell heißt also weder vollständig noch aktuell.
- **Seitengröße ist kein Speicherbudget.** [`/rows`](https://github.com/huggingface/dataset-viewer/blob/2f3d677ff808e0ef4aefd787a568a1edb2f94d1f/services/rows/src/rows/routes/rows.py#L139-L179) prüft den Zugriff vor dem Lesen, holt einen Zeilengruppenindex für Datensatz, Konfiguration und Split, schätzt die gelesenen Bytes und hält dafür ein Arrow-Budget. Nach dem Lesen berücksichtigt der Code auch die tatsächliche Tabellengröße. Wenige Zeilen können viel I/O oder Speicher verursachen, wenn dafür große Parquet-Row-Groups gelesen oder breite Zellen verarbeitet werden.
- **Teilmaterialisierung ist ein eigener Zustand.** Die [Parquet-Dokumentation](https://github.com/huggingface/dataset-viewer/blob/2f3d677ff808e0ef4aefd787a568a1edb2f94d1f/docs/source/parquet.md#L200-L215) beschreibt partielle Exporte. Die [Filter-API](https://huggingface.co/docs/dataset-viewer/filter) kennzeichnet einen Filter auf unvollständig indexiertem Material mit `partial: true`. Das ist etwas anderes als eine normale Seitenlänge oder gekürzte Zellen. Ein Treffer ist belegbar; „keine Treffer im gesamten Datensatz“ ist aus einem Teilindex nicht ableitbar.
- **Revision am Ergebnis sichtbar machen.** Der [Cache](https://github.com/huggingface/dataset-viewer/blob/2f3d677ff808e0ef4aefd787a568a1edb2f94d1f/libs/libcommon/src/libcommon/simple_cache.py#L143-L168) führt die Dataset-Git-Revision der Antwort; der [Response-Builder](https://github.com/huggingface/dataset-viewer/blob/2f3d677ff808e0ef4aefd787a568a1edb2f94d1f/libs/libapi/src/libapi/utils.py#L60-L90) setzt bei vorhandener Revision `X-Revision`. Dieser Header beschreibt den gelieferten Stand. Daraus folgt nicht, dass die Anfrage beliebig alte Revisionen pinnen kann oder sämtliche Zeilen einer Quelle ausgewertet wurden.

## Übertragbare Architektur für .NET

Ein `PreviewResult` trägt `SourceRevision`, abgefragten Abschnitt oder Filter, `Coverage` (`Complete`, `Partial`, `Unknown`) und gekürzte Spalten. Technische Grenzen für Scan-Bytes, Laufzeit und tatsächlich materialisierte Daten von der Seitengröße trennen. Ein Zeilenoffset ist nur innerhalb derselben Revision und Sortierung wiederverwendbar. Bei einem Revisionssprung Paging gezielt neu starten, statt Seiten verschiedener Stände zu vermischen.

Berechtigungen bleiben eine eigene Entscheidung, auch bei warmem Cache. Im eigenen Dienst den aktuellen Zugriff vor Ausgabe prüfen; Cache-Key und gespeicherter Ableitungsstand dürfen niemals fehlende Rechte ersetzen. Für einen Agenten kann der Ergebnisvertrag klar unterscheiden: „0 Treffer in vollständiger geprüfter Teilmenge“, „0 Treffer im indexierten Ausschnitt“ und „Umfang unbekannt“. Keine Häufigkeiten, Vollständigkeitsbehauptungen oder Eignung von Trainingsdaten aus einer Vorschau allein ableiten. Siehe auch [reproduzierbare Bewertung eigener Trainingsdaten](mlnet-klassifikation.md).

## Abnahme vor einer Übernahme

| Synthetischer Fall | Erwartung |
| --- | --- |
| Gesuchter Wert liegt nur in der nicht indexierten Hälfte | Dem leeren Filterergebnis darf keine Aussage über den ganzen Datensatz folgen. |
| Wert ist vorhanden, aber die Vorschau kürzt seine Zelle | Kürzung sichtbar; fachlicher Vergleich nutzt den berechtigt geladenen Originalwert oder bleibt offen. |
| Zweite Seite kommt nach einem Revisionswechsel | Nicht still an die erste Seite anhängen; mit demselben Stand weiterarbeiten oder neu beginnen. |
| Wenige sehr breite Zeilen oder große Row Group | Scan- und Laufzeitlimit greifen unabhängig von der sichtbaren Zeilenzahl. |
| Warmer Cache nach Rechteentzug | Kein alter Wert und keine Zeilenmetadaten an den nicht mehr berechtigten Aufrufer. |

**Einordnung:** Das Muster lohnt sich für Datenexplorer und Agenten mit Tabellenvorschau. Dafür nicht die komplette Dataset-Viewer-Infrastruktur übernehmen. Dokumentation und Quellcode geprüft, keine gehostete API aufgerufen, keine Software installiert und kein Durchsatz gemessen.

[Weiterführend: Wie eine Datenpipeline Revision, Cache und Streaming-Replay trennt](datensatz-revision-und-streaming-replay.md).
