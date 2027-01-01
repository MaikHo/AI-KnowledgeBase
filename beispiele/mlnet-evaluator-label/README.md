# ML.NET: Score-Schwelle und tatsächliches PredictedLabel

Sechs künstliche Tabellen ohne Training, echte `Microsoft.ML` 6.0.0-API (`EvaluateNonCalibrated` und `Evaluate`), plus eine davon unabhängige Python-Formelreferenz. `PredictedLabel` ist absichtlich teilweise widersprüchlich zu `Score`; `Probability` wird in einer weiteren Negativkontrolle isoliert invertiert. Die Python-Referenz bildet die geprüfte Rohscore-Regel `Score > 0`, ROC-AUC als paarweisen Rangvergleich und logarithmischen Verlust in Basis 2 nach, nicht die gesamte Bibliothek. Kein Modellserver, keine echten Daten.

Voraussetzungen: .NET SDK 10.0.404, Python 3.12.16; NuGet-Verbindung oder vorhandener Cache. Vom Beispielordner:

```sh
dotnet restore csharp --locked-mode
dotnet build csharp -c Release --no-restore -warnaserror
dotnet run --project csharp -c Release --no-build > csharp.txt
python3 probe.py > python.txt
diff -u expected.txt csharp.txt
diff -u expected.txt python.txt
```

Alle vier Ausgaben der ersten zwei Läufe waren bytegleich, SHA256 `d20d36cb9cb8c979e1fd17b99eb8cf391ddafe5e91acedabc0164fab59878f9f`. Der C#-Code prüft erwartete Accuracy/AUC sowie modellunabhängige Confusion-Metriken und LogLoss. Die Python-Ausgabe ist eine unabhängige Zahlenreferenz, keine scikit-learn-Messung. Lizenz des eigenen Beispiels siehe Repository-Lizenz; ML.NET-Paket und eigene Abhängigkeiten siehe Lock und jeweilige NuGet-Nachweise.

## Metriken und Auswertungsabdeckung

Zweite, unabhängige Probe mit neun Varianten in `coverage-cases.json`. Die vier Basiszeilen sind perfekt trennbar. Eine zusätzliche künstliche Zeile je Variante macht sichtbar, dass nichtendliche Scores aus der Confusion Matrix fallen und Probability-Grenzfälle den LogLoss ändern können, ohne die Accuracy entsprechend zu ändern. Kein Training oder Modellserver. Die separate Host-Formatprüfung verlangt endlichen Score, endliche Probability zwischen 0 und 1. Sie lässt formal gültige 0/1 zu, verlangt aber zusätzlich ein eigenes Kennzahlengate.

```sh
dotnet restore coverage-csharp --locked-mode
dotnet build coverage-csharp -c Release --no-restore -warnaserror
dotnet run --project coverage-csharp -c Release --no-build -- coverage-cases.json > coverage-csharp.txt
python3 coverage-reference.py > coverage-python.txt
diff -u coverage-expected.txt coverage-csharp.txt
diff -u coverage-expected.txt coverage-python.txt
```

Erwartete Ausgabe SHA256 `418020e4371f9af20523a63e4c2acb7ab01a8af96adee40e7ea4f4accc2a23bb`, Linux x64, ML.NET 6.0.0, SDK 10.0.404 / Runtime 10.0.15 und Python 3.12.16. Der Python-Rechenweg ist eine unabhängige Formelreferenz zu dieser Fixture, keine SDK-Messung. [Einordnung und Grenzen](../../wissen/dotnet/mlnet-klassifikation.md#praxisprobe-perfekte-accuracy-kann-ungültige-zeilen-ausblenden).
