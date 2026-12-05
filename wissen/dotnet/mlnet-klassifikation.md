---
title: "Machine Learning in C#: Ein Klassifikator mit ML.NET"
kind: guide
updated: 2026-12-05
tags: [dotnet, csharp, machine-learning, mlnet, classification, evaluation]
---

# Machine Learning in C#: Ein Klassifikator mit ML.NET

**Kurzurteil:** Für strukturierte Daten und ein klar definiertes Ziel würde ich in C# mit einem kleinen ML.NET-Modell anfangen. Wenn eine fachliche Regel das Ergebnis schon zuverlässig bestimmt, bleibt die Regel einfacher. Das Modell in diesem Labor liefert einen **Prüfhinweis**, keine Freigabe und keinen automatischen Eingriff.

## Was wird gelernt?

Eine fiktive Testjob-Überwachung entscheidet, ob ein Job vor der Ausführung besondere Aufmerksamkeit braucht. Eingaben: Anzahl der geänderten Dateien, bisherige Wiederholungen und Wartezeit. Das Label ist der spätere Störfall. Im Labor erzeugt ein Seed 2.000 synthetische Zeilen aus einer bekannten probabilistischen Beziehung. Die letzte Phase hat absichtlich eine höhere Grundrate. Keine echten Jobdaten, kein LLM, keine Cloud.

Die ML.NET-Pipeline bündelt drei Merkmale in `Features`, normalisiert sie und trainiert logistische Regression mit SDCA. **Nur** auf den ersten 1.200 Zeilen wird gefittet, einschließlich Normalisierung. Auf den nächsten 400 wird die Alarmgrenze gewählt; die letzten 400 werden erst danach ausgewertet. Das ist eine zeitlich geordnete Simulation, kein Nachweis echter Produktdrift.

- **Training:** Parameter lernen. Bei realen Jobs nur Daten verwenden, die zum Entscheidungszeitpunkt schon vorlagen. Wiederholungen, die erst nach dem Störfall bekannt sind, wären Data Leakage.
- **Validierung:** Grenzwerte von 0,05 bis 0,95 in 0,05er-Schritten prüfen. Unter den Kandidaten mit mindestens 45 % Precision und 15 Hinweisen den höchsten Recall wählen, bei Gleichstand höhere Precision, dann höhere Schwelle. Falls keiner genügt, kein Modellartefakt erzeugen.
- **Abschlusstest:** Die eingefrorene Schwelle genau einmal auf dem Test verwenden. Nicht nach Blick auf diesen Test weiter optimieren; für einen weiteren Auswahlzyklus ist ein neues, unangetastetes Holdout nötig. Bei wiederholten Jobs für dieselbe Anlage, denselben Kunden oder Auftrag zusätzlich Gruppen sauber trennen.

## Ausgeführtes Labor

[Projektdatei](../../beispiele/mlnet-klassifikation/MlNetLabor.csproj) · [C#-Quellcode](../../beispiele/mlnet-klassifikation/Program.cs) · [NuGet-Abhängigkeitslock](../../beispiele/mlnet-klassifikation/packages.lock.json).

```sh
cd beispiele/mlnet-klassifikation
dotnet restore --locked-mode
dotnet run -c Release --no-restore -- trainieren ./ausgabe-labor
dotnet run -c Release --no-restore -- vorhersagen ./ausgabe-labor
```

Der Artefaktordner muss für die erste Ausführung neu oder leer sein. Für den nächsten Trainingslauf einen neuen Ordner verwenden. NuGet wird zum erstmaligen Restore gebraucht; Training und Inferenz laufen lokal. `modell.zip` enthält die Pipeline inklusive Vorverarbeitung. `entscheidung.json` enthält die eingefrorene Schwelle, Schemafassung und SHA-256 des ZIPs. Das schützt beim Laden vor einem versehentlichen Mischen der Dateien, nicht vor einem Angreifer, der beide austauschen kann. Lade nur vertrauenswürdige Modelle. Für verlässliche Veröffentlichung in einem Mehrprozessbetrieb wäre ein atomarer Wechsel des aktiven Modellstands nötig; diese CLI setzt einen kooperativen Einzelbenutzer voraus.

**Gemessen am 05.12.2026:** .NET SDK 10.0.404, `Microsoft.ML` 5.0.0, Linux x64/CPU. Die Validierung wählte **0,30** (17 Treffer, 18 Fehlalarme, Precision 48,6 %, Recall 36,2 %). Der spätere Test enthielt 73 Störfälle:

| Methode auf denselben 400 Testfällen | Treffer | Fehlalarme | Übersehene Störfälle | Precision | Recall | Accuracy |
|---|---:|---:|---:|---:|---:|---:|
| Immer negativ: nie warnen | 0 | 0 | 73 | nicht definiert | 0 % | 81,8 % |
| ML.NET, Referenzschwelle 0,50 | 11 | 6 | 62 | 64,7 % | 15,1 % | 83,0 % |
| ML.NET, gewählte Schwelle 0,30 | 26 | 18 | 47 | 59,1 % | 35,6 % | 83,8 % |

Test-AUPRC = 0,497; ROC-AUC = 0,806. Der Abfall der Precision bei niedrigerer Schwelle ist hier der Preis für mehr gefundene Störfälle. Die meisten Störfälle werden weiterhin verpasst. **Für die Entscheidung interessanter als Accuracy:** 15 zusätzliche Treffer kosteten auf diesem Test 12 zusätzliche Fehlalarme. Ob sich das lohnt, hängt vom Prüfaufwand und der Folge eines versäumten Störfalls ab. Bei „nie warnen“ ist Precision mathematisch undefiniert; die kleine CLI verwendet dafür den numerischen Platzhalter 0.

Ein separater Prozess lud das Modell und meldete für zwei synthetische Proben 0,013 (kein Prüfhinweis) und 0,770 (Prüfhinweis). Im zweiten Lauf blieben Schwelle und gerundete Testmetriken gleich (auffälliger Score 0,773). Ein dritter Lauf nach der kleinen Änderung an der CLI-Fehlerbehandlung, mit unverändertem Lernverfahren und Seed, wählte ebenfalls 0,30, fand aber 29 statt 26 Störfälle und meldete 23 statt 18 Fehlalarme (auffälliger Score 0,804). In beiden Wiederholungen blieb die Einstufung der zwei Beispiele gleich. Die Ursache der Abweichung wurde nicht isoliert; der Seed allein ist keine Garantie für identische Modelle oder Metriken. Für Vergleiche Laufzeit, Parallelität und Wiederholungen mit erfassen. Überschreiben des Artefaktordners und Laden eines nachträglich veränderten Modells wurden abgewiesen. Das zeigt den Aufrufpfad, keine externe Kalibrierung. Die Resultate sind weder ein Vergleich mehrerer Lernverfahren noch erwartbare Betriebstrefferquoten. Keine GPU-, macOS- oder Windows-Ausführung in dieser Stichprobe.

## Welches Werkzeug wofür?

| Ziel | Mein Einstieg |
|---|---|
| Eigene tabellarische Daten in C# trainieren | **ML.NET.** Mit einem erklärbaren Baseline-Vergleich beginnen. Erst bei Bedarf weitere Trainer oder Modellkomplexität hinzufügen. |
| Bereits trainiertes Modell in einer .NET-App ausführen | **ONNX Runtime** prüfen. Das Exportformat allein garantiert keine Gleichheit: Vorverarbeitung, Eingabeschema, Operatoren und Vorhersagen gegen Referenzfälle testen. |
| Tiefes Netz in C# selbst trainieren und kontrollieren | **TorchSharp** untersuchen, wenn Tensoren, Gradienten und Modellarchitektur selbst Teil der Aufgabe sind. Native LibTorch-Abhängigkeiten machen Setup und Paketverteilung aufwändiger. |

**Übertrag auf Avalonia oder einen Orchestrator:** Modellartefakt getrennt vom UI- und Workflow-Code versionieren. Die App zeigt einen Score oder Hinweis; die Anwendung entscheidet, welche Folgeaktion fachlich zulässig ist. Die serielle Demo nutzt `PredictionEngine`, die laut Microsoft **nicht threadsicher** ist. Für Batchverarbeitung `Transform` einsetzen; für konkurrierende Einzelanfragen einen getrennten, dafür vorgesehenen Pool bzw. Instanzen mit klarer Lebensdauer prüfen. Beim nächsten Praxisfall zuerst eine Fachregel als zweite Baseline definieren, dann Fehlalarme, übersehene Fälle und Latenz gemeinsam auswerten.

## Primärquellen

- [Microsoft Learn: Trainieren und auswerten](https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/train-machine-learning-model-ml-net), [binäre Metriken](https://learn.microsoft.com/en-us/dotnet/machine-learning/resources/metrics) und [Modell speichern und laden](https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/save-load-machine-learning-models-ml-net).
- [NuGet: Microsoft.ML 5.0.0](https://www.nuget.org/packages/Microsoft.ML/5.0.0), [ML.NET-Lizenz](https://github.com/dotnet/machinelearning/blob/main/LICENSE) und [PredictionEngine-API](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.predictionengine-2).
- [ONNX Runtime: C#](https://onnxruntime.ai/docs/get-started/with-csharp.html) und [TorchSharp: Projekt und Runtime-Hinweise](https://github.com/dotnet/TorchSharp).
