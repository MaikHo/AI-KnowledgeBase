# FTS5-Teilstrings: Suchvertrag statt impliziter Wildcards

Acht rein synthetische Zeilen, elf gebundene Abfragen je Adapter. Python nutzt die eingebaute SQLite-Bibliothek; C# nutzt Microsoft.Data.Sqlite 10.0.15 (Lockfile). Beide starten eine flüchtige Datenbank.

```bash
python3 beispiele/fts5-substring/probe.py
dotnet restore beispiele/fts5-substring/csharp/Probe.csproj --locked-mode
dotnet run --project beispiele/fts5-substring/csharp/Probe.csproj --no-restore -c Release
```

Erfolg: elf übereinstimmende Zeilen nach der Versionszeile; ein abweichender Treffer oder Plan beendet die Prüfung mit Fehler. In der geprüften Umgebung SQLite 3.55.0 (Python 3.12.16) bzw. 3.53.3 (.NET 10.0.15), Linux x64. Der Plantext ist versionsabhängige Diagnostik, kein stabiler Anwendungsvertrag. Insbesondere beweist L0 weder einen selektiven Scan noch eine Zeitersparnis.

Die Parameter sind SQL-gebunden, aber MATCH hat eigene Grammatik; LIKE interpretiert Prozent und Unterstrich. Für eine literal gemeinte LIKE-Suche `!` zuerst durch `!!`, dann `%` durch `!%` und `_` durch `!_` ersetzen und das Muster gebunden mit `ESCAPE '!'` verwenden. Die Suche ist damit noch nicht automatisch Unicode-case-insensitiv. Die C#-Länge eines Strings ist eine UTF-16-Codeunit-Zahl, keine Unicode-Skalarzahl.

Keine echte RAG-Anwendung, Trefferberechtigungen, Unicode-Normalisierung, Performance, andere Betriebssysteme oder Modellinferenz geprüft. Quellen: [FTS5 Trigram](https://www.sqlite.org/fts5.html#the_trigram_tokenizer), [SQLite LIKE](https://www.sqlite.org/lang_expr.html#the_like_glob_regexp_match_and_extract_operators).
