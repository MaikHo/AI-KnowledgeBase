# FTS5-Markierungen und Auslassungszeichen

Sieben synthetische Fälle in derselben Unicode61-In-Memory-Tabelle, SQL-Parameter für Suchabfrage und Markierungstexte. Beide Programme prüfen exakt Row-ID, unveränderten Spaltentext, highlight() und snippet() gegen `cases.json`. Zusätzlich: der fixe alternative Marker kommt im konkreten Original nicht vor, das Entfernen dieses einen eingefügten Paars rekonstruiert den Text exakt; zwei verschiedene Quellen erzeugen dasselbe Snippet bei gleichem Suchbegriff, denselben Markern und demselben Tokenbudget. Das ist keine allgemeine Markererzeugung oder HTML-Sicherheitsprüfung.

Aus Repository-Stamm mit Python 3 und .NET-10-SDK:

```sh
python3 beispiele/fts5-markierungen/probe.py
dotnet restore beispiele/fts5-markierungen/csharp/Probe.csproj --locked-mode
dotnet run --no-restore -c Release --project beispiele/fts5-markierungen/csharp/Probe.csproj -- beispiele/fts5-markierungen/cases.json
```

Versionsausgaben gehen an stderr; stdout soll exakt `expected.txt` entsprechen. Geprüft unter Linux x64 mit Python 3.12.16/SQLite 3.55.0 und .NET 10.0.15/Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3. Kein Modell-, RAG-Server-, Webrenderer-, externer Inhaltstabellen-, Zugriffs- oder Konkurrenztest. Die Datenbank lebt nur im jeweiligen Beispielprozess.

Primärquellen: [SQLite highlight](https://www.sqlite.org/fts5.html#the_highlight_function) und [snippet](https://www.sqlite.org/fts5.html#the_snippet_function); Originalimplementierungen [3.55.0](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5_aux.c) und [3.53.3](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/ext/fts5/fts5_aux.c).
