# Unicode-Escapes über die tatsächliche MCP-STDIO-Grenze

Voraussetzung: .NET 10 SDK und Python 3 (Linux, für den Pipe-Test mit select). NuGet-Version 2.4.1 ist bereits im bestehenden Projekt gelockt. Aus diesem Ordner:

```bash
dotnet restore --locked-mode
dotnet build -c Release --no-restore
python3 unicode_wire.py "$(command -v dotnet)" > unicode-wire-lauf.json
cmp unicode-wire-erwartet.json unicode-wire-lauf.json
python3 probe.py "$(command -v dotnet)"
python3 protokollmatrix.py "$(command -v dotnet)"
```

Der Python-Treiber erstellt pro Fall einen leeren temporären Ordner und startet den kleinen C#-SDK-Server mit STDIO. Er erhält vorbereitete rohe JSON-Argumente, sendet sie mit eindeutiger ID, prüft Antworten und sendet je Fall einen bekannten gültigen Folgeaufruf. Die JSON-Escapes bestehen sämtlich aus gültigen ASCII-Bytes. Der dritte Modus ist eine **optionale Testkonfiguration**; die feste Eintrittsmarke auf stderr enthält keinerlei Eingabedaten. Die vorhandenen beiden Proben und Protokollmodi bleiben unverändert.

24 assertierte Fälle (3 Varianten × 8 Eingaben), zwei byteidentische Ausführungen mit Linux x64, SDK 10.0.404 und ModelContextProtocol.Core 2.4.1 dokumentiert. Erwartete Datei SHA256 93d51242536c1ecae81dfaf5e5a9d75cd21f885e7ca773889299fbaeaa6c0dbf.

- Nicht dekodierbare Escapes in Wert/Schlüssel: JSON-RPC -32603 ohne Daten, erster strenger Guard-Aufruf nicht erreicht.
- Gültiges escaped NUL: der strengere Guard lehnt als fachliche Policy mit Tool-Fehler ab, die Baselines akzeptieren.
- Alle gültigen Folgeaufrufe erfolgreich; keine unerwarteten Diagnosen oder Änderungen am temporären Arbeitsordner.

[Auswertung und Quellen](../../wissen/mcp/protokoll-2026-07-28.md#praxisprobe-ein-tool-guard-kann-vor-seinem-aufruf-scheitern). Keine HTTP-, Modell-, Authentisierungs- oder Produktprüfung.
