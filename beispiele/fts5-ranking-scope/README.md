# FTS5: Freigabefilter gegenüber Korpusstatistik

Reproduzierbare lokale SQL-Probe mit Python-Standardbibliothek, ohne Netz oder Modell.

```bash
python3 beispiele/fts5-ranking-scope/test_ranking_scope.py -v
```

Benötigt Python mit SQLite und aktivem FTS5. Ausgeführt am 29.12.2026 auf Linux x64 mit CPython 3.12.16 und SQLite 3.55.0, Source-ID `c63252be05c68d554991a6c822b67595ea358916c16f2c27d1c611000e56a985`. Je acht Tests in drei Läufen erfolgreich.

Die erlaubten Dokumente sind ID 1 (`alpha filler`) und ID 2 (`beta filler`). Die gemeinsame FTS-Tabelle enthält zusätzlich acht nicht freigegebene Zeilen, stets gleicher Länge, mit entweder `alpha filler`, `beta filler` oder `gamma filler`. Die SQL-Abfrage verbindet die FTS-Treffer mit einer synthetischen festen Allowlist vor `LIMIT`; eine zweite FTS-Tabelle enthält ausschließlich die beiden erlaubten Zeilen. Query: `alpha OR beta`, Sortierung `bm25` aufsteigend, Gleichstand per Row-ID.

| Zusätzliche Zeilen | Gemeinsamer Korpus (ID: Score, Reihenfolge) | Isolierter Korpus |
| --- | --- | --- |
| alpha | 2: −1,84582669; 1: −0,000001 | 1: −0,000001; 2: −0,000001 |
| beta | 1: −1,84582669; 2: −0,000001 | identisch |
| gamma | 1: −1,84582669; 2: −1,84582669 | identisch |

Die Probe prüft außerdem Top-1 ohne Score-Ausgabe, eine tatsächlich ausgeführte Aktualisierung nur der acht ausgeschlossenen Zeilen, die Entfernung der Fremdzeilen aus dem Index sowie unveränderte erlaubte Texte und IDs. Keine verbotene Zeile wird als Treffer ausgegeben. Die Allowlist ist eine Testvorgabe und kein vollständiges Autorisierungsmodell. Die Score-/Rangabhängigkeit ist belegt; keine Rückschlüsse auf einen produktiven Dienst, tatsächlichen vertraulichen Inhalt, .NET-Treiber oder andere Nebenkanäle werden behauptet.

[Erklärung und Primärquellen](../../wissen/rag/chunking-und-hybrid-search.md#praxisprobe-berechtigte-treffer-sind-noch-keine-isolierten-bm25-ränge)
