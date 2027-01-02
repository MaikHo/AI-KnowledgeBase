# SQLite-Authorizer beim erneuten Ausführen

Dieser isolierte Prüffall verwendet ausschließlich eine In-Memory-Datenbank mit dem künstlichen Wert 41. Der Hostzustand wechselt nach dem ersten erfolgreich abgeschlossenen Lesen von erlaubt zu abgelehnt. Der Callback prüft nur Lesezugriffe auf t.id und zählt diese; alle anderen Operationen werden für diese kleine Probe zugelassen. Das ist keine SQL-Sandbox.

## Voraussetzungen und Ausführung

Aus diesem Verzeichnis mit Python 3.12 und .NET 10:

```sh
python3 probe.py
dotnet restore csharp --locked-mode
dotnet run --project csharp --no-restore -c Release
```

Die üblichen Ausgaben müssen jeweils mit [expected.txt](expected.txt) übereinstimmen. Die native SQLite-Version wird getrennt auf stderr gemeldet. Getestet: Python 3.12.16/SQLite 3.55.0 und .NET SDK 10.0.404/Runtime 10.0.15 mit Microsoft.Data.Sqlite 10.0.15/SQLitePCLRaw 2.1.13/SQLite 3.53.3 unter Linux x64.

- Python: explizite Verbindung mit 16 Cache-Einträgen bzw. 0.
- C#: wiederverwendeter SqliteCommand bzw. neuer Command; der SQLitePCLRaw-Authorizer wird auf genau dem geöffneten Handle registriert. Pooling ist deaktiviert.
- Der erste Lesevorgang wird vollständig konsumiert, bevor sich der Policy-Zustand ändert. Eine andere SQL-Zeichenfolge und im Gegenprofil die neue Vorbereitung sind getrennte Kontrollen. Erneute Registrierung erfolgt nur nach abgeschlossenem Statement, nicht mitten in der Ausführung.

Die aufgezeichneten Callback-Zählungen beziehen sich auf die konkrete Spalte t.id, nicht auf alle Authorizer-Aktionscodes. Eine Anwendung muss die aktuelle fachliche Freigabe vor jeder Ausführung und Ausgabe separat prüfen. Der Test belegt weder verlässlichen Widerruf laufender Reader noch Datenbank-, Benutzer-, Mandanten-, Netzwerk- oder MCP-Isolation.

[Einordnung und Originalquellen](../../wissen/mcp/dotnet-mcp-servervorlage-und-autorisierung.md#praxisprobe-ein-vorbereitetes-statement-ist-keine-erneute-fachfreigabe).
