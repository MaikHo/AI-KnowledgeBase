# SQLite-Auftragsakte: Fremdschlüssel und Commit

Sechs synthetische Fälle nutzen eine frisch erzeugte temporäre SQLite-Datei pro Fall mit zwei Verbindungen. `task` und zwei Arten von Nachweiszeile bilden ausschließlich einen künstlichen Ledger; kein realer Auftrag, keine Produktdaten. Python 3.12.16 mit SQLite 3.55.0 und .NET SDK 10.0.404 / Runtime 10.0.15 mit Microsoft.Data.Sqlite 10.0.15 / SQLite 3.53.3. Beide setzen ForeignKeys ausdrücklich je Verbindung, .NET ohne Pooling; die C#-Probe nutzt SqliteTransaction und liest RETURNING bis zum Ende. Die Fehlerprüfung erwartet SQLITE_CONSTRAINT_FOREIGNKEY (787).

Aus dem Repository-Stamm:

```sh
python3 beispiele/sqlite-fk-commit/probe.py
dotnet restore beispiele/sqlite-fk-commit/csharp --locked-mode
dotnet run --project beispiele/sqlite-fk-commit/csharp --no-restore -c Release
```

Beide Programme prüfen alle konkreten Zwischen- und Endzustände per Assertion und liefern sechs gleiche Ergebniszeilen (expected.txt, stdout). Die tatsächlich genutzte SQLite-Version steht separat auf stderr. Die NuGet-Einrichtung benötigt Paketquellen, danach kein Netzwerk. Temporäre Dateien werden nach jedem Fall entfernt. Die Prüfung umfasst keine konkurrierenden Producer, Schema-Migration, Last, Stromausfall, Pooling oder externe Wirkungen.

[Artikel und Primärquellen](../../wissen/agentic/sqlite-claim-erst-nach-commit.md#praxisprobe-ein-foreign-key-kann-den-commit-nach-returning-verhindern).
