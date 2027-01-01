# FTS5: Detailgrad, gespeicherter Inhalt und Rang

Sechs getrennte In-Memory-Tabellen, jeweils dieselben drei künstlichen Titel-/Textpaare. Die Ergebnisse von fünf MATCH-Formen, einer kombinierten Hilfsfunktionsabfrage und Top-1 werden gegen denselben Sollsatz geprüft. Bei den erwarteten nicht unterstützten Abfragetypen muss tatsächlich SQLite-Fehlercode 1 mit entsprechender Meldung auftreten, nicht ein leeres Resultat. Die numerischen Scores werden separat geprüft (Toleranz 1e-14 bzw. exakt Null).

Aus Repository-Stamm mit Python 3 und .NET-10-SDK:

```sh
python3 beispiele/fts5-detail/probe.py
dotnet restore beispiele/fts5-detail/csharp/Probe.csproj --locked-mode
dotnet run --no-restore -c Release --project beispiele/fts5-detail/csharp/Probe.csproj -- beispiele/fts5-detail/expected.txt
```

stdout entspricht exakt `expected.txt`; stderr nennt die geladene SQLite-Version. Geprüft unter Linux x64 mit Python 3.12.16/SQLite 3.55.0 und .NET 10.0.15/Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3. Normale Inhaltsablage gegenüber `content=''`, `detail=full/column/none`, standardmäßiges `columnsize`, Standardtokenizer Unicode61. Keine externe Inhaltstabelle, keine erneute Gewichtung, kein SQL-ORM, keine Größen-, Zeit-, Konkurrenz-, Sicherheits- oder Produktmessung.

Siehe [FTS5-Detailoption](https://www.sqlite.org/fts5.html#the_detail_option), [BM25](https://www.sqlite.org/fts5.html#the_bm25_function), Originalimplementierungen [3.55.0 Positionslisten](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5_main.c#L2353-L2401), [3.53.3 Positionslisten](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/ext/fts5/fts5_main.c#L2312-L2358), [3.55.0 BM25](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5_aux.c#L727-L772), [3.53.3 BM25](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/ext/fts5/fts5_aux.c#L702-L747).
