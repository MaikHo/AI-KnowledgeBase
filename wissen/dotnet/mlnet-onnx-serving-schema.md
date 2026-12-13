---
title: "ML.NET nach ONNX: Was darf das fertige Modell als Eingabe verlangen?"
kind: guide
updated: 2026-12-13
tags: [dotnet, mlnet, onnx, serving, testing]
description: "Ein C#-Labor trennt Trainingsschema, tatsächliche Ein- und Ausgaben des ONNX-Graphs und numerische Prüfung."
---

# ML.NET nach ONNX: Was darf das fertige Modell als Eingabe verlangen?

Beim Training steht in jeder Zeile das richtige Ergebnis, das `Label`. Im späteren Betrieb kennt die Anwendung dieses Ergebnis noch nicht: Das Modell soll es gerade vorhersagen. Darum muss das **Serving-Schema**, also der Eingabevertrag im Betrieb, ohne Trainingslabel auskommen.

## Direkt ausprobieren

Mit Git und .NET SDK 10.0.404. Der erste Restore braucht Zugang zu NuGet oder einen vollständigen Paketcache. Das [C#-Labor](../../beispiele/mlnet-onnx-export/README.md) erzeugt seine Trainingsdaten selbst und exportiert das Modell im Arbeitsspeicher.

```sh
git clone https://github.com/MaikHo/AI-KnowledgeBase.git
cd AI-KnowledgeBase/beispiele/mlnet-onnx-export
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet run -c Release --no-build
```

| Export | Was die ONNX-Runtime-Metadaten angeben |
| --- | --- |
| Trainingsschema, Ausgaben nicht eingeschränkt | `A`, `B` und `Label` als Eingänge; neben dem Ergebnis auch Zwischenausgaben. |
| Trainingsschema, Ausgaben explizit ausgewählt | Nur Klasse, Score und Wahrscheinlichkeit als Ausgaben. `Label` steht **weiterhin** in den Eingangsmetadaten. |
| Leere `IDataView` mit reinem Serving-Schema sowie ausgewählte Ausgaben | Eingänge nur `A` und `B`. Der bereits trainierte Transformer wird exportiert, ohne neu zu trainieren. |

Die Befunde lesen den **tatsächlich exportierten Graphen**, nicht bloß die C#-Klasse. Das Beispiel prüft zusätzlich dieselben vier Rohmerkmalsfälle in ML.NET und ONNX Runtime. Einer enthält `B = NaN`: Die trainierte Imputation muss in beiden Pfaden ausführbar sein. Die Referenz prüft gleiche Klassen und getrennte numerische Toleranzen für Score und Wahrscheinlichkeit.

**Gegenprobe:** Im dritten `ConvertToOnnx`-Aufruf in einer Kopie die leere `IDataView` wieder durch `training` ersetzen. Die Auswahl der Ausgaben bleibt unverändert. `SERVING-SCHEMA` muss fehlschlagen, weil der Eingang `Label` zurückkommt.

**Erneut ausgeführt am 09.12.2026:** Linux x64/CPU, .NET SDK 10.0.404, ML.NET 5.0.0, OnnxConverter 0.23.0 und ONNX Runtime 1.24.4. Locked Restore aus vorhandenem Cache, Release-Build ohne Warnungen und Fehler; Ausgabe bytegleich zur Referenz. Die Gegenprobe scheiterte am erwarteten Schema-Gate. Kein Lauf auf macOS, Windows oder GPU.

## Was du im eigenen Projekt getrennt abnehmen solltest

1. **Schema:** Welche Ein- und Ausgänge meldet das ausgelieferte Modell tatsächlich? Prüfe Namen, Typ und Form gegen eine explizite Liste. Die Ausgabeauswahl ersetzt keine Prüfung der Eingänge.
2. **Einheiten und Vorverarbeitung:** Schicke dieselben Rohmerkmale durch beide Pfade. Nimm bewusst einen Fall mit fehlendem Wert. Das Labor prüft Imputation und Skalierung, aber kein CSV-Parsing und keine fachlichen Einheiten.
3. **Entscheidung:** Ein erfolgreicher Format- und Zahlenvergleich schützt nicht automatisch vor einer unterschiedlichen Entscheidung an der [fachlichen Schwelle](mlnet-onnx-entscheidungsschwelle.md).

Nicht jeder ML.NET-Trainer oder Transformer ist nach ONNX exportierbar. Der Befund gilt für die getestete Pipeline und ihre Paketversionen.

## Modellwechsel: Dateiwächter und fachliche Freigabe trennen

**Quellenstand 13.12.2026, Microsoft.Extensions.ML 5.0.0:** Ein einzelner `PredictionEngine` ist [nicht threadsicher](https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/serve-model-web-api-ml-net). Beim Dateireload baut [PoolLoader](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.Extensions.ML/PoolLoader.cs) einen neuen Pool. [ReturnPredictionEngine](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.Extensions.ML/PredictionEnginePool.cs) ermittelt den Pool jedoch bei der Rückgabe erneut, und die [Rückgabepolicy](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.Extensions.ML/PredictionEnginePoolPolicy.cs) vergleicht keine Modellgeneration. Daraus ergibt sich ein mögliches Überlappen: Eine vor dem Reload ausgeliehene Engine kann nach dem Wechsel in den neuen Pool zurückgegeben werden. Auch der [komfortable Predict-Aufruf](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.Extensions.ML/PredictionEnginePoolExtensions.cs) nutzt diese Rückgabe. Das ist eine Ableitung aus dem Quellcode, kein beobachteter Laufzeitfehler und keine Aussage über spätere Versionen.

**Eigener Abnahmetest, nicht ausgeführt:** Zwei synthetische Modelle M1 und M2 liefern für dieselbe Eingabe unterscheidbare Werte. Eine M1-Engine ausleihen, bis zum nachgewiesenen M2-Poolwechsel halten und erst dann zurückgeben. Prüfen, ob anschließende Aufrufe noch M1 liefern. Eine nicht ladbare Datei darf die zuletzt freigegebene Generation nicht ablösen. Wenn ein strikter Versionswechsel gefordert ist, Empfehlung: Modell, Vorverarbeitung und Schwelle als validierten Satz aktivieren; pro Anfrage genau eine Generation binden und protokollieren. Alte Aufrufe dürfen auf ihrer Generation fertig werden, aber ihre Engine nicht in die neue zurückgeben. Das ist ein Betriebsvertrag für native ML.NET-Modelle; das obige ONNX-Schemalabor prüft ihn nicht.

## Quellen

- Microsoft: [Modelle speichern und nach ONNX exportieren](https://learn.microsoft.com/dotnet/machine-learning/how-to-guides/save-load-machine-learning-models-ml-net) und [ConvertToOnnx](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.onnxexportextensions.converttoonnx).
- [ONNX Runtime: InferenceSession](https://onnxruntime.ai/docs/api/csharp/api/Microsoft.ML.OnnxRuntime.InferenceSession.html) zur Laufzeitabfrage der Ein- und Ausgänge.
