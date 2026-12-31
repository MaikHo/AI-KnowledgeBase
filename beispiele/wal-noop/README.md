# SQLite WAL: NOOP ist nicht PASSIVE

Zwei echte SQLite-Adapter prüfen sechs identische Fälle in jeweils einer eigenen temporären Datenbank. Die Programme berühren keine bestehenden Datenbanken. Ein fest vorgegebenes UPDATE erzeugt einen noch nicht gecheckpointeten Frame; die Probe überprüft Zähler, Rohbytes der Hauptdatei und den fachlichen Wert 2. Die absichtliche Falschschreibung `NOOPP` ist nur ein negativer Kontrollfall.

## Ausführen

Vom Repository-Wurzelverzeichnis:

```sh
python3 beispiele/wal-noop/probe.py
dotnet restore beispiele/wal-noop --locked-mode
dotnet run --project beispiele/wal-noop -c Release --no-restore
```

Mit Python 3.12.16/SQLite 3.55.0 und .NET 10.0.15 (SDK 10.0.404), Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3 unter Linux x64 geprüft. Erwartete Ausgaben: [Python](expected-python.txt), [.NET](expected-dotnet.txt). `main_changed` misst nur die Hauptdateibytes während des beabsichtigten Checkpoint-Aufrufs, nicht die WAL-/SHM-Dateien oder fsync-Dauerhaftigkeit. Andere SQLite-Versionen können abweichen; kein paralleler Checkpoint, kein Last- oder Crash-Test.

Quellen: [PRAGMA-Vertrag](https://sqlite.org/pragma.html#pragma_wal_checkpoint), [C-API](https://sqlite.org/c3ref/wal_checkpoint_v2.html), [3.53.3 Parser](https://github.com/sqlite/sqlite/blob/version-3.53.3/src/pragma.c#L2393-L2411), [3.55.0 Parser](https://github.com/sqlite/sqlite/blob/version-3.55.0/src/pragma.c#L2445-L2463).
