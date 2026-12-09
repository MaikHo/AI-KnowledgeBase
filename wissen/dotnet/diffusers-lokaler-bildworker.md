---
title: "Diffusers: lokaler Bildworker neben laufender Textinferenz"
kind: guide
updated: 2026-12-09
tags: [diffusers, image-generation, local-llm, ollama, gpu]
---

# Diffusers: lokaler Bildworker neben laufender Textinferenz

**Leitfrage:** Wie kann ein persönlicher Agent lokal Bilder erzeugen, ohne dass Hintergrundjobs die interaktive Textinferenz ausbremsen oder abgebrochene Bilder als fertige Ergebnisse erscheinen?

**Empfehlung:** Für einen textgesteuerten Assistenten einen schmalen Python-Bildworker mit Diffusers hinter dem Agent Host einsetzen. Zuerst Bild- und Textlast zeitlich trennen. Gleichzeitige Inferenz erst zulassen, wenn Messwerte am Zielsystem zeigen, dass der Chat bedienbar bleibt. Wer primär visuell Bildworkflows entwirft, sollte stattdessen ComfyUI als Kandidaten prüfen.

## Werkzeuge und Grenzen

| Baustein | Was er löst | Was der Host weiterhin übernimmt |
| --- | --- | --- |
| Diffusers v0.43.0 | Python-/PyTorch-Pipelines bündeln Modellkomponenten, Denoising, Scheduler und Dekodierung. Für FLUX.2 Klein weist der Quellcode die Offload-Kette Textencoder → Transformer → VAE aus und bietet einen Callback nach Denoising-Schritten. [1–3] | Jobqueue, Eigentümer, Zugriff auf Eingabedateien, Zulassung für GPU, Abbruch, Veröffentlichung, Audit. |
| ComfyUI | Node-basierte Workflows. Seine dokumentierte `/prompt`-Route validiert und reiht ein; `prompt_id`, History und WebSocket-Events helfen beim Abgleich. [4] | Einen freigegebenen Workflow auswählen und versionieren; Modell-/Node-Bestand kontrollieren. ComfyUI-Queue und ID ersetzen keinen projektweiten Jobzustand und kein GPU-Budget neben Ollama. |
| Ollama | Bleibt Text-Runtime. Die FAQ beschreibt interne Modell-/Request-Parallelität und den Einfluss von Kontext und Parallelität auf den Speicherbedarf. [5] | Grenzen des Ollama-Prozesses begrenzen nicht automatisch einen separaten PyTorch- oder ComfyUI-Prozess. Der gemeinsame Host muss beide Lastklassen berücksichtigen. |

Diffusers v0.43.0 (12.11.2026), Commit `423ab90580b2847998591669b8326f47b6d14d8b`, Apache-2.0. **FLUX.2 [klein] 4B** ist ein separat lizenzierter Modellkandidat; die Modellkarte nennt Apache-2.0 für diese Ausgabe, nicht für jede Variante. Die ebenfalls dort genannten rund **13 GB VRAM** sind eine Herstellerangabe, kein Messwert für den eigenen Worker oder den Parallelbetrieb. Für Quantisierung, Zusatzgewichte und Konvertierungen Revision und Lizenz getrennt prüfen. [1, 6]

## Vom Arbeitsauftrag zum Bild

1. **Agent Host:** akzeptiert nur ein freigegebenes Modellprofil; normalisiert Größe, Anzahl Bilder und Schrittzahl. Übergibt Job-ID, Prompt und optional eine bereits autorisierte Artefakt-ID statt eines freien Pfads, URLs oder Python-Codes. Auftrag und Zustand bleiben persistent im Host; der Worker bleibt austauschbar.
2. **GPU-Zulassung:** interaktiver Text hat Vorrang. Ein einzelner Hintergrund-Bildslot mit gedeckelter Warteschlange ist der erste Kandidat. Solange keine Messgrenzen vorliegen, den Bildslot nur im separaten, explizit reservierten Zeitfenster nutzen; wenn Textclients direkt auf Ollama zugreifen, kann der Host deren Auslastung nicht allein kontrollieren.
3. **Worker:** lokal vorab freigegebene Snapshot-Dateien laden, nicht im Job neue Modelle oder Code beziehen. Pro Job Bild in einem temporären Bereich erzeugen. Das Profil bindet Modellrevision, Diffusers-/Torch-Version, Dtype, Offload-Variante und Bildgrenzen. Die Herkunft der Eingabegewichte folgt der [revisionsfesten Modellübergabe](modellartefakte-hugging-face-hub.md).
4. **Abbruch und Veröffentlichung:** `CancelRequested` ist noch kein bestätigter Abbruch. Der Code von FLUX.2 Klein überspringt bei Interrupt weitere Denoising-Schritte, läuft danach aber in die Dekodierung bzw. Ausgabe weiter. Deshalb reicht weder der Interrupt allein noch „es kam ein Bild zurück“ als Ergebnisnachweis. Der Host akzeptiert das Artefakt erst nach bestätigtem Erfolg und atomarer Prüfung, dass derselbe Jobversuch noch zur Publikation berechtigt ist. Andernfalls verwerfen, auch bei verspäteter Rückgabe. Ein harter Zeitablauf benötigt eine isolierte Prozessgrenze und danach einen nachgewiesen beendeten Worker, bevor ein neuer GPU-Job startet. [2]

## Konkreter Prüfplan für eine gemeinsam genutzte GPU

Mit denselben synthetischen Prompts und dokumentiertem warmem/kaltem Start getrennt messen. Kein Run verwendet vertrauliche Dokumente oder Bilder. Varianten jeweils wiederholen; Resultate und Fehlversuche protokollieren.

| Vergleich | Variablen einfrieren | Messpunkte / Entscheidung |
| --- | --- | --- |
| A: Nur Text | Modellrevision, kurze und lange Promptklasse, Anzahl gleichzeitiger Chats | Basis: Zeit bis zum ersten Token, Tokens/s und p95, VRAM-Spitze; p95 nur mit dokumentierter Stichprobengröße interpretieren. |
| B: Nur Bild | Eine Auflösung, ein Seed und Scheduler, festes Schrittbudget, Kandidat mit/ohne modellweises Offload | Renderzeit, Peak-VRAM und Peak-RAM; GPU-zu-CPU-Verlagerung nicht mit weniger Gesamtverbrauch verwechseln. |
| C: Text während Bildjob | Genau die Kandidaten aus A/B und definierter Startzeitpunkt der Textanfrage | Textlatenz gegen A, OOM, Abbrüche, Warteschlangendauer und Worker-Erholung. Vor dem Lauf zulässige Textverschlechterung festlegen. Bis C bestanden ist: keine Parallelfreigabe. |
| D: Fehlerpfad | Absichtlich Abbruch vor Start bzw. mitten im Job, Neustart und verspätete Rückgabe | Kein veröffentlichtes Ergebnis nach Abbruch; dokumentierter terminaler Zustand, keine doppelte Veröffentlichung. |

Gleicher Seed hilft bei der Reproduktion, garantiert aber keine pixelidentischen Ergebnisse über Hardware-, PyTorch- oder Backend-Wechsel hinweg. Für Abnahmezwecke neben dem Seed auch Modell/Scheduler, Versionen, Backend, Größen und Schritte erfassen. Bildinhalt, Laufzeit und Stabilität getrennt beurteilen. [7]

**Prüfumfang:** Release, Lizenz, Pipeline-Quellcode und Betreiber-Dokumentation geprüft. Kein Modell heruntergeladen, kein Bild generiert, keine GPU- oder Parallelitätsmessung durchgeführt.

## Kommentierte Quellen

1. [Diffusers-Release v0.43.0](https://github.com/huggingface/diffusers/releases/tag/v0.43.0) und [Client-Lizenz am Commit](https://github.com/huggingface/diffusers/blob/423ab90580b2847998591669b8326f47b6d14d8b/LICENSE): Version und Lizenz des Python-Codes nachsehen.
2. [FLUX.2-Klein-Pipeline am Commit](https://github.com/huggingface/diffusers/blob/423ab90580b2847998591669b8326f47b6d14d8b/src/diffusers/pipelines/flux2/pipeline_flux2_klein.py): Komponentenfolge sowie den tatsächlichen Pfad vom Interrupt bis zur Ausgabe kontrollieren.
3. [Diffusers: Quantisierung und Offload](https://huggingface.co/docs/diffusers/optimization/speed-memory-optims): Kandidaten für Speichermessung auswählen, nicht die Beispielwerte übernehmen.
4. [ComfyUI: HTTP-/WebSocket-Routen](https://docs.comfy.org/development/comfyui-server/comms_routes): Adapter für Auftrag, Queue und Ergebnisstatus abgrenzen.
5. [Ollama: Local FAQ](https://docs.ollama.com/faq): interne Parallelität und Kontext-/Speicherparameter verstehen.
6. [Black Forest Labs: Modellkarte FLUX.2 [klein] 4B](https://huggingface.co/black-forest-labs/FLUX.2-klein-4B): konkrete Modellvariante, technische Annahmen und Modelllizenz prüfen.
7. [Diffusers: Reproducibility](https://huggingface.co/docs/diffusers/en/using-diffusers/reusing_seeds): dokumentierte Grenzen reproduzierbarer Bilder.
