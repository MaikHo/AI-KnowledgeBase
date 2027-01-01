# FTS5: SQL-Parameter und Suchausdruck getrennt prüfen

Voraussetzungen: Python 3 mit eingebautem sqlite3 und FTS5, .NET 10 SDK und NuGet-Zugang oder vollständiger Paketcache. Die .NET-Version verwendet das gesperrte Paket Microsoft.Data.Sqlite 10.0.15. Beide Programme erstellen zehn rein künstliche Zeilen in einer neuen In-Memory-Datenbank (FTS5 `unicode61`), verwenden dieselben 16 Fälle und Sollwerte aus `cases.json` und binden **jede** Eingabe als SQL-Parameter. Der Modus `literal` setzt zusätzlich eine FTS5-Phrase um den Text und verdoppelt enthaltene Anführungszeichen. Kein direkter SQL-Zusammenbau mit Kundeneingaben.

```bash
python3 probe.py > python.txt
diff -u expected.txt python.txt
dotnet restore csharp/Probe.csproj --locked-mode
dotnet build csharp/Probe.csproj -c Release --no-restore -warnaserror
dotnet run --project csharp/Probe.csproj -c Release --no-build -- cases.json > csharp.txt
diff -u expected.txt csharp.txt
```

Vor und nach der Probe sind zehn Zeilen vorhanden. Die Ausgabe protokolliert nur geordnete Row-IDs und den tatsächlichen Fehlercode `SQLITE_ERROR` (1); keine exakten Fehlertexte oder Wahrscheinlichkeiten. SQLite-Version wird getrennt auf stderr gemeldet. Die getesteten Adapter waren Python 3.12.16/SQLite 3.55.0 und .NET 10.0.15/Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3 auf Linux x64. Es handelt sich um synthetische Suchsyntax-/Tokenisierungsfälle, nicht um einen allgemeinen Sicherheits-, Last-, Zugriffs- oder Datenintegritätsnachweis.

[Hybrid Search und Chunking](../../wissen/rag/chunking-und-hybrid-search.md)
