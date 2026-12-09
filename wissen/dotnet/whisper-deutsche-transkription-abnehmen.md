---
title: "Whisper lokal: Deutsche Transkription abnehmen, bevor der Agent handelt"
kind: guide
updated: 2026-12-09
tags: [whisper, stt, audio, dotnet, evaluation, local-ai]
---

# Whisper lokal: Deutsche Transkription abnehmen, bevor der Agent handelt

**Empfehlung:** Für kurze deutsche Spracheingaben erst Push-to-talk mit editierbarem Transkript ausprobieren. Die Spracheingabe schickt keinen Auftrag ab. Erst der bewusst bestätigte Text erreicht den Agenten. Für einen ersten C#-Versuch ist Whisper.net mit kleinem mehrsprachigem Modell und CPU-Runtime eine Option; Qualität, native Kompatibilität und Latenz müssen mit eigenen Sprachproben belegt werden. Eine Alternative für tatsächlich inkrementelle Verarbeitung ist der bereits separat untersuchte [Sherpa-ONNX-Pfad](lokaler-sprachkanal-fuer-agenten.md).

## Was Whisper tatsächlich liefert

Quellenstand 09.12.2026: [OpenAI Whisper v20250625](https://github.com/openai/whisper/releases/tag/v20250625), Commit `31243bad24cc`; laut [README](https://github.com/openai/whisper/blob/31243bad24cc746f07d4c8bfdd2d974872cb1803/README.md#license) Code und offizielle Gewichte MIT. [Originalpublikation](https://proceedings.mlr.press/v202/radford23a.html), ICML 2023. Dritt-Konvertierungen, Runtimes, Decoder und Aufnahmen jeweils separat prüfen.

| Vorhaben | Beleg / Grenze |
| --- | --- |
| Deutsch → deutscher Text | Mehrsprachigen Checkpoint statt englischem `.en`-Checkpoint verwenden. Bei einer eindeutig deutschen Aufnahme Sprache und Aufgabe explizit setzen. Whisper ist hier Speech-to-Text und weder Sprachsynthese noch verlässliche Sprecherzuordnung. [Modellkarte](https://github.com/openai/whisper/blob/31243bad24cc746f07d4c8bfdd2d974872cb1803/model-card.md). |
| Deutsch → englischer Text | In der Referenz ist `translate` eine eigene Aufgabe nach Englisch. `turbo` ist laut [CLI-Dokumentation](https://github.com/openai/whisper/blob/31243bad24cc746f07d4c8bfdd2d974872cb1803/README.md#command-line-usage) nicht für Übersetzung trainiert und kann trotz Flag Originalsprache liefern. Transkription und Übersetzung getrennt abnehmen. |
| Datei und Live-Mikrofon | Das [Python-Referenzverfahren](https://github.com/openai/whisper/blob/31243bad24cc746f07d4c8bfdd2d974872cb1803/README.md#python-usage) liest die Datei und verarbeitet Fenster von 30 s; das ist kein Browser-/Mikrofonprotokoll. [whisper.cpp v1.9.6](https://github.com/ggml-org/whisper.cpp/blob/96ec4d9823e9d0211944172da35f9f29134af990/examples/stream/README.md) zeigt einen einfachen wiederholten Fensterversuch. Partielle Ergebnisse dürfen sich ändern; Finalisierung, Abbruch und Vermeidung doppelter Texte sind Aufgaben der Live-Anwendung. |
| C#-Adapter | [Whisper.net 1.9.1](https://github.com/sandrohanea/whisper.net/blob/98278acc38ae23590cdfa9859f78f089abae52a7/examples/Simple/Program.cs) zeigt `WhisperFactory.FromPath` und `ProcessAsync` als Dateipfad mit asynchroner Segmentausgabe. Das [Resampling-Beispiel](https://github.com/sandrohanea/whisper.net/blob/98278acc38ae23590cdfa9859f78f089abae52a7/examples/NAudioResampleWav/Program.cs) stellt 16 kHz her. Das beweist kein Live-Audio-Streaming: asynchron gelieferte Resultate und inkrementell angenommenes Mikrofon-Audio sind verschiedene Schnittstellen. [Native Runtimes](https://github.com/sandrohanea/whisper.net/blob/98278acc38ae23590cdfa9859f78f089abae52a7/readme.md#runtimes-description) und [Lizenz](https://github.com/sandrohanea/whisper.net/blob/98278acc38ae23590cdfa9859f78f089abae52a7/LICENSE) je Paket/Plattform berücksichtigen. |

Die [Audioroutine der Python-Referenz](https://github.com/openai/whisper/blob/31243bad24cc746f07d4c8bfdd2d974872cb1803/whisper/audio.py#L12-L62) nutzt FFmpeg und dekodiert auf Mono mit 16 kHz. Für C# den Audiodecoder/Resampler austauschbar halten; prüfen, was Browser oder Aufnahme tatsächlich liefern. Verwende einen bekannten lokalen Modellpfad und dokumentiere Modellgröße, Hash, Runtime-Paket, Backend und Quantisierung. Ein erfolgreicher Dateilauf beweist weder das gewünschte GPU-Backend noch einen brauchbaren Latenzwert.

## Stille, Negation und Fehler, die WER nicht allein abdeckt

Die [Modellkarte](https://github.com/openai/whisper/blob/31243bad24cc746f07d4c8bfdd2d974872cb1803/model-card.md) nennt Texte ohne tatsächliche Entsprechung im Audio und Wiederholungen als bekannte Grenzen. In der [Referenzimplementierung](https://github.com/openai/whisper/blob/31243bad24cc746f07d4c8bfdd2d974872cb1803/whisper/transcribe.py#L201-L226) interagieren No-Speech- und Logprob-Schwellen mit der Fallback-Entscheidung. Das ist keine Garantie gegen Text in stillen Fenstern. Ein separates Voice-Activity-Gate für offensichtliche Nicht-Sprache und eine UI mit dem Zustand „keine Sprache erkannt“ sind sinnvolle Prüfpunkte; VAD kann seinerseits leise oder kurze Wörter verlieren.

Für eine erste deutsche Abnahme dieselben lokal aufgenommenen, freigegebenen Clips für alle Kandidaten verwenden:

1. **Stille und Geräusch** als eigene Testklasse: stille Aufnahme, Tastatur-/Raumgeräusch, kurze Aufzeichnung nach Klick. Keine Textausgabe, kein Auftrag. Halluzinierte Wörter pro Nicht-Sprachclip getrennt berichten; WER hat bei leerer Referenz keinen Nenner.
2. **Alltag und Fachsprache:** kurze und längere Sprache mit eigenen synthetischen Produktnamen, Versionsnummern, Beträgen und Negationen. WER mit offengelegter Normalisierung und Trefferquote der kritischen Angaben getrennt berichten. Mehrere Stimmen und akustische Bedingungen einbeziehen; keine privaten Gesprächsaufnahmen nötig.
3. **Zeit und Ressourcen:** Audioende bis editierbarer Entwurf messen, plus Real-Time Factor (Verarbeitungszeit geteilt durch Audiodauer), CPU/GPU und Speicher getrennt dokumentieren. Kalte und warme Läufe separat. Auf gemeinsamem Inferenzserver zusätzlich beobachten, ob parallele Texteingaben schlechter bedient werden.
4. **Schutz vor Fehlaktionen:** Ein unbestätigtes, leeres, abgebrochenes oder als unsicher markiertes Transkript führt zu null Agentenaufträgen. Auch bei bestätigtem Text gelten die vorhandenen fachlichen Freigaben. Die Anwendung darf erkannte Wörter nie als Freigabe behandeln.

**Ausgeführt: 4/4 rein textuelle JavaScript-Prüffälle.** Zwei Hypothesen mit derselben WER (1/6) unterscheiden sich: die falsche Negation verstößt gegen das synthetische Fallkriterium. Leere Referenz erhält keine WER; Text auf Stille fällt separat durch. Das folgende Wortkriterium ist **nur für diese Fixture**, kein allgemeiner Negationsparser.

```javascript
function edits(a, b) {
  let prev = Array.from({length: b.length + 1}, (_, j) => j);
  for (let i = 1; i <= a.length; i++) {
    const row = [i];
    for (let j = 1; j <= b.length; j++)
      row[j] = Math.min(row[j-1]+1, prev[j]+1, prev[j-1]+Number(a[i-1] !== b[j-1]));
    prev = row;
  }
  return prev[b.length];
}
const tokens = s => s.toLowerCase().trim().split(/\s+/).filter(Boolean);
const cases = [
  ["Bitte lösche diesen Eintrag heute nicht", "Bitte lösche den Eintrag heute nicht", 1, true],
  ["Bitte lösche diesen Eintrag heute nicht", "Bitte lösche diesen Eintrag heute doch", 1, false],
  ["", "untertitel automatisch erstellt", 3, false],
  ["", "", 0, true]
];
const result = cases.map(([ref, hyp, expectedEdits, expectedGate]) => {
  const a = tokens(ref), b = tokens(hyp);
  const distance = edits(a, b);
  const fixtureGate = a.length > 0 ? b.includes("nicht") : b.length === 0;
  if (distance !== expectedEdits || fixtureGate !== expectedGate) throw new Error(hyp);
  return {wer: a.length ? distance/a.length : null, fixtureGate};
});
console.table(result);
```

Keine Audiodatei transkribiert, kein Modell gestartet, keine Runtime installiert, keine deutsche Genauigkeit, Hardware-Latenz oder Datenschutzgarantie aus einem Lauf behauptet. [Handbuch 11.5: Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) begründet die Trennung von Qualität und harten Gates. [Speech-to-Speech und Unterbrechung](speech-to-speech-unterbrechung-und-wiedergabe.md) behandelt die späteren Wiedergabe- und Abbruchfragen.
