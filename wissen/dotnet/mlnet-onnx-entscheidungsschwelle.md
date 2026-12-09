---
title: "ML.NET und ONNX: Fast gleicher Modellwert, andere Entscheidung"
kind: guide
updated: 2026-12-09
tags: [dotnet, mlnet, onnx, evaluation, threshold]
description: "Eine C#-Übung zeigt, warum die numerische Toleranz beim ONNX-Export die Fachentscheidung nicht absichert."
---

# ML.NET und ONNX: Fast gleicher Modellwert, andere Entscheidung

Nach einem Export nach ONNX stimmen die eingebaute Modellklasse und der angezeigte Score in beiden Runtimes überein. Trotzdem kann die Anwendung einmal einen Hinweis anzeigen und einmal nicht: Sie entscheidet anhand einer eigenen Schwelle auf Basis der **Wahrscheinlichkeit**. Diese unterscheidet sich im Labor minimal.

## Direkt ausprobieren

Mit Git und .NET SDK 10.0.404. Der erste Restore braucht Zugang zu NuGet oder einen vollständigen Paketcache. Das [Labor](../../beispiele/mlnet-onnx-export/README.md) trainiert auf synthetischen Daten und exportiert das Modell im Arbeitsspeicher. Es braucht keinen Modellserver und keine echte Akte.

```sh
git clone https://github.com/MaikHo/AI-KnowledgeBase.git
cd AI-KnowledgeBase/beispiele/mlnet-onnx-export
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet run -c Release --no-build
```

| Gleiche Eingabe, zwei Runtimes | ML.NET | ONNX Runtime |
| --- | ---: | ---: |
| Angezeigte Wahrscheinlichkeit | 0,8866599 | 0,88665986 |
| Hinweis bei `p >= 0,8866599` | Ja | Nein |
| Einordnung im künstlichen Prüfband von ±10⁻⁶ um die Schwelle | `Review` | `Review` |

Die Differenz von ca. **5,96 × 10⁻⁸** liegt innerhalb der numerischen Prüftoleranz von **10⁻⁶**. Trotzdem fällt nur einer der Werte bei der Regel `>=` auf die Hinweisseite. Der Test wählt die Schwelle **absichtlich nach Sichtung** der beiden Werte. Das zeigt, dass der Grenzfall möglich ist, sagt aber nicht, wie oft er bei einer fachlich festgelegten Schwelle vorkommt.

**Gegenprobe:** Ändere in einer Kopie die einfache Hinweisschwelle von `>=` zu `>`. Der Fall genau auf der festen Testschwelle 0,5 muss fehlschlagen. Der Test prüft außerdem den nächstkleineren und nächstgrößeren darstellbaren `float`, klare Fälle außerhalb des Prüfbandes und ungültige Wahrscheinlichkeiten. [Referenzausgabe](../../beispiele/mlnet-onnx-export/erwartet.txt).

**Erneut ausgeführt am 09.12.2026:** Linux x64/CPU, .NET SDK 10.0.404, ML.NET 5.0.0, OnnxConverter 0.23.0, ONNX Runtime 1.24.4. Locked Restore, Release-Build ohne Warnungen und Fehler, Ausgabe bytegleich zur Referenz. Die Gegenprobe scheiterte am erwarteten `EXACT-COMPARATOR`.

## Was du im eigenen Projekt getrennt abnehmen solltest

1. **Numerik:** Sind die Ausgaben innerhalb der vorab festgelegten Toleranz?
2. **Fachliche Entscheidung:** Erzeugen dieselben Rohmerkmale in beiden Umgebungen denselben Status? Prüfe besonders die Schwelle selbst und beide Seiten davon.
3. **Prüfaufwand:** Ein zusätzlicher Status `Review` ist eine fachliche Entscheidung. Ein breiteres Band kann mehr manuelle Arbeit erzeugen. Das Band aus dem Labor ist keine Empfehlung für reale Daten.

Modellartefakt, Eingabevertrag und Entscheidungsregel zusammen versionieren. Ein korrekter Export ersetzt weder die [Prüfung der Eingabedaten und des Trainingssplits](mlnet-gruppensplit-vorverarbeitung.md) noch die fachliche Abnahme auf der vorgesehenen Zielplattform. Das Labor prüft Linux x64 auf CPU, keine GPU- oder Qualitätsfreigabe.

## Quellen

- Microsoft: [ML.NET-Modelle speichern und nach ONNX exportieren](https://learn.microsoft.com/dotnet/machine-learning/how-to-guides/save-load-machine-learning-models-ml-net) und [MathF.BitIncrement](https://learn.microsoft.com/en-us/dotnet/api/system.mathf.bitincrement?view=net-10.0), geprüft am 09.12.2026.
- [Technisches Handbuch, Kapitel 9.2: Architekturplanung](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/02_Architekturplanung.md) zur Trennung fachlicher Entscheidung und technischer Implementierung.
