---
title: "Open TTS Leaderboard: Deutsche Sprachausgabe abnehmen statt Rangplätze übernehmen"
kind: guide
updated: 2026-12-09
tags: [tts, audio, benchmark, evaluation, local-ai]
---

# Open TTS Leaderboard: Deutsche Sprachausgabe abnehmen statt Rangplätze übernehmen

**Leitfrage:** Wie wählt man eine deutsche Stimme für einen lokalen Assistenten aus, die Fachbegriffe und Zahlen zuverlässig spricht und im Dialog schnell antwortet?

**Meine Empfehlung:** Rangliste zum Eingrenzen nutzen, danach zwei Stimmen mit denselben deutschen Sätzen lokal vergleichen. Eine schön klingende Stimme, die „0,15“ als „0,5“ spricht, fällt im Fachdialog durch, auch wenn ihre durchschnittliche WER gut ist. Für einen Chatassistenten würde ich Standardstimmen **ohne Voice Cloning** vergleichen; Ähnlichkeit mit einer Referenzperson löst diese Aufgabe nicht.

## Was die Rangliste belegt

Geprüfter Quellcode: `bb195d50ff84d44650e1fffa19e32a87bf1bf08e` vom 03.12.2026. Apache-2.0 gilt für diesen Evaluationscode, nicht automatisch für Testkorpora, ASR-/TTS-Gewichte und Stimmen. Die [Standardansicht laut Projektvorstellung](https://huggingface.co/blog/open-tts-leaderboard) gewichtet englische Splits aus Seed TTS Eval und CV3 Eval. Für Deutsch explizit den passenden Split und den Modus wählen, beispielsweise CV3 Eval `zero_shot/de` (500 laut versionierter README). Ein deutschsprachiger Split mit Referenzaudio gehört in eine andere Vergleichsspalte als eine integrierte Standardstimme. [1–3]

| Messwert | Was er hier prüft | Was er nicht prüft |
| --- | --- | --- |
| WER / CER | Abweichung zwischen Zieltext und **ASR-Rücktranskript** nach Normalisierung; für Deutsch Wortebene. Der Code kann bei multilingualer Normalisierung zusammengesetzte Wörter vor dem Vergleich zusammenführen. [1, 2] | Ein ASR-Fehler kann der TTS zugerechnet werden, eine vom ASR „korrigierte“ Aussprache unbemerkt bleiben. WER/Zahlenkorrektheit, Normalisierung und menschliches Hören getrennt ausweisen. |
| RTFx | Gesamt-Audiodauer geteilt durch Gesamt-Generierungszeit. Die versionierte Doku beschreibt gebatchte Offline-Ausführung auf H200 und ausgenommene Warmup-Batches. [1, 2] | Keine Antwort auf „Wann höre ich das erste Wort?“. Auch Batch-1-RTFx und die gebatchte Zahl sind unterschiedliche Größen. |
| TTFA | Zeit bis erstes Audio beim Streaming; Referenzdesign für Batch 1 auf A100 bzw. CPU, p50 und p95. [1] | Eine Servermessung misst nicht automatisch das erste tatsächlich abgespielte Sample. Im Produkt Queue, Transport und Browser-/Player-Puffer zusätzlich prüfen. |
| SIM / UTMOS | WavLM-basierte Ähnlichkeit zur Referenz beim Cloning; UTMOS22 ist ein Modellschätzer, am geprüften Stand nur für Englisch ausgewertet. [1, 2] | Keine deutsche menschliche Hörbewertung, kein Nachweis für Verständlichkeit und keine Erlaubnis zur Verwendung einer fremden Stimme. Eine leere Spalte heißt „nicht ausgewertet“, nicht null. |

## Quellcode-Befund: Die Fehlerkappung kann das Ranking drehen

Die veröffentlichte Fehlerfunktion summiert pro Clip höchstens so viele Fehler, wie Referenzeinheiten vorhanden sind. Ein Clip, der nach zwei richtigen Wörtern fünf Wörter dazuerfindet, geht für den Ranglistenwert mit höchstens zwei Fehlern ein; die separaten Diagnosezähler für Einfügungen, Löschungen und Ersetzungen bleiben ungekürzt. Innerhalb eines Splits werden die gekappten Fehler über die Referenzeinheiten gepoolt. Das ist etwas anderes als ein ungekapptes WER-Maß oder der Durchschnitt der Einzelclip-Prozentwerte. [2]

[Synthetische Rechenprobe](../../beispiele/tts-fehleraggregation/probe.mjs), zwei Textreferenzen mit zwei und vier Wörtern. **Tatsächlich ausgeführt**, keine Audiodateien: A fügt im kurzen Satz fünf Wörter hinzu, B verliert im langen Satz drei Wörter.

| Kandidat | Ungekappte WER | WER mit Clip-Kappung |
| --- | ---: | ---: |
| A | 5/6 = 83,33 % | 2/6 = 33,33 % |
| B | 3/6 = 50,00 % | 3/6 = 50,00 % |

A und B sind künstliche Wortfolgen, keine Modelle. Der Wechsel der Reihenfolge ist eine Folge der Metrik, **kein Fehlernachweis gegen die Rangliste**. Für eine eigene Auswertung würde ich gekappten und ungekappten Wert, untranskribierte Clips und kritische Aussprachefehler getrennt berichten. Die in der Probe mitgeprüfte RTFx-Aggregation ergibt aus 1 und 5 Sekunden Audio sowie 0,5 und 1,5 Sekunden Generierung den Wert 3.

## Kleiner deutscher Abnahmeplan

1. **Einen festen Satzbestand erstellen:** 24 öffentliche oder synthetische Sätze, je sechs aus Alltagssprache, Fachbegriffen, Zahlen/Einheiten und Abkürzungen/Zeichen. Beispiele: „Der Index stieg um 0,15 Punkte“, „12,5 mg pro Liter“, „PostgreSQL liest über die API“, „Bitte lade PR zwölf nach dem Build“. Akzeptierte Aussprachevarianten und die Sollbedeutung vor der Erzeugung festlegen. Bei für die Anwendung kritischen Zahlen jede Abweichung separat zählen; die Stichprobe ist kein Sicherheitsnachweis für reale medizinische Anwendungen.
2. **Dieselben Texte, getrennte Modi:** Bereits verfügbare lokale Stimme als Baseline gegen einen Kandidaten. Modelle, Stimmen, Runtime, CPU/GPU, Sampling, Ausgabelautstärke und Pipeline-Revision erfassen. Zuerst kein Cloning, keine fremden Referenzstimmen. Sollte eine Stimme nicht für Deutsch dokumentiert oder freigegeben sein, nicht nur wegen ihres Rankings in den Vergleich nehmen.
3. **Maschinenmessung und Hören trennen:** Gleiches ASR und gleiches Normalizerprofil für beide Kandidaten, fehlgeschlagene oder leere Clips separat ausweisen. Bei Zahlen/Fachbegriffen die Audioausgabe gegen die Sollbedeutung abhören, nicht nur das ASR-Transkript. Mit verdeckter Modellzuordnung und wechselnder Reihenfolge Verständlichkeit, natürliche Betonung und A/B-Präferenz prüfen. Das ist eine pragmatische Hörprobe, kein behaupteter standardisierter MOS nach ITU. [4]
4. **In Dialoglast messen:** Erste Audioausgabe am Server und erstes abgespieltes Audio getrennt; p50/p95 mit tatsächlicher Stichprobengröße, kalt und warm getrennt. RTFx aus der Gesamtdauer der Clips und der Generierung berechnen. Zeit bis zur Stille nach Stop, Aussetzer, RAM/VRAM und Einfluss auf laufende Textanfragen protokollieren. Erst Qualitätskriterien festlegen, dann Zeiten messen und mit derselben Baseline vergleichen. [5]

**Prüfstatus:** Versionierte Auswertung, Datensatzbeschreibung und unabhängige ITU-Begriffsnorm geprüft. Nur die Rechenfixture mit synthetischen Wortfolgen ausgeführt. **Kein Sprachmodell, keine Stimmen, keine lokalen Latenztests und keine kostenpflichtigen Hugging-Face-Jobs ausgeführt.**

## Grundlagen und kommentierte Quellen

1. [Leaderboard-README am geprüften Commit](https://github.com/huggingface/open-tts-leaderboard/blob/bb195d50ff84d44650e1fffa19e32a87bf1bf08e/README.md) und [veröffentlichte Oberfläche](https://huggingface.co/spaces/hf-audio/open_tts_leaderboard): Konfiguration, Sprache, Batch und Bewertungsmodus vergleichen.
2. [Auswertung am Commit](https://github.com/huggingface/open-tts-leaderboard/blob/bb195d50ff84d44650e1fffa19e32a87bf1bf08e/normalizer/eval_utils.py), [Warmup und Manifeste](https://github.com/huggingface/open-tts-leaderboard/blob/bb195d50ff84d44650e1fffa19e32a87bf1bf08e/scripts/run_eval_utils.py) und [Lizenz des Codes](https://github.com/huggingface/open-tts-leaderboard/blob/bb195d50ff84d44650e1fffa19e32a87bf1bf08e/LICENSE): die tatsächlich berechneten Kennzahlen nachvollziehen.
3. [CV3 Eval: Originalprojekt](https://github.com/QwenAudio/CV3-Eval): Protokoll und Referenz-/Zielmaterial nachschlagen; Ergebnisse nicht ungeprüft auf eigene Fachsprache übertragen.
4. [ITU-T P.800.1](https://www.itu.int/ITU-T/recommendations/rec.aspx?rec=P.800.1): subjektive, objektiv geschätzte und andere MOS-Arten als unterschiedliche Nachweise kennzeichnen.
5. [Technisches Handbuch 11.5 Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) und [11.4 Observability](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/04_Observability.md): repräsentative Tests, getrennte Qualitätsdimensionen und nachvollziehbare Stufenmessung; auf [Push-to-talk](lokaler-sprachkanal-fuer-agenten.md) und [Echtzeitunterbrechung](speech-to-speech-unterbrechung-und-wiedergabe.md) übertragen.
