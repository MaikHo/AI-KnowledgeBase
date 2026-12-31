# SQLite RETURNING und Commit

Das Labor benutzt ausschließlich zwei lokale SQLite-Verbindungen auf eine neue temporäre WAL-Datei pro Fall. Es führt **keinen** Auftrag aus. Es prüft, wann ein zweiter Leser die beiden Reservierungen zählen kann.

## Start

Python 3.12:

```sh
python3 beispiele/wiederanlauf/returning-commit/probe.py
```

C#/.NET 10 und der gesperrte Paketgraph Microsoft.Data.Sqlite 10.0.15:

```sh
dotnet restore beispiele/wiederanlauf/returning-commit/ReturningCommit.csproj --locked-mode
dotnet run --project beispiele/wiederanlauf/returning-commit/ReturningCommit.csproj -c Release --no-restore
```

Fünf Fälle: eine RETURNING-Zeile gelesen und eigener Commit versucht; beide Zeilen gelesen ohne explizites Ende; Abbruch des Lesens durch Close; offenes SELECT als Kontrollfall; Rollback. `read` und `remaining` sind Anzahlen, keine IDs. Die Rückgabereihenfolge wird nicht vorausgesetzt; beide IDs müssen verschieden sein. `witness` zählt den sichtbaren Eigentümer A über die zweite Verbindung ohne eigene gehaltene Lesetransaktion.

Erwartete Ausgaben für die tatsächlich geprüften Versionen in `expected-python.txt` und `expected-dotnet.txt`. Python-Timeout 0 und .NET DefaultTimeout 1 s dienen nur der kontrollierten Fehlerprobe; keine Empfehlung für Produktions-Timeouts. Die beiden SQLite-Versionen unterscheiden sich. Kein Lasttest, kein Prozessabsturz, keine externe Aktion oder dauerhafte Zustandsabnahme.

Originalquellen: [SQLite Transactions](https://www.sqlite.org/lang_transaction.html#implicit_versus_explicit_transactions), [RETURNING](https://www.sqlite.org/lang_returning.html#acid_changes), [CPython 3.12.16 cursor.c](https://github.com/python/cpython/blob/v3.12.16/Modules/_sqlite/cursor.c#L1097-L1134), [Microsoft.Data.Sqlite 10.0.15 SqliteDataRecord.cs](https://github.com/dotnet/efcore/blob/v10.0.15/src/Microsoft.Data.Sqlite.Core/SqliteDataRecord.cs#L399-L455).
