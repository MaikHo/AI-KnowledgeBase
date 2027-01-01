# ML.NET: Score-Slots sind modellgebundene Metadaten

Voraussetzungen: .NET 10 SDK und NuGet-Zugang oder vollständiger Paketcache. Die beiden Projekte verwenden die gesperrten Paketprofile Microsoft.Extensions.ML / Microsoft.ML 5.0.0 und 6.0.0. `Program.cs` erzeugt 60 künstliche Trainingszeilen (20 Wiederholungen von drei orthogonalen Merkmalsvektoren) und drei Kontrollzeilen. Es trainiert jeweils einen SDCA-Maximum-Entropy-Klassifikator (`seed: 17`, ein Thread, maximal 50 Iterationen), liest tatsächliche `PredictedLabel`-KeyValues und `Score`-SlotNames, vergleicht den eindeutigen Argmax mit dem einsbasierten Schlüssel und dekodiert den Wert. Andere Modelle, Probabilitätskalibrierung, Generalisierung und Performance sind nicht Gegenstand der Probe.

```bash
for v in v5 v6; do
  dotnet restore "$v/Probe.csproj" --locked-mode || exit 1
  dotnet build "$v/Probe.csproj" -c Release --no-restore -warnaserror || exit 1
  dotnet run --project "$v/Probe.csproj" -c Release --no-build > "result-$v.txt" || exit 1
  diff -u expected.txt "result-$v.txt" || exit 1
done
```

Das falsche, aus Profil A zwischengespeicherte Label-Array ist eine absichtliche Negativkontrolle (`stale-A`), nicht eine empfohlene Dekodierung. Durch `keyData` kann ein getrenntes, einkolumniges Vokabular festgelegt werden; die zwei Spalten enthaltende Trainingssicht ist hierfür im geprüften API-Vertrag nicht zulässig. Save/Load nutzt nur MemoryStream. Geprüft 01.01.2027, SDK 10.0.404 / Runtime 10.0.15, Linux x64; keine echten Daten, kein Pool, ONNX, HTTP, Dateisystem- oder Produktionsnachweis. Ausgaben protokollieren nur Mapping und Klassenentscheidungen, nicht exakte Score-Beträge.

[Serving-Schema und Modellwechsel](../../wissen/dotnet/mlnet-onnx-serving-schema.md)
