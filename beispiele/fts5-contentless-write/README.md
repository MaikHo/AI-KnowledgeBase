# FTS5: Schreibvertrag inhaltsloser Tabellen

Zwei tatsächlich geladene SQLite-Versionen unter Linux x64 am 01.01.2027: Python 3.12.16 mit SQLite 3.55.0, .NET SDK 10.0.404 / Runtime 10.0.15 mit Microsoft.Data.Sqlite 10.0.15 und SQLite 3.53.3. Kein Modell, keine echten Daten.

Vom Stamm des Repositories:

```sh
python3 beispiele/fts5-contentless-write/probe.py
dotnet restore beispiele/fts5-contentless-write/csharp --locked-mode
dotnet run --project beispiele/fts5-contentless-write/csharp --no-restore -c Release -- beispiele/fts5-contentless-write
```

Der gemeinsame Prüfsatz `queries.json` enthält zwei Profile und acht Fälle pro Profil; jeder Fall hat eine neue In-Memory-Datenbank, den gleichen Ausgangszustand und eine eigene Schreibtransaktion. Nach Erfolg beziehungsweise Fehler/Rollback werden die vier Trefferlisten inklusive Spaltenwerten geprüft. Der letzte Fall liest zusätzlich den internen Konfigurationseintrag; er testet ausschließlich die Annahme der Einstellung, nicht ihre tatsächliche Wirkung bei Löschung. Die versuchsweise Selbstzuweisung ist eine absichtlich falsche Negativkontrolle, keine Empfehlung.

Die Sollausgaben `expected.txt` (3.55.0) und `expected-3.53.3.txt` (3.53.3) unterscheiden exakt die secure-delete-Konfiguration für contentless-delete. Die zuerst gemeinsame Erwartung wurde in .NET widerlegt; die [offiziellen Quellstellen](../../wissen/rag/chunking-und-hybrid-search.md#praxisprobe-ein-inhaltsloser-fts5-index-kennt-den-alten-text-nicht) bestätigen den Versionsunterschied. Zwei vollständige Läufe je Version: SHA256 368de4dadac7d0b0a277bceb26fe97d54bcb205e93646e8e849ec3838f54e6c2 bzw. f58d7e9533ee98142785b66c5eed9ffa134cfe767e58923a8dd196941aa143e5. Bei anderen Engine-Versionen ist die Auswertung nicht ohne neue Prüfung zu übertragen.

Kein Nachweis physischer Datenlöschung, der Wirkung eines Löschschalters, von WAL/Backup, konkurrierender Schreiblast, Betriebssystemvergleich oder Produktintegration.
