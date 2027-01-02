# SQLite-Savepoints und bestätigte Checkpoints

Vier getrennte temporäre Datenbanken, jeweils mit zwei physischen Verbindungen A/B. Die Fixtures verwenden ausschließlich künstliche IDs. Fremdschlüssel werden auf A explizit aktiviert, Python im SQLite-Autocommit-Modus (isolation_level=None), C# ohne Pooling und mit ausdrücklichen SQL-Transaktionsbefehlen statt dem ADO.NET-Transaktionsobjekt. B hält keine Lesetransaktion offen. Der native Autocommit-Status von A wird über Python in_transaction bzw. SQLitePCLRaw sqlite3_get_autocommit geprüft.

## Ausführen

Aus diesem Verzeichnis:

```bash
python3 probe.py > python.txt
dotnet restore csharp/Probe.csproj --locked-mode
dotnet build csharp/Probe.csproj --no-restore -c Release
dotnet run --project csharp/Probe.csproj --no-build -c Release > csharp.txt
diff -u expected.txt python.txt
diff -u expected.txt csharp.txt
```

SDK 10.0.404, Runtime 10.0.15, Microsoft.Data.Sqlite 10.0.15 mit SQLite 3.53.3; Python 3.12.16 mit SQLite 3.55.0. Versionsausgabe nach stderr, exakte erwartete stdout-Zeilen in expected.txt. Active=1 bedeutet nicht Autocommit; A/B sind die beobachteten Zeilenzahlen im geprüften Ledger (bei Deferred-FK in child). Keine Last-, Crash-, fsync-, echte Queue-, Treibervergleichs- oder externe Seiteneffektprüfung. Die SQLite-Kernversionen unterscheiden sich. Repository-Lizenz gilt für den eigenen Beispielcode.
