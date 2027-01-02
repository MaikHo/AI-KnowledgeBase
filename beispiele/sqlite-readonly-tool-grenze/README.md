# SQLite: Leseschutz und Funktionswirkung

Drei voneinander isolierte temporäre Datenbanken mit je zwei harmlosen numerischen Zeilen. Eine vom Host registrierte Funktion zählt Aufrufe ausschließlich im Arbeitsspeicher. Kein externes Ziel, kein frei eingegebener SQL-Text. Die Probe prüft sowohl die Datenwerte nach einem UPDATE-Versuch als auch die Wiederöffnung der Datei.

Vom Repository-Stamm:

```bash
python3 beispiele/sqlite-readonly-tool-grenze/probe.py
dotnet restore beispiele/sqlite-readonly-tool-grenze/csharp --locked-mode
dotnet run --project beispiele/sqlite-readonly-tool-grenze/csharp --no-restore -c Release
```

Python 3.12.16/SQLite 3.55.0, .NET SDK 10.0.404/Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3, Linux x64. Erwartete gemeinsame Standardausgabe: [expected.txt](expected.txt). Die .NET-Probe meldet die tatsächlich geladene SQLite-Version separat auf stderr und prüft zusätzlich die native Statement- und Datenbankklassifikation. Pooling ist ausgeschaltet. Je drei Wiederholungen, identische Standardausgabe, SHA-256 `93bd4433a1a211f6cf6402cb6738e8b34bb68c0ad4c8182b9c5c03d776cede8b`.

Keine Aussage zu einer vollständigen SQL-Sandbox, zu fremden SQL-Funktionen, VFS, Erweiterungen, Dateirechten, konkurrierenden Verbindungen, produktiven Daten, MCP-Laufzeit oder Modellverhalten. Der Callback ist absichtlich harmlos und hat keine Nebenwirkung außerhalb des Prozesses.
