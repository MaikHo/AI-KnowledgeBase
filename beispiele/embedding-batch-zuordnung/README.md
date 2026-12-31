# Embedding-Batch und Eingabezuordnung

Keine Pakete, Gewichte, Netzwerkverbindungen oder echten Daten. Aus dem Repository-Stamm:

```sh
python3 beispiele/embedding-batch-zuordnung/probe.py
dotnet restore beispiele/embedding-batch-zuordnung/Probe.csproj --locked-mode
dotnet run --no-restore -c Release --project beispiele/embedding-batch-zuordnung/Probe.csproj
```

Die gemeinsame Fixture `cases.json` enthält genau 16 Fälle mit 2D-Vektoren und erwarteten Zuordnungen oder `reject`. Zusätzlich wird der falsch zuordnende Zip-Fall ausdrücklich ausgeführt. Beide Programme prüfen die erwarteten Ergebnisse selbst; die Ausgabe ist in `expected.txt` festgehalten. A/B steht für unveränderliche Eingabe-IDs. Ein vertrauenswürdiger Host wählt den Vertragsmodus, nicht das Modell oder die Antwort. Die native Positionsvariante kann eine falsch sortierte Antwort nicht selbst erkennen. Die indizierte Variante ordnet nach vollständigen eindeutigen Indizes zu und gibt erst danach das Batch zurück. Basisdekodierung und endliche Nicht-Null-Float32-Werte gehören zur kleinen Test-Policy, nicht zu einem allgemeinen interoperablen JSON/Base64-Validator. Die Fixture prüft weder Modellqualität, Provider-SDK, HTTP noch atomare Datenbank-/Index-Schreibvorgänge.
