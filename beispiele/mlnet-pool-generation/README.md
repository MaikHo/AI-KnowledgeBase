# ML.NET: alte Engine über einen Modellwechsel halten

Synthetische Diagnose für zwei **native ML.NET** Paketstände, kein ONNX-Modell, keine produktiven Daten. Beide Projekte kompilieren dieselbe Program.cs mit der jeweils festgelegten Microsoft.Extensions.ML-Version. .NET 10 SDK erforderlich; NuGet-Restore nutzt die mitgelieferten Lockdateien.

Vom Verzeichnis dieses Beispiels:

```bash
dotnet restore v5/Probe.csproj --locked-mode
dotnet run --project v5/Probe.csproj -c Release --no-restore -- 5
dotnet restore v6/Probe.csproj --locked-mode
dotnet run --project v6/Probe.csproj -c Release --no-restore -- 6
```

Der Argumentwert ist der erwartete **Paket-Profilstand**, nicht die AssemblyVersion (beide Pakete melden 1.0.0.0). Das Programm bricht ab, wenn Vorhersage oder Objektidentität nicht den Erwartungen entsprechen. Der kontrollierte ModelLoader ersetzt die Datei-Watcher-Quelle; der tatsächlich ausgeführte Pool, PredictionEngine und CopyColumns-Transformer stammen aus den jeweiligen NuGet-Paketen.

| Kontrollpunkt | 5.0.0 | 6.0.0 |
| --- | --- | --- |
| initial engine | 11 | 11 |
| new generation before old return | 22 | 22 |
| generation after old return | 11 | 22 |
| old engine reused | True | False |

Der endgültige Locked-Release-Versuch wurde je Paket dreimal mit identischem Ergebnis ausgeführt, beide Builds 0 Warnungen und 0 Fehler. Die alte Engine bleibt ausgeliehen, während eine neue Engine bereits M2 bestätigt. Letztere bleibt bis zur dritten Ausleihe ausgeliehen. Dadurch kann eine freie neue Engine die alte Rückgabe nicht verdecken. Zwei einfache Transformer, keine Statistik oder Leistungszahl. Kein echter Dateiwechsel, keine parallele Vorhersage im laufenden Modell, keine Prüfung der Entsorgung eines IDisposable-Modells; Linux x64, SDK 10.0.404. Siehe [Fachartikel](../../wissen/dotnet/mlnet-onnx-serving-schema.md#praxisprobe-mlnet-6-gibt-engines-an-ihre-ursprungsgeneration-zurück).
