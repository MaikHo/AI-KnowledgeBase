# OpenCode 2.6.7: Instruktionsaufnahme als begrenzte Zustandsprobe

Ein kleines unabhängiges Modell des Auswahlpfades für genau ein tieferes Verzeichnis. Es startet nicht OpenCode und verwendet keine privaten oder produktiven Dateien. Die Eingaben und das vorher festgelegte Orakel sind in `cases.json` und `expected.txt`. Beide Varianten erzeugen ausschließlich eigene synthetische temporäre Dateien, lesen maximal 524.289 Bytes und räumen ihre Dateien auf. "denied"/"unavailable" sind bewusst eingespeiste Ausgänge, keine echten Rechte-/I/O-Fehler.

## Start

Aus diesem Verzeichnis mit Python 3.12 bzw. .NET 10 SDK:

```sh
python3 probe.py
dotnet restore csharp/Probe.csproj --locked-mode
dotnet run --project csharp/Probe.csproj --no-restore -c Release -- .
```

Elf gleiche Zeilen müssen erscheinen. Jede Zeile hat Fall-ID, neu ausgewählten Inhalt (oder none/unavailable) und die im Modell verbleibenden Markierungen. Eine Abweichung vom Orakel führt zum Fehler. Die Markierungen sind bewusst synthetische Eingaben, keine echten OpenCode-Sessioneinträge. Bei direktem Read wird nur die zusätzliche Instruktions-Discovery modelliert, nicht die direkte Tool-Rückgabe. Nach dem simulierten Wegfall einer Markierung wird sie im nächsten Fall nicht verwendet; eine echte Kompaktierung findet nicht statt.

## Quellen und Grenzen

- [OpenCode v2.6.7, SessionInstructions](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/session/instructions.ts#L56-L112)
- [Pfadbasierte Deduplikation](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/src/session/instructions.ts#L187-L215)
- [Originaltest der verschachtelten Discovery](https://github.com/anomalyco/opencode/blob/e78283a2217c8c7501c5b45a4687ab1781f8e8c2/packages/core/test/session-instructions.test.ts#L147-L354)
- [Einordnung im bestehenden Artikel](../../wissen/agentic/coding-harness-erinnerung-nachweis-freigabe.md#opencode-267-agentsmd-auf-der-platte-ist-nicht-automatisch-aktueller-modellkontext)

Kein OpenCode-CLI, Modell, echte DB, Privilegienwechsel, Remote-Maschine oder paralleles I/O. Der gepinnte Originalcode setzt Kontextpfad und Fehlerausgänge in einem umfassenderen Host um und liest Kandidaten parallel. Die zwei Modelle reproduzieren nur den resultierenden begrenzten Vertrag; sie sind keine Reimplementierung des vollständigen Hosts.
