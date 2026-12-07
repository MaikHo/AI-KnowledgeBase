# ML.NET → ONNX: Serving-Schema prüfen

Das Labor trainiert mit synthetischen Daten und exportiert das Modell im Arbeitsspeicher. Es speichert keine Trainingsdaten und benötigt weder Modell-Download noch Dienst. Befund und Grenzen stehen im [Artikel](../../wissen/dotnet/mlnet-klassifikation.md#praxisprobe-mlnet-onnx-export-ohne-trainingslabel).

```sh
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet run -c Release --no-build
```

Referenz: Linux x64, CPU, .NET SDK 10.0.404. [Sollausgabe](erwartet.txt) dokumentiert einen Lauf auf dieser Umgebung. Der Test im Programm prüft numerische Toleranzen, nicht bitgenaue Float-Gleichheit auf anderen Plattformen. Negativkontrollen: beim dritten Export wieder `training` als Eingabeschema verwenden (`SERVING-SCHEMA`) oder nur beim ONNX-Binding `A` um 2 erhöhen (`SERVING-PARITY`).
