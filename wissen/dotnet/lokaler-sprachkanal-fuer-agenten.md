---
title: "Lokaler Sprachkanal für Agenten: Push-to-talk vor Echtzeit"
kind: guide
updated: 2026-12-08
tags: [dotnet, audio, local-ai, agent-host]
---

# Lokaler Sprachkanal für Agenten: Push-to-talk vor Echtzeit

**Entscheidungsvorschlag:** Die Spracheingabe ist ein zusätzlicher Kanal derselben Anwendung, kein zweiter Agent. Dafür braucht es weder einen Telefonieanbieter noch ein Cloud-Modell oder ein weiteres Agentenframework. Bestehende Komponenten können Sprachverarbeitung liefern; die Anwendung verantwortet UI, Lebenszyklus, Datenwege und Freigabe. **Quellenprüfung, nicht praktisch getestet.**

```text
Browser (Push-to-talk) -> lokaler STT-Dienst -> editierbarer Entwurf
  -> bewusst absenden -> Agent Host -> vorhandene lokale Textinferenz
  -> Textanzeige -> optionale lokale TTS -> Audioausgabe
```

## Belegte Bausteine und Grenzen

| Baustein | Nachweis | Grenze |
|---|---|---|
| Mikrofon im Browser | Die [Media Capture and Streams-Spezifikation](https://www.w3.org/TR/mediacapture-streams/#dom-mediadevices-getusermedia) definiert `getUserMedia()` im sicheren Kontext. Für die Intranet-Webanwendung heißt das HTTPS mit gültigem Vertrauenspfad und ausdrücklich erteiltem Mikrofonzugriff. | Kein automatisches Mithören. Bei fehlender Freigabe bleibt Text nutzbar. Containerformat, Codec und tatsächliche Abtastrate am Audio-Adapter prüfen, nicht vom Browser voraussetzen. |
| Lokale Transkription | Sherpa-ONNX v2.0.3: [C#-Dateibeispiel](https://github.com/k2-fsa/sherpa-onnx/blob/38016c6e0622e90bf417c35e8b47e0eb805af417/dotnet-examples/offline-decode-files/Program.cs) mit `OfflineRecognizer` und `AcceptWaveform`; das [inkrementelle Beispiel](https://github.com/k2-fsa/sherpa-onnx/blob/38016c6e0622e90bf417c35e8b47e0eb805af417/dotnet-examples/online-decode-files/Program.cs) verwendet `OnlineRecognizer` auf Dateiaudio. | Kein Nachweis für Produktion, Mikrofon-/Browser-Latenz oder ausreichend genaue deutsche Fachsprache. „Online“ heißt hier inkrementell, kein Beleg für einen Cloud-Dienst. |
| Lokale Sprachausgabe | [C#-TTS-Beispiel](https://github.com/k2-fsa/sherpa-onnx/blob/38016c6e0622e90bf417c35e8b47e0eb805af417/dotnet-examples/offline-tts-lexicon/Program.cs) ruft `OfflineTts.GenerateWithConfig` auf und speichert WAV. Die [Code-Lizenz](https://github.com/k2-fsa/sherpa-onnx/blob/38016c6e0622e90bf417c35e8b47e0eb805af417/LICENSE) ist Apache-2.0; Modellgewichte und Stimmen separat prüfen. Piper ist eine weitere lokale Option; laut [Herstellerhinweisen](https://github.com/OHF-Voice/piper1-gpl/blob/main/docs/LICENSING.md) unterscheidet sich die Engine-Lizenz (GPL-3.0-or-later) von den Rechten an den Stimmen. | Kein Beleg für eine bestimmte geeignete oder freigegebene deutsche Stimme. Browser-TTS ohne kontrollierten Datenpfad nicht als lokal garantiert behandeln. |
| Agent und Textinferenz | Ollamas [Chat-API](https://docs.ollama.com/api/chat) verarbeitet Text und kann Antworten streamen. | Die vorhandene Text-API erledigt Mikrofonzugriff, STT, TTS, Task-Lifecycle und Freigaben nicht. Das Modell entscheidet nicht über Rechte. |

[Whisper für deutsche Transkription abnehmen](whisper-deutsche-transkription-abnehmen.md) ergänzt eine zweite lokale Option mit festem Audiovertrag und getrennten Prüfungen für Negation, Stille und Fachwörter.

## Eigener Anteil und erster Prüfaufbau

1. **Push-to-talk zuerst.** Aufnahme wird bewusst gestartet; Stop beendet die Aufnahme. Der Audio-Adapter begrenzt Größe/Dauer und normalisiert das Format. Die Transkription landet als **editierbarer Entwurf**. Erst „Absenden“ erzeugt einen normalen Chat-Turn. Eine Freigabe bleibt eine ausdrücklich bestätigte, genau zugeordnete Aktion in der Oberfläche. Stimme und transkribiertes „Ja“ sind weder Identitätsnachweis noch Freigabe.
2. **Abbruch ist nicht Rücknahme.** Wiedergabe abbrechen verwirft gepufferte Audiosegmente; Ausgaben gehören zu einer Turn-ID, veraltete Segmente werden verworfen. Ein laufender Auftrag wird nur über die vorhandene Task-Aktion gestoppt. Externe Wirkungen werden weder durch Schließen des Mikrofons noch durch ein abgebrochenes Audio rückgängig.
3. **Prüfplan (noch nicht ausgeführt).** Synthetische deutsche WAV-Dateien mit Zahlen und Fachbegriffen, Stille und abgeschnittenem Satz, getrennt von einem schnellen Klick-/Abbruchtest im Browser. Messen: Wortfehler plus Fehler bei kritischen Zahlen/Begriffen, Ende der Aufnahme bis Transkript, Absenden bis erster Text, erster Text bis erstes Audio (p50/p95 getrennt für kalt/warm), CPU/RAM und Einfluss auf die Text-Warteschlange. Negativfälle: verweigertes Mikrofon, STT/TTS-Ausfall, abgebrochener oder veralteter Turn; Text muss weiter nutzbar bleiben. Ohne Absenden darf kein Task entstehen, und synthetisches „Ja“ darf keine Aktion freigeben. In einer isolierten Probe ohne Internet den Datenpfad kontrollieren, keine Audiodateien oder Rohausgaben standardmäßig in Logs oder dauerhaft speichern.
4. **Später, nur bei Bedarf:** Inkrementelles STT/TTS, Voice Activity Detection und Unterbrechung der Wiedergabe beim Sprechen brauchen getrennte Prüfungen für Teiltranskripte, Echo, Latenz und Ressourcen. Das ist nicht durch eine funktionierende Push-to-talk-Demo belegt. Telefonanlage, SIP und Telefonrufnummern sind ein separater Entscheidungsgegenstand.

[Vertiefung: Speech-to-Speech, Abspielstand und Unterbrechung](speech-to-speech-unterbrechung-und-wiedergabe.md) vergleicht den Hugging-Face-Quellcode mit LiveKit und formuliert die Abnahme für den optionalen Echtzeitkanal.

[Vertiefung: Open TTS Leaderboard und deutsche Sprachausgabe](open-tts-leaderboard-deutsche-sprachausgabe.md) ergänzt einen Auswahl- und Abnahmeplan für lokale Stimmen. WER, Hörprobe und Zeit bis zum tatsächlich abgespielten Audio bleiben getrennte Kriterien.

[Brepper Dictate: Aufnahme, Entwurf und Wirkung](../lokal/brepper-dictate-lokales-diktat-und-aktionswahl.md) ergänzt einen realen Desktop-Quellpfad für Aktionswahl, Fensterkontext und explizite Freigabe.

**Desktop-Diktat als Eingabe:** [Hex: lokales Diktat und getrennte Ausgabeschritte](../lokal/hex-diktat-output-und-datengrenzen.md). Diktat, Agentenauftrag und Freigabe bleiben getrennt.

## tiny-voca: Kleiner CPU-Baustein für Englisch

Die [Modellkarte](https://huggingface.co/n4ze3m/tiny-voca/blob/main/README.md) nennt 4.537.291 Parameter, zwei Stimmen für US-Englisch, 24 kHz mono und laut Entwickler etwa 70-fache Echtzeit auf vier CPU-Threads. Der ONNX-Export (21,4 MB) verarbeitet Phonem-IDs und Betonungswerte, nicht den ursprünglichen Text. Dafür braucht die Anwendung zusätzlich den Phonemizer samt Daten. Der Entwickler nennt 9,56 US-Dollar gemietete GPU-Zeit für Datenerzeugung, Fehlversuche und den letzten Trainingslauf zusammen, nicht einen allgemein gültigen Trainingspreis. 17,6 Stunden in der Modellkarte sind die Trainingsmenge; nicht mit den 19,1 Stunden des [veröffentlichten Datensatzes](https://huggingface.co/datasets/n4ze3m/tiny-voca) inklusive separater Datenpartitionen verwechseln.

**Lizenz und Einsatzgrenze:** Apache-2.0 für Code und Gewichte laut Modellkarte, CC BY 4.0 mit Namensnennung für den Datensatz; Phonemizer-Daten bringen eigene Hinweise mit. ONNX allein belegt daher keinen vollständigen .NET-Sprachpfad. Tiny-voca ist laut Karte nicht für Deutsch ausgelegt und streamt nicht. Auch [Phonon 31M EN](https://huggingface.co/gradium/phonon-31m-en/blob/52433c46975bfa13144c56204c9f4ee1c5b148aa/README.md) ist als Apache-2.0-Modell für Englisch dokumentiert; die Lizenz gilt nicht automatisch für weitere Varianten. Für deutsche Vorlesefunktionen verständliche Zahlen, Kürzel und Eigennamen separat prüfen; Zeit bis zum ersten Audio, gesamte Synthesezeit und Auswirkung auf parallelen Chat getrennt messen. Kein Modell ausgeführt und kein Lauf auf der Zielhardware.
