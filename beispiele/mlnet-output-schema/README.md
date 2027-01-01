# ML.NET: fehlende Ausgabespalten in PredictionEngine und Pool

Zwei **reine synthetische** CopyColumns-Transformer mit unterschiedlichen Ausgabeschemas. Keine Trainingsdaten und kein trainiertes Klassifikationsmodell. `Probability` ist ein künstlicher Testwert; der Name bezeichnet hier keine tatsächlich kalibrierte Wahrscheinlichkeit.

Voraussetzung: .NET 10 SDK, beide gesperrten Projektdateien und ihre NuGet-Abhängigkeiten.

Aus diesem Verzeichnis:

```bash
dotnet restore v5/Probe.csproj --locked-mode
dotnet build v5/Probe.csproj -c Release --no-restore
dotnet run --project v5/Probe.csproj -c Release --no-build > result-v5.txt

dotnet restore v6/Probe.csproj --locked-mode
dotnet build v6/Probe.csproj -c Release --no-restore
dotnet run --project v6/Probe.csproj -c Release --no-build > result-v6.txt
diff -u expected.txt result-v5.txt
diff -u expected.txt result-v6.txt
```

Die beiden Projekte verwenden Microsoft.Extensions.ML 5.0.0 bzw. 6.0.0 mit entsprechendem Microsoft.ML-Paket. Sie teilen Program.cs. Der vollständige Transformer liefert Score=11 und Probability=0.75. Der unvollständige Transformer liefert Score, die Spalte Probability fehlt im ausgewiesenen Schema. Wir testen acht Inferenz-/Konstruktionsfälle nach zwei Schema-Assertions, einschließlich Strict-Fehler und positivem Pool-Lauf. Die Fehlerprüfungen erwarten den konkreten Exception-Typ und den Spaltennamen im Fehlertext. Bei einer Abweichung bricht das Programm ab; es genügt nicht, dass die Ausgabe nur syntaktisch gültig aussieht.

Der wiederverwendete DTO enthält zuerst den Wert des vollständigen Modells und wird danach mit dem unvollständigen Transformer an `Predict(ref)` übergeben. Er bleibt dieselbe Instanz. Das ist keine Testbehauptung eines Modellreloads. Der Pool wird mit einem statischen ModelLoader aufgebaut, nicht mit einem Datei- oder Netzwerk-Watcher.

Geprüft mit .NET SDK 10.0.404 / Runtime 10.0.15 unter Linux x64 am 01.01.2027, beide Locked-Release-Projekte 0 Warnungen/0 Fehler und je zwei abschließende lokale Läufe bytegleich. Keine ONNX-, native Windows/macOS-, echte Modell-, Parallelitäts-, HTTP-, Release- oder Latenzabnahme. Die Probe erklärt einen .NET-spezifischen DTO- und Poolvertrag, kein zusätzliches Python-Gegenstück nötig.

[Serving-Schema-Referenz](../../wissen/dotnet/mlnet-onnx-serving-schema.md)
