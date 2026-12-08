# SQLite FTS5: Volltext und exakte technische Kennungen

C#/.NET SDK 10.0.404, Linux x86_64, Microsoft.Data.Sqlite 10.0.15, native SQLite 3.53.3. Synthetische Daten nur im Arbeitsspeicher; keine Netzwerkverbindung zur Laufzeit. Locked Restore aus vorhandenem Cache. Der Offline-Lauf war kein frisches NuGet-Sicherheitsaudit.

~~~sh
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet bin/Release/net10.0/Probe.dll
# Erwartet: nichtnull Exitcode bei „ID in Team A“.
dotnet bin/Release/net10.0/Probe.dll --mutate-use-fulltext
~~~

Zwei Standardläufe mit identischer [Ausgabe](erwartet.txt), SHA-256 `00fc36064f52d0f536a0b43d4957f97400a5309e1d964767fba15d08e30e3c29`. Bei der Negativkontrolle lieferte die Volltextphrase drei statt einem Treffer. Team-Scope in dieser Probe ist ein vordefinierter Filter, keine implementierte Berechtigungsprüfung. Produktionssysteme müssen ihn aus der Autorisierung übernehmen, nicht aus Modelltext. [Einordnung](../../wissen/rag/lokale-embeddings.md#net-praxisprobe-volltextphrase-ist-keine-exakte-id-suche).
