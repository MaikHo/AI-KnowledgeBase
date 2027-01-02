# ML.NET: Mean-Imputation, Missing-Indikator und finite Werte

Voraussetzungen: .NET SDK 10.0.404, Python 3.12 und NuGet-Zugang oder vollständiger Paketcache. Zwei gesperrte Paketprofile (Microsoft.ML 5.0.0 und 6.0.0) nutzen dasselbe Programm. Es werden ausschließlich künstliche Daten verwendet, kein Klassifikator oder Server.

```bash
for v in v5 v6; do
  dotnet restore "$v/Probe.csproj" --locked-mode || exit 1
  dotnet build "$v/Probe.csproj" -c Release --no-restore -warnaserror || exit 1
  dotnet run --project "$v/Probe.csproj" -c Release --no-build > "result-$v.txt" || exit 1
  diff -u expected.txt "result-$v.txt" || exit 1
done
python3 contract.py > result-python.txt
diff -u expected-python.txt result-python.txt
```

Der ML.NET-Test fittet pro Profil einen eigenen Transform und nutzt jeweils denselben separaten Testvektor. Der Indikator wird auf dem Rohwert berechnet. Vier Skalarprofile zeigen das unterschiedliche Verhalten von Fit, Transform und Gültigkeitsprüfung; ein Vektorprofil prüft `imputeBySlot: true`. Die Nichtendlichen im Training werden beim Mittelwert ausgeschlossen, der Transform ersetzt aber nur NaN. Bei ausschließlich nichtendlichen Trainingswerten wird 0 verwendet; beim Fit aus zwei echten Nullen entsteht ebenfalls 0. Die Python-Referenz modelliert eine **eigene strengere Host-Policy**: mindestens ein finiter Trainingswert, NaN darf ersetzt werden, Infinity wird abgelehnt. Sie bildet nicht die ML.NET-Implementierung nach.

Geprüft 02.01.2027, SDK 10.0.404/Runtime 10.0.15, Linux x64; Python 3.12.16. Kein Klassifikator, ONNX-Export, produktiver Datensatz, Lasttest oder Native-Test. [Artikel](../../wissen/dotnet/mlnet-gruppensplit-vorverarbeitung.md).
