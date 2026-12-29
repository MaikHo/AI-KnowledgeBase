# JSON-Struktur und UTF-8-Dekodierung

Reine lokale Probe mit synthetischen Daten, ohne MCP-Server oder Modell.
Voraussetzungen: .NET 10 SDK und Python 3 (Standardbibliothek).
Aus diesem Verzeichnis:

```bash
dotnet build Probe.csproj -c Release -warnaserror
dotnet run --project Probe.csproj -c Release --no-build
python3 probe.py
```

Beide Programme prüfen sieben Fälle. Die .NET-Probe trennt die Annahme der
JSON-Struktur, den Zugriff auf einen String-Wert und die strikte UTF-8-Prüfung.
Die Python-Probe dekodiert die Bytes strikt vor dem JSON-Parser. Eine fehlende
oder nicht als String vorhandene Version ist weiterhin ein eigener
Protokollfehler; der UTF-8-Test allein prüft weder Schema noch Berechtigung.
