---
title: "Speech-to-Speech: Unterbrechung und tatsächlich gehörte Antworten"
kind: guide
updated: 2026-12-09
tags: [audio, local-ai, realtime, barge-in, agent-host]
---

# Speech-to-Speech: Unterbrechung und tatsächlich gehörte Antworten

**Leitfrage:** Woher weiß ein Sprachassistent nach einer Unterbrechung, welchen Teil seiner Antwort der Mensch tatsächlich hören konnte, und welche Arbeit trotzdem weiterläuft?

**Empfehlung:** Für Diktat und normale Aufträge bleibt [Push-to-talk](lokaler-sprachkanal-fuer-agenten.md) die einfachere erste Stufe. Die Hugging-Face-Implementierung ist eine brauchbare Referenz für einen späteren Echtzeitkanal. Übernehmen würde ich zunächst das Zustandsmodell, nicht den kompletten Python-Server: **generiert**, **gesendet** und **abgespielt** sind drei verschiedene Ereignisse. Task-Status und Berechtigungen bleiben beim Agent Host.

## Was der Quellcode zeigt

**Geprüfter Stand:** öffentlicher Entwicklungscommit `62560b1104ae551baf14718a95ae984261c4e916` vom 08.12.2026. Der beim Abruf ausgewiesene Release v1.1.0 zeigte auf `8ebde045cb7d72f5acd55327b80cfa1670a33936`. Die folgenden Detailbefunde beziehen sich ausdrücklich auf den Entwicklungscommit, nicht pauschal auf die Release-Version. Apache-2.0 gilt für diesen Projektcode; die Lizenzen und Datenpfade der gewählten STT-/TTS-Modelle, Stimmen und Text-Provider einzeln prüfen. Eine OpenAI-kompatible Schnittstelle ist kein Nachweis für eine Cloud-Verbindung oder für einen rein lokalen Betrieb. [1–2]

| Problem | Mechanismus im geprüften Stand | Grenze |
| --- | --- | --- |
| Verspätete Audio-Chunks | Ausgabe trägt `cancel_generation` plus Antwortzuordnung. Beim Abbruch erhöht der Server die Generationsnummer und der Server filtert überholte Ergebnisse. Ein WebSocket-Client mit einem eigenen Wiedergabepuffer muss diesen zusätzlich passend leeren. [2] | Ein Serverabbruch allein beweist weder, dass das Gerät stumm ist, noch dass alle Backend-Aufrufe beendet sind. |
| Ungehörter Text im Verlauf | Ein Client kann den Abspielstand per `conversation.item.truncate` und `audio_end_ms` melden. Der Handler schneidet hörbaren Text anhand zeitlich zugeordneter Segmente zu; ohne präzise Meldung sind Schätzungen möglich. [2–3] | Übertragene Samples sind keine abgespielten Samples. Textsegment und Audio-Position müssen nicht wortgenau übereinstimmen. Der Abspielstand ist keine Bestätigung, dass der Mensch zugehört oder zugestimmt hat. |
| Falscher Zwischenruf | Optionales `min_interruption_words` entscheidet anhand des Transkripts, ob eine kurz unterbrochene Antwort fortgesetzt werden kann; 0 schaltet diese Wiederaufnahme ab. Ein explizites Cancel oder ein zu spätes Transkript beendet den Wiederaufnahmeweg. [2] | Wortzahl ist keine Intention: „Stopp“ kann ein vollständiger Auftrag sein. Einen expliziten Stop-Button nie als bloßes VAD-Signal behandeln. |
| Bereits ausgelöster Tool Call | Vorhandene Upstream-Tests unterscheiden ausgelieferte Calls, spätere Tool-Ergebnisse und abgebrochene/fehlgeschlagene Antworten. [4] | Das Verhalten im Chatverlauf beweist keine Rücknahme externer Effekte. Eine schon erfolgte Ticketanlage bleibt eine Ticketanlage. |

**Vergleich mit LiveKit Agents:** Auch dort kann VAD beispielsweise Husten für einen Zwischenruf halten. LiveKit dokumentiert einen Modus, der nach einer definierten Wartezeit ohne Transkript fortsetzt. Die Hugging-Face-Dokumentation beschreibt für ihr optionales Recovery den umgekehrten Ablauf beim Fristende: Kommt das Transkript zu spät, wird nicht fortgesetzt. Ähnlich benannte Einstellungen sind deshalb nicht direkt übertragbar. Bei einem Wechsel auf eine vorhandene Runtime die Produktentscheidung mit demselben Test absichern. [2, 5]

## Minimaler Integrationsvertrag für einen lokalen Agent Host

- **Audio-Kanal:** `ConversationId`, `TurnId`, `ResponseId`, Ausgabegeneration und Abspielposition gehören zusammen. Bei `StopAudio` lokale Wiedergabe sofort abbrechen und die neue Generation aktivieren; später eintreffende Chunks der alten Generation verwerfen. Ein gemeldetes Fortschrittsintervall sollte monoton sein und die tatsächlich gesendete Länge nicht überschreiten. Ohne verlässliche Meldung den Stand als unbekannt bzw. geschätzt kennzeichnen.
- **Chat-Verlauf:** Teiltranskripte dürfen die UI vorläufig aktualisieren, aber weder einen Auftrag absenden noch eine Freigabe erteilen. Nach der Unterbrechung nur den bestätigten oder ausdrücklich als unsicher gekennzeichneten gesprochenen Teil in den Gesprächsverlauf übernehmen. Vollständigen Modelltext für einen separat sichtbaren, eindeutig markierten Entwurf behandeln, nicht als gehört ausgeben.
- **Task-Verwaltung:** `StopAudio`, `CancelResponse` und `CancelTask` getrennt modellieren. Nur der letzte Befehl geht an den autoritativen Task-Lifecycle. Bereits bestätigte Seiteneffekte mit Operations-ID und Ergebnisstatus abgleichen und nicht still wiederholen oder rückgängig machen.
- **Betrieb:** Aufnahme und Wiedergabe dürfen keine neuen Netzpfade öffnen. Unterstützte Audioformate, die Netzgrenze, maximale Puffer und Verhalten bei STT-/TTS-Ausfall prüfen. Nutzer bleiben in derselben Oberfläche und können auf Text zurückfallen.

## Abnahme vor Echtzeit-Freigabe

| Kontrollierter Fall | Erwartetes Ergebnis |
| --- | --- |
| 1. Audio für fünf Sekunden generiert, Client hat erst zwei Sekunden abgespielt und meldet das. | Kein alter Audio-Chunk nach Stop; Verlauf enthält nur den belegbaren Teil. Kein Serverzeitstempel als Ersatz für den lokalen Abspielstand. |
| 2. Stille/Husten, dann einmal das klare Wort „Stopp“ und einmal Klick auf Stop. | Husten darf optional folgenlos bleiben. Der explizite Klick beendet die Audioausgabe immer. Wenn „Stopp“ als Sprachkommando unterstützt wird, gehört es in ein eigenes Abnahmekriterium. |
| 3. Tool-Auftrag wurde bestätigt, danach wird nur die Ausgabe unterbrochen. | Keine erneute Ausführung. Wenn die externe Wirkung tatsächlich stattgefunden hat, bleibt sie im Task-Log sichtbar. |
| 4. Verspätete Chunks, Wiedergaberückmeldung oder Tool-Ergebnisse treffen nach einem neuen Turn ein. | Alte Audiodaten werden verworfen. Ein bestätigtes Tool-Ergebnis wird genau dem ursprünglichen Auftrag zugeordnet, nicht dem neuen Turn. |

**Messung:** Ende der Nutzerrede → erstes tatsächlich abgespieltes Audio; Stop → letztes abgespieltes Sample; zusätzlich Text-/Audio-Wartezeiten je Stufe und Ressourcenverbrauch unter gemeinsamem Betrieb. Der [Upstream-Latenztracker](https://github.com/huggingface/speech-to-speech/blob/62560b1104ae551baf14718a95ae984261c4e916/src/speech_to_speech/pipeline/turn_latency.py) zeigt getrennte Messpunkte für VAD, STT, LLM und TTS; zum Nachweis aus Nutzersicht braucht es zusätzlich Client-Messung. **Quellcode- und Testreview, keine Installation, keine eigenen Audio-/Laufzeittests.**

## Kommentierte Quellen

1. [Release v1.1.0](https://github.com/huggingface/speech-to-speech/releases/tag/v1.1.0) und [Lizenz am geprüften Entwicklungscommit](https://github.com/huggingface/speech-to-speech/blob/62560b1104ae551baf14718a95ae984261c4e916/LICENSE): Release und geprüften Codebestand auseinanderhalten.
2. [Realtime-Protokoll am Commit](https://github.com/huggingface/speech-to-speech/blob/62560b1104ae551baf14718a95ae984261c4e916/src/speech_to_speech/api/openai_realtime/README.md): Generationen, `conversation.item.truncate`, WebSocket-/WebRTC-Unterschiede und Recovery nach falschen Unterbrechungen.
3. [Antwort-Handler](https://github.com/huggingface/speech-to-speech/blob/62560b1104ae551baf14718a95ae984261c4e916/src/speech_to_speech/api/openai_realtime/handlers/response.py) und [Wiedergabe-Tests](https://github.com/huggingface/speech-to-speech/blob/62560b1104ae551baf14718a95ae984261c4e916/tests/openai_realtime/test_interrupted_playback_history.py): prüfen, was bei teilweise gespieltem oder vollständig gepuffertem Audio im Verlauf bleibt.
4. [Upstream-Tests für unterbrochene Tool Calls](https://github.com/huggingface/speech-to-speech/blob/62560b1104ae551baf14718a95ae984261c4e916/tests/openai_realtime/test_interrupted_tool_calls.py): spätere Ergebnisse und Weiterführung zuordnen, nicht mit externer Transaktionssemantik verwechseln.
5. [LiveKit Agents: Turn Handling, false interruptions](https://docs.livekit.io/agents/logic/turns/): Gegenbeispiel zur Timeout-Semantik; Dokumentationsvergleich, nicht selbst betrieben.
