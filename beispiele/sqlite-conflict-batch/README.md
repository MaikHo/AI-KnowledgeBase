# Konfliktmodi und Teiländerungen in SQLite

Die beiden Programme verwenden dieselben sieben synthetischen Profile. Jeder Fall legt eine eigene temporäre Datei an. Verbindung A schreibt und B liest ohne gehaltenen Snapshot. Die Tabelle enthält eine Zeile mit ID 1 und einem eindeutigen Schlüssel. In den expliziten Transaktionen wird zuerst ID 9 eingefügt. Danach folgt ein Mehrzeilen-INSERT mit IDs 2, 3 und 4; der Schlüssel von ID 3 kollidiert mit ID 1. Die SQL-Modi stammen ausschließlich aus der festen Testtabelle.

## Start

Aus diesem Verzeichnis:

```sh
python3 probe.py > python.txt
dotnet restore csharp/Probe.csproj --locked-mode
dotnet build csharp/Probe.csproj --no-restore -c Release
dotnet run --project csharp/Probe.csproj --no-restore --no-build -c Release > csharp.txt
diff -u expected.txt python.txt
diff -u expected.txt csharp.txt
```

Die SQLite-Version erscheint getrennt auf stderr. Ausgeführt am 02.01.2027: Linux x64, CPython 3.12.16/SQLite 3.55.0, .NET SDK 10.0.404/Runtime 10.0.15, Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3, Pooling aus. Drei Ausführungen je Profilgruppe mit identischer stdout SHA-256 `6a26c19d0d4b8cfabd24ecb4e280d9fbaa6c4b8b395b73b06876c4a94e920f8a`. Die 21 Ausgabezeilen prüfen exakte IDs, Fehlercode und den offenen Transaktionszustand. Die Reproduktionen enthalten keine Fremddaten, externen Effekte, Last oder Crash-Tests.

[Erklärung und Primärquellen](../../wissen/agentic/sqlite-claim-erst-nach-commit.md#praxisprobe-ein-constraint-fehler-beweist-keinen-unveränderten-stand)
