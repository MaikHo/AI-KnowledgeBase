# FTS5-Vokabular: Häufigkeit oder Dokument-ID?

Reine In-Memory-Datenbanken mit erfundenen Begriffen. Der gemeinsame SQL-Satz und die manuell festgelegte Sollausgabe sind `queries.json` und `expected.txt`. Die Filterliste enthält genau ID 1; ID 9 bleibt ausgeschlossen. Keine reale Zugriffsfreigabe, keine Dateisicherung und kein Modell. Jeder Aufruf erzeugt drei neue Datenbanken, je sieben Abfragen für `detail=full`, `column` und `none`.

```sh
python3 beispiele/fts5-vocab-scope/probe.py
dotnet restore beispiele/fts5-vocab-scope/csharp --locked-mode
dotnet build beispiele/fts5-vocab-scope/csharp --no-restore -c Release -warnaserror
dotnet run --project beispiele/fts5-vocab-scope/csharp --no-build -c Release -- beispiele/fts5-vocab-scope
```

Beide Programme vergleichen die gesamte Ausgabe mit der gleichen Sollausgabe und melden bei Abweichung einen Fehler. Die SQLite-Version wird separat auf stderr ausgegeben. `excluded-match=` bedeutet keine Treffer; `NULL` ist ein SQL-NULL-Wert, keine Zahl 0 und kein leerer Text. Der absichtlich falsche Join (negative Kontrolle) findet `cedar`, obwohl dessen tatsächliche Dokument-ID 9 ausgeschlossen ist. Der richtige Instance-Join gibt nur `common` und `orchid` zurück. Bei reduziertem Detailgrad ist `count(*)` keine Häufigkeit aller ursprünglichen Tokens.

Geprüfte Plattform: Python 3.12.16/SQLite 3.55.0 und .NET SDK 10.0.404/Runtime 10.0.15, Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3, Linux x64. Keine produktive Zugriffskontrolle, keine Laufzeit-/Seiteneffekt- oder physische Löschgarantie. [Fachliche Einordnung](../../wissen/rag/chunking-und-hybrid-search.md#praxisprobe-fts5-vokabular-dokumenthäufigkeit-ist-keine-dokument-id).
