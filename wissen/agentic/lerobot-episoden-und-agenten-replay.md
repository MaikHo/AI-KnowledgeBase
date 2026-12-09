---
title: "LeRobot: Was sich aus Robotik-Episoden für Agenten-Replay lernen lässt"
kind: guide
updated: 2026-12-09
tags: [hugging-face, robotics, agentic, evaluation, replay]
---

# LeRobot: Was sich aus Robotik-Episoden für Agenten-Replay lernen lässt

LeRobot verbindet in Python/PyTorch Datenerfassung, Training und Auswertung von Roboter-Policies. Für Softwareagenten lohnt sich nicht die Bibliothek als Abhängigkeit, sondern eine Idee aus ihrem Datenmodell: **Beobachtungen und Aktionen als zusammengehörige Episode erfassen, aber Wiedergabe, erneuten Modelllauf und Nachweis der realen Wirkung getrennt halten.**

## Was der Quellcode zeigt

**Quellenstand 09.12.2026:** [LeRobot v0.7.0](https://github.com/huggingface/lerobot/releases/tag/v0.7.0), veröffentlicht am 05.11.2026, Commit `410c095eacc0`. Die [Lizenzdatei](https://github.com/huggingface/lerobot/blob/410c095eacc0011d998a73383eb94abed2715af0/LICENSE) enthält Apache-2.0 für LeRobot sowie separate Lizenzhinweise. Modellgewichte, Datensätze und Drittkomponenten haben eigene Bedingungen.

- **Aufzeichnen:** Der [Aufnahmepfad](https://github.com/huggingface/lerobot/blob/410c095eacc0011d998a73383eb94abed2715af0/src/lerobot/scripts/lerobot_record.py#L358-L375) verbindet Beobachtungs- und Aktionsmerkmale zu einem Frame; der [Aufnahmeloop](https://github.com/huggingface/lerobot/blob/410c095eacc0011d998a73383eb94abed2715af0/src/lerobot/scripts/lerobot_record.py#L552-L571) speichert Episoden explizit. Ein gespeicherter Aktionswert ist kein unabhängiger Nachweis, dass das beobachtete Ziel erreicht wurde.
- **Speichern:** [LeRobotDataset v3](https://github.com/huggingface/lerobot/blob/410c095eacc0011d998a73383eb94abed2715af0/docs/source/lerobot-dataset-v3.mdx#L53-L84) speichert Zustände, Aktionen und Zeitbezug in Parquet und Kamerabilder im beschriebenen Videopfad in MP4. Mehrere Episoden teilen sich Dateien; Metadaten rekonstruieren die Grenzen. Eine Dateigrenze ist keine Episodengrenze. Das Datenformat v3 ist nicht die Paketversion v0.7.0.
- **Wiedergeben:** Der [Replay-Code](https://github.com/huggingface/lerobot/blob/410c095eacc0011d998a73383eb94abed2715af0/src/lerobot/scripts/lerobot_replay.py#L106-L153) liest die selektierte Episode, verwendet deren Bildrate, verarbeitet die gespeicherte Aktion zusammen mit einer aktuellen Beobachtung und ruft `robot.send_action` auf. Das ist **kein reiner Viewer** und keine neue Vorhersage des Modells. Bei realer Hardware löst die Wiedergabe Aktorik aus; für eine bloße Sichtprüfung die [Dataset-Visualisierung](https://huggingface.co/docs/lerobot/en/using_dataset_tools) verwenden.

## Übertragung: drei verschiedene Tests

| Modus | Was läuft? | Was ist damit belegt? |
| --- | --- | --- |
| Offline-Replay | Aufgezeichnete Ereignisse gegen Reihenfolge, Versionsbindung und Zustandsübergänge prüfen. Keine echten Toolaufrufe. | Der Prüfer erkennt Abweichungen in bekannten Folgen. Kein Nachweis neuer Modellentscheidungen. |
| Neuer Modelllauf | Identische Ausgangsdaten, Modell und Tool-Verträge versionieren; Modell neu entscheiden lassen, Tools nur gegen synthetische Adapter. | Verhalten in beobachteten Szenarien einschließlich neuer Pfade. Kein Nachweis eines produktiven Effekts. |
| Effektprüfung | Autorisierter Lauf im ausdrücklich freigegebenen Ziel; Zielzustand separat lesen und gegen Vorbedingung und erwartete Änderung prüfen. | Die beobachtete fachliche Änderung im geprüften Ziel, nicht nur eine Erfolgsmeldung. |

**Empfehlung für .NET:** Klein anfangen: ein versioniertes JSONL-Fixture je Fall und eine Runner-Schnittstelle mit ausschließlich lesendem Zielprüfer oder Fake. Pro Episode genügen zunächst Fall-ID, Daten-/Tool-Vertragsrevision, Sequenz und strukturierte Ereignisse: Beobachtung oder Referenz, Aktionsvorschlag, Freigabeentscheidung, Tool-Ergebnis, unabhängig erfasster Zielzustand. Beim echten Vergleich zusätzlich Modell-/Promptrevision und Ausgangszustand erfassen. Ein aus Telemetrie abgeleiteter Datensatz braucht bewusst gewählte Aufbewahrung, Zugriff und Redaktion; keine Zugangsdaten, vertraulichen Nutzlasten oder privaten Dokumente als Fixture. [OpenTelemetrys Tool-Spans](https://github.com/open-telemetry/semantic-conventions-genai/blob/main/docs/gen-ai/execute-tool.md) helfen bei der Laufzeitdiagnose; Sampling oder ein grüner Span ersetzen kein vollständiges Fixture oder fachliches Abnahmekriterium.

**Grenze bekannter Folgen:** Ross, Gordon und Bagnell zeigen im [DAgger-Paper](https://proceedings.mlr.press/v15/ross11a.html), warum bei sequenziellen Entscheidungen die nächste Beobachtung von früheren Aktionen abhängt. Übertragung auf Softwareagenten: Ein Agent, der anders entscheidet, landet in neuen Zuständen. Ein grünes Replay aus bestehenden Traces deckt diese Zustände nicht ab. Deshalb den Offline-Test mit neuen Modellläufen und getrennten Testfällen für Abbrüche, Ablehnungen und ausbleibende Effekte ergänzen. Das Paper ist kein Wirksamkeitsnachweis für diese Agentenarchitektur.

## Synthetische Probe ohne Roboter oder Agentenframework

Ein rein lokaler Prüfer mit fünf vollständigen oder absichtlich fehlerhaften Ereignisfolgen und lesendem Fake-Ziel. **Ausgeführt: 5/5 Testfälle wie erwartet.** Besonders wichtig: Eine registrierte Tool-Erfolgsmeldung ohne passenden Zielzustand wurde nicht akzeptiert. Die Probe belegt weder reale Freigaben noch Idempotenz oder Ausfallsicherheit; die stark vereinfachte Folge steht für genau eine Operation in einem isolierten Ausgangszustand.

```javascript
function replay(events, expectedRevision, readTarget) {
  let proposed = false, allowed = false, finished = false;
  for (const e of events) {
    if (e.revision !== expectedRevision) return false;
    if (e.type === "proposed" && !proposed && !finished) proposed = true;
    else if (e.type === "allowed" && proposed && !allowed && !finished) allowed = true;
    else if (e.type === "tool-ok" && allowed && !finished) finished = true;
    else return false;
  }
  return finished && readTarget() === "expected";
}

const v = "fixture-v1";
const events = ["proposed", "allowed", "tool-ok"].map(type => ({type, revision: v}));
const fixtures = [
  ["passend", events, v, "expected", true],
  ["Erfolgsantwort ohne Effekt", events, v, "missing", false],
  ["fehlende Freigabe", events.filter(e => e.type !== "allowed"), v, "expected", false],
  ["falsche Reihenfolge", [events[1], events[0], events[2]], v, "expected", false],
  ["falscher Datenstand", events, "fixture-v2", "expected", false],
];
const results = fixtures.map(([name, ev, rev, state, expected]) => ({
  name, pass: replay(ev, rev, () => state) === expected
}));
if (results.some(r => !r.pass)) throw new Error(JSON.stringify(results));
console.table(results);
```

LeRobot und PyTorch wurden nicht installiert; keine Robotik-Hardware, Simulation, Policy, GPU, externen Schreiboperationen oder Modelldurchläufe getestet. **Entscheidung:** Das Episodenprinzip übernehmen, das Robotikframework nicht in Agentenprojekte einbauen. Für einen ersten Regressionstest sind eine gute synthetische Folge und ein Gegenbeispiel wertvoller als ein vollständiger Chat-Export.

## Weiterführend und Quellen

- [Technisches Handbuch 11.4: Observability](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/04_Observability.md) und [11.5: Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md): strukturierte Korrelation und getrennte Eval-Dimensionen; die drei Replay-Modi sind die Vertiefung hier.
- [Agenten-Evals mit .NET](agenten-evals-tracing-dotnet.md) und [Tool-Ergebnis, Run und Effekt](smolagents-run-und-effektnachweis.md).
- [Datenrevision und Streaming-Replay](../dotnet/datensatz-revision-und-streaming-replay.md) und [Hugging-Face-Werkzeuglandkarte](../lokal/hugging-face-werkzeuglandkarte.md).
- Primärquellen: [LeRobot v0.7.0](https://github.com/huggingface/lerobot/releases/tag/v0.7.0), [LeRobotDataset v3](https://github.com/huggingface/lerobot/blob/410c095eacc0011d998a73383eb94abed2715af0/docs/source/lerobot-dataset-v3.mdx), [Replay-Code](https://github.com/huggingface/lerobot/blob/410c095eacc0011d998a73383eb94abed2715af0/src/lerobot/scripts/lerobot_replay.py), [OpenTelemetry Tool-Span](https://github.com/open-telemetry/semantic-conventions-genai/blob/main/docs/gen-ai/execute-tool.md), [Ross et al., 2011](https://proceedings.mlr.press/v15/ross11a.html).
