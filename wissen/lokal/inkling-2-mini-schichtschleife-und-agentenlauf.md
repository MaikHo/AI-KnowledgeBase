---
title: "Inkling 2 Mini: Schichtschleife, Textgenerierung und Agentenlauf"
kind: guide
updated: 2026-12-13
tags: [lokal, modelle, agentic, evals]
---

# Inkling 2 Mini: Schichtschleife, Textgenerierung und Agentenlauf

„Das Modell hängt in einer Schleife“ kann drei verschiedene Dinge meinen. Bei Inkling 2 Mini ist eines davon Absicht: Der Decoder verwendet einen Teil seiner Schichten mehrfach pro Token. Ob ein Coding-Agent bei einem Fehler immer wieder dieselbe Datei prüft, lässt sich daraus nicht ableiten.

## Drei Ebenen, drei verschiedene Prüfungen

| Ebene | Was sich wiederholt | Was man beobachten oder begrenzen kann |
| --- | --- | --- |
| **Schichten im Modell** | Der Decoder führt dieselben mittleren Schichten pro Token mehrfach aus. | Modellvariante und Runtime prüfen; Durchsatz und Speicher messen. Das ist keine zusätzliche Agentenrunde. |
| **Generierung einer Antwort** | Eine einzelne Anfrage erzeugt lange oder sich wiederholende Ausgaben. | Generierte Tokens und Dauer je Anfrage erfassen; Ausgabebudget und Zeitlimit setzen. |
| **Agentenlauf im Harness** | Das System stellt mehrere Modellanfragen und kann dieselbe Aktion mehrfach auslösen. | Modellaufrufe und Werkzeugversuche zählen; nach wiederholten Aktionen ohne belegbaren Fortschritt abbrechen oder eskalieren. |

Thinking Machines Lab berichtet in der [Modellkarte, „Limitations“](https://huggingface.co/thinkingmachines/Inkling-2-Mini) über wiederholtes Prüfen und lange Generierung, insbesondere beim Debuggen. [Christoph Kempkes](https://de.linkedin.com/posts/christoph-kempkes_sovereignai-lokaleki-llm-activity-7530891766263218176-sS1T) beschreibt einen ähnlichen lokalen Einzelfall und lässt die Ursache ausdrücklich offen. Beide Berichte sind Beobachtungen, kein kontrollierter Nachweis dafür, dass die Schichtwiederholung das Verhalten verursacht. Der [OpenCode-Langlauf](../agentic/opencode-autonomer-langlauf.md) behandelt dagegen den Arbeitszyklus des Harnesses.

## Was 24 Schichten, 48 Anwendungen und die Parameterzahlen bedeuten

Laut [Modellkarte, „Architecture“ und „Parameters“](https://huggingface.co/thinkingmachines/Inkling-2-Mini) hat der Decoder 24 Schichten. Sechs laufen einmal, die mittleren zwölf dreimal mit denselben Gewichten, die letzten sechs wieder einmal: 6 + 3 × 12 + 6 = **48 Schichtanwendungen pro Token**, aber weiterhin nur **24 Schichten mit eigenen Gewichten**. In der nullbasierten Nummerierung der [Transformers-Dokumentation](https://huggingface.co/docs/transformers/model_doc/inkling2_loop) sind die Schleifenschichten 6 bis 17.

Die Modellkarte nennt **26,4 Mrd. Gewichte insgesamt**, **3,4 Mrd. aktive Parameter** ohne zusätzliche Durchläufe und **5,4 Mrd. effektive Gewichtsaktivierungen pro Token** einschließlich der beiden zusätzlichen Durchläufe. Die effektive Zahl zählt wiederverwendete Gewichte erneut und ist keine Download- oder VRAM-Angabe. Die Transformers-Implementierung hält für jeden Besuch der Schleifenschichten eigene Attention- und Faltungszustände im Cache. Gemeinsame Gewichte bedeuten also nicht automatisch gemeinsam genutzten Cache. Aus 48 vs. 24 lässt sich kein fester Faktor für Laufzeit oder VRAM ableiten.

## Lokale Pakete: Was die Anbieter tatsächlich nennen

| Quelle (geprüft 10.12.2026) | Dokumentiert | Nicht damit nachgewiesen |
| --- | --- | --- |
| [Ollama-Bibliothek](https://ollama.com/library/inkling-2-mini) | Varianten um 19–20 GB Downloadgröße; Text/Bild und 1 Mio. Tokens Kontext als Katalogangaben. Verschiedene Tags enthalten unterschiedliche Formate, darunter MLX. | Speicherbedarf einschließlich Cache, erreichbare Kontextgröße oder Werkzeugzuverlässigkeit auf einem konkreten Gerät. |
| [LM-Studio-Modellkatalog](https://lmstudio.ai/models/thinkingmachines/inkling-2-mini) | Modelleinstieg für Text/Bild und dokumentiertes Kontextlimit von 1 Mio. Tokens. | Gleichwertigkeit mit einem Ollama-Tag, Mindesthardware, Parallelbetrieb oder Tempo. |

Für die Entscheidung interessieren **Gewichte, Cache, Arbeitsspeicher bzw. VRAM und Parallelität getrennt**. Ein Downloadmaß sagt weder, was vollständig in den Gerätespeicher passt, noch wie viele Anfragen bei einem bestimmten Kontext gleichzeitig bearbeitet werden können. Ein technisch akzeptierter Tool Call ist noch kein fachlich richtiger Werkzeugaufruf.

## RTX PRO 6000: Einzel-Decode und Gesamtdurchsatz nicht mit 5090 gleichsetzen

[Niels Rogge, Hugging Face](https://huggingface.co/blog/inkling-2-mini-inference-hillclimb), geprüft 13.12.2026: 46 gültige Läufe auf einer einzelnen RTX PRO 6000 mit 96 GB. Der Bericht nennt 136 → 190,6 Tokens/s beim Einzel-Decode und ungefähr 570 → 716 Tokens/s als **Summe** bei acht gleichzeitigen Anfragen. Es änderten sich unter anderem die Runtime (vLLM Nightly statt der SGLang-Baseline) und spekulative Generierung mit DSpark. Das ist kein 5090-, Ollama- oder Mac-Benchmark und keine Aussage über die Wartezeit eines zweiten Nutzers bei großem Kontext. Der [GGUF-Build von ggml-org](https://huggingface.co/ggml-org/Inkling-2-Mini-GGUF) nennt 17,6 GB für die NVFP4-Dateivariante; Dateigröße ist kein gemessener VRAM-Bedarf. Erst konkretes Backend, Kontext und Parallelität prüfen. Kein eigener Modelllauf.

## Späterer Vergleich mit Qwen: gleicher Prüfvertrag

1. **Aufgaben einfrieren:** dieselben öffentlichen oder synthetischen Debugging-Aufgaben, identische Startdateien, Werkzeuge, Rechte und automatische Abnahme. Beispiel: Ein kleiner Parser liefert für einen Randfall den falschen Rückgabewert; Erfolg bedeutet, dass der vorgegebene gezielte Test und die übrigen Regressionstests bestehen. Keine echten Projekt- oder Firmendaten.
2. **Konfiguration festhalten:** Modelltag, Revision, Quantisierung und Backend-Version; gleiche Hardware und möglichst gleicher Harness und Runtime, sonst die Unterschiede gesondert ausweisen. Gleiche Anzahl unabhängiger Versuche und frischer Ausgangszustand je Lauf.
3. **Zwei Budgets vorab festlegen:** maximales Ausgabevolumen und Zeit je Anfrage; zusätzlich Obergrenzen für Modellaufrufe, Werkzeugversuche, Gesamttokens und Laufzeit pro Run. Dieselben Grenzen für beide Modelle. Wiederholte gleichartige Aktionen ohne neuen Datei- oder Testbefund getrennt markieren, statt jede Wiederholung als Fehler zu zählen.
4. **Spuren auswerten:** Anteil erfolgreich abgeschlossener Läufe, Ausgabelänge, Zahl valider und zurückgewiesener Tool Calls, Datei- und Testfortschritt sowie Abbruchgrund pro Versuch. Latenz, Spitzenspeicher und Durchsatz separat erfassen. Ein Abbruch begrenzt Aufwand; er ersetzt keine fachliche Abnahme.

Das ist ein Prüfplan, kein Benchmark. Es wurden weder Modell noch Runtime installiert, keine eigenen Modellläufe durchgeführt und keine Hardware-Eignung oder Parallelität festgestellt. Für eine praktische Umsetzung der getrennten Grenzen siehe [Kontext- und Run-Budgets](../agentic/kontext-und-run-budgets.md) und [Tool Calling mit kleinen Modellen](../agentic/tool-calling-kleine-modelle.md).

## Quellen

- Thinking Machines Lab: [Inkling 2 Mini, Original-Modellkarte](https://huggingface.co/thinkingmachines/Inkling-2-Mini), Architektur, Parameter und Einschränkungen.
- Hugging Face: [Transformers-Referenz zu Inkling 2 Mini](https://huggingface.co/docs/transformers/model_doc/inkling2_loop), Schichtnummerierung und Cache.
- Anbieterangaben: [Ollama](https://ollama.com/library/inkling-2-mini) und [LM Studio](https://lmstudio.ai/models/thinkingmachines/inkling-2-mini).
- Christoph Kempkes: [Öffentlicher Praxisbericht zu Inkling 2 Mini](https://de.linkedin.com/posts/christoph-kempkes_sovereignai-lokaleki-llm-activity-7530891766263218176-sS1T), Einzelfall.
