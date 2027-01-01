# ML.NET: Kategoriezuordnung ist Teil des Modellvertrags

Voraussetzungen: .NET 10 SDK und NuGet-Zugang oder vollständiger Paketcache. Die beiden Projekte verwenden die gesperrten Paketprofile Microsoft.Extensions.ML / Microsoft.ML 5.0.0 und 6.0.0, ohne Pool oder Server aufzubauen. `Program.cs` erzeugt ausschließlich künstliche Textwerte und prüft acht Fälle mit tatsächlichen ML.NET-Transformationen. Das letzte Profil speichert und lädt den Transformer über einen MemoryStream. Keine trainierte Klassifikation, kein ONNX-Export, keine Konfidenzwerte.

```bash
for v in v5 v6; do
  dotnet restore "$v/Probe.csproj" --locked-mode || exit 1
  dotnet build "$v/Probe.csproj" -c Release --no-restore -warnaserror || exit 1
  dotnet run --project "$v/Probe.csproj" -c Release --no-build > "result-$v.txt" || exit 1
  diff -u expected.txt "result-$v.txt" || exit 1
done
```

Jede Zeile enthält die tatsächliche `KeyValues`-Annotation in ihrer Reihenfolge und fünf `Key:Decoded`-Paare für `amber`, `blue`, `zebra`, `other` und leeren Text. Die Erwartung wird im Programm explizit geprüft. `Key=0` repräsentiert keinen gültigen Kategorienindex. `<empty>` ist der Text des Testprotokolls für eine leere Rückwandlung. Der Schlüsselwert allein kann nicht zwischen unbekanntem, leerem oder beim Fit wegen des Limits nicht erfasstem Text unterscheiden.

Geprüft 01.01.2027, SDK 10.0.404 / Runtime 10.0.15, Linux x64; beide Profil-Ausgaben in zwei lokalen Läufen bytegleich. Die Probe erklärt eine konkrete ML.NET-API inklusive Metadaten; kein zweites künstliches Python-Modell nötig.

[Serving-Schema und Modellwechsel](../../wissen/dotnet/mlnet-onnx-serving-schema.md)
