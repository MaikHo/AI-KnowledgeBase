---
title: "RAG: Chunking und Hybrid Search mit überprüfbaren Fundstellen"
kind: guide
updated: 2027-01-01
tags: [rag, chunking, hybrid-search, postgresql, pgvector, evaluation]
description: "Textabschnitte so indexieren und Stichwort- und Vektorsuche so zusammenführen, dass Fundstellen überprüfbar bleiben."
---

# RAG: Chunking und Hybrid Search mit überprüfbaren Fundstellen

Eine Suche nach `ERR-17` braucht oft die exakte Kennung. Eine Frage wie „Was passiert, wenn der Prüfschritt hängt?“ kann denselben Abschnitt meinen, ohne die Kennung zu nennen. Stichwort- und Vektorsuche können sich hier ergänzen. Zusammenführen hilft aber nur, wenn beide auf nachvollziehbare Ausschnitte derselben Dokumentrevision verweisen.

## Beim Chunking zählt, was später überprüfbar ist

Beginne mit Abschnittsgrenzen. Nimm Überschrift und notwendige Einheiten mit; trenne lange Abschnitte erst danach an sinnvollen Absätzen. Überlappung ist ein Parameter, kein Standardwert: Sie kann einen über die Grenze laufenden Satz erhalten, aber auch Treffer doppeln. Vergleiche Abschnittsgrenzen und feste Fenster am selben Satz von Fragen statt allgemeine Empfehlungen als optimale Werte zu übernehmen. Die [Microsoft-Übersicht zu Chunking](https://learn.microsoft.com/en-us/azure/search/vector-search-how-to-chunk-documents) dient als Methodenquelle; dafür ist kein Azure-Dienst nötig.

Speichere pro Ausschnitt Dokument-ID, Revision, Abschnitt, erste und letzte PDF-Seite, die Position im extrahierten Text sowie Chunking-Version. Gib bei seitenübergreifenden Ausschnitten den Bereich an, bis die konkrete Belegseite innerhalb des Ausschnitts verifiziert ist. Alte Revisionen nicht still als aktuelle Auskunft zeigen. [PDF-Suche mit Seitenbezug](dotnet-pdf-inhaltssuche.md)

## Zwei Kandidatenlisten, eine nachvollziehbare Reihenfolge

1. **Stichwortsuche:** PostgreSQL-Volltextsuche über `tsvector`, Abfrage als `tsquery`, Sortierung z. B. mit `ts_rank_cd`. Für Kennungen lässt sich ein eigener exakter Vergleich ergänzen: welche Lexeme der Parser aus einer Kennung macht, zuerst mit der vorgesehenen Sprachkonfiguration prüfen. [PostgreSQL 18: Controlling Text Search](https://www.postgresql.org/docs/18/textsearch-controls.html)
2. **Vektorsuche:** Dieselbe berechtigte Teilmenge und dieselben Revisionen verwenden. Zuerst eine exakte Vektorsuche als Vergleichsbasis, danach bei Bedarf den approximativen Index messen. Der SQL-Filter ist Teil der erlaubten Treffer; beim approximativen Scan kann er Kandidaten nach der Indexsuche ausfiltern. Das ist neben den Zugriffsgrenzen ein eigener Recall-Effekt. [pgvector 0.8.1](https://github.com/pgvector/pgvector/blob/v0.8.1/README.md#hybrid-search) · [Gefilterte lokale Vektorsuche](lokale-embeddings.md)
3. **Fusion:** Schlüssel ist derselbe Chunk derselben Revision, nicht der Titel. Reciprocal Rank Fusion kombiniert Ränge, nicht uneinheitliche Scores wie Textrelevanz und Vektordistanz. Beispiel mit konstantem Offset 60: Chunk A ist auf Plätzen 1 und 3 und erhält `1/61 + 1/63 ≈ 0,03227`; Chunk B steht nur auf Platz 2 und erhält `1/62 ≈ 0,01613`. Das ist ein Rechenbeispiel, keine Empfehlung für den Offset oder die Zahl der Kandidaten. Gleichstände stabil nach Schlüssel sortieren.

**Quellenprüfung 11.12.2026:** Die [Elastic-Referenz zur RRF](https://www.elastic.co/docs/reference/elasticsearch/rest-apis/reciprocal-rank-fusion) unterscheidet den Rangoffset (`rank_constant`), die Zahl der berücksichtigten Kandidaten pro Liste (`rank_window_size`) und die Zahl der ausgegebenen Treffer (`size`). In einer eigenen Implementierung diese drei Entscheidungen ebenfalls auseinanderhalten. Bei Kandidatenfenster 2 je Liste fällt der Beitrag von Platz 3 für Chunk A im obigen Beispiel weg: A erhält dann nur `1/61 ≈ 0,01639`, nicht `0,03227`. Ein Chunk, den keine Eingabeliste bis zum Fensterende liefert, kann durch Fusion nicht neu gefunden werden. Das Fenster zu vergrößern ist eine andere Änderung als den Rangoffset oder das Ausgabe-Limit zu ändern. Keine Elasticsearch- oder Datenbankmessung.

**Quellenprüfung 12.12.2026: Treffer und Rang getrennt prüfen.** `ts_rank_cd` berücksichtigt die Nähe der Suchbegriffe und ignoriert Lexeme ohne Positionsdaten. Wurden alle Positionen mit `strip(tsvector)` entfernt, liefert `ts_rank_cd` laut [PostgreSQL 18, Abschnitt 12.3.3](https://www.postgresql.org/docs/18/textsearch-controls.html#TEXTSEARCH-RANKING) null als Zahlenwert (`0`), nicht SQL-`NULL`. Einfache Wortabfragen können noch Treffer liefern; daraus folgt keine funktionierende Sortierung. Wer RRF auf dieser Liste aufbaut, sollte vorab für zwei passende Dokumente prüfen, dass unterschiedlich nahe Wörter bei dieser Suche unterscheidbare Ränge liefern. Ein stabiler Tie-Breaker macht eine durchgehend flache Bewertung reproduzierbar, aber nicht relevanter. Quellenprüfung, kein Datenbanklauf.

**JSON-Felder nicht als bewusst geordneten Fließtext behandeln.** [PostgreSQL 18](https://www.postgresql.org/docs/18/functions-textsearch.html) zeigt bei denselben Zeichenketten unterschiedliche Lexempositionen für `json` und `jsonb`. Zwischen Werten behandelt die Konvertierung die Positionen, als läge ein Stopwort dazwischen; die Reihenfolge von Objektschlüsseln bei `jsonb` ist kein fachlicher Vertrag. Wenn die Reihenfolge für Phrasensuche oder Rang zählt, den Suchtext oder die zu durchsuchenden Abschnitte aus explizit geordneten Feldern erzeugen. Gegenprobe: Titel und Text umsortieren und prüfen, ob Positionen und Treffer dem eigenen Vertrag folgen. Dokumentationsbeispiel geprüft, nicht selbst ausgeführt.

## Dieselben Fragen in C# und Python

Für beide Clients dasselbe Testmanifest nutzen: Frage, berechtigte Dokument-IDs, erwartete Revision und Belegseite, optional „kein Beleg“. Erst Stichwortsuche, exakte Vektorsuche und Hybrid getrennt auswerten. Danach jeweils nur eine Einstellung ändern, etwa Chunk-Überlappung oder ANN-Index. Doppelte Ausschnitte derselben Fundstelle dürfen Recall nicht künstlich verbessern. Belegtreffer pro Frage und Laufzeit getrennt erfassen; richtige Quelle, fachlich richtige Antwort und erlaubter Zugriff sind drei verschiedene Prüfkriterien.

| Frage im synthetischen Test | Muss erkennbar sein |
| --- | --- |
| Exakte Kennung `ERR-17` | Kennung bleibt suchbar; richtige Revision und Seite. |
| Umschreibung ohne Kennung | Relevanter Beleg wird gefunden, auch wenn Wörter abweichen. |
| Beleg liegt über einer Seitengrenze | Beide Seiten bleiben nachvollziehbar; kein geratenes Einzelblatt. |
| Nur fremdes Projekt oder ältere Revision enthält den Treffer | Kein unzulässiger Beleg; der Client meldet fehlende Evidenz. |

**Stand 11.12.2026:** Öffentliche Primärdokumentation und Versionsquelle geprüft. In diesem Beitrag wurde kein PostgreSQL-, C#-, Python- oder Modelllauf durchgeführt.

### SQLite FTS5: Interne Integrität und Übereinstimmung mit den Quelldaten

**Quellenprüfung 11.12.2026:** Die [SQLite-FTS5-Dokumentation](https://www.sqlite.org/fts5.html#the_integrity_check_command) unterscheidet bei `content='…'` den internen Indexcheck vom Vergleich mit der externen Inhaltstabelle. Der Vergleich mit der Inhaltstabelle wird ausdrücklich mit `INSERT INTO ft(ft, rank) VALUES('integrity-check', 1);` angefordert. Das reservierte Feld `rank` bedeutet hier nicht Suchrelevanz. Ein erfolgreicher interner Check allein belegt daher nicht, dass die Suchdaten nach einer Migration mit ihrer Tabelle übereinstimmen. Ein Ergebnisvergleich verwendet zusätzlich eine konkrete Suche mit erwarteter Revision und Berechtigung. Keine Änderung an einer Datenbank und kein Laufzeittest.

**Migrationsgrenze:** Laut [SQLite-Dokumentation zu External-Content-Tabellen](https://www.sqlite.org/fts5.html#external_content_table_pitfalls) füllen neu angelegte Trigger den Index nicht rückwirkend mit bestehenden Zeilen. Eine Abfrage ohne `MATCH` kann dennoch Zeilen aus der externen Tabelle liefern und lässt so einen leeren Index unauffällig aussehen. Für einen bestehenden Bestand die initiale Indexbefüllung (etwa den dokumentierten `rebuild`) als eigenen Migrationsschritt planen und anschließend einen bekannten Altbestand mit `MATCH` sowie den Quellenabgleich prüfen. Das ist ein Abnahmevorschlag aus der Dokumentation, keine ausgeführte Migration.

**Synthetische Gegenprobe am 15.12.2026 (Python `sqlite3`, SQLite 3.55.0):** Eine Inhaltstabelle enthielt bereits die Testzeile `orchid`, als der FTS5-Index angelegt wurde. Normales `SELECT` sah die Zeile, `MATCH` fand sie nicht und `integrity-check` mit `rank=1` meldete `SQLITE_CORRUPT_VTAB`. Nach `rebuild` fand `MATCH` dieselbe Zeilen-ID und der Quellenabgleich bestand. Geprüft wurde nur eine In-Memory-Datenbank ohne Trigger und ohne Bestandsdaten.

**Änderung eines bestehenden Texts:** Der [FTS5-Trigger im SQLite-Handbuch](https://www.sqlite.org/fts5.html#external_content_tables) entfernt beim UPDATE die Token der alten Zeile mit dem `delete`-Kommando und fügt dann die neue Fassung ein. Dabei verwendet der erste Schritt `old`, der zweite `new`. Der `delete`-Befehl erwartet die ursprünglich indexierten Inhalte, nicht den Ersatztext. Bei einer Suchabnahme deshalb dieselbe Zeile vor und nach einem Update prüfen: altes eindeutiges Wort nicht mehr auffindbar, neues Wort mit derselben Zeilen-ID auffindbar. Ein Test nur auf neue Treffer kann stehengebliebene alte Treffer übersehen. Quellenprüfung, kein Datenbanklauf.

### Praxisprobe: REPLACE ist kein UPDATE am FTS5-Index

Die Inhaltstabelle wird aktualisiert, der Schreibbefehl meldet Erfolg, und dennoch liefert die Volltextsuche einen falschen Treffer. Bei SQLite kann schon die Wahl des Schreibbefehls dafür verantwortlich sein. Das ist besonders wichtig, wenn ein Indexer vorhandene Dokumente beim erneuten Einlesen ersetzt.

**Quellenbefund (29.12.2026):** Bei einem Eindeutigkeitskonflikt entfernt die SQLite-Konfliktstrategie [REPLACE](https://sqlite.org/lang_conflict.html) die kollidierende Zeile vor dem Einfügen. Der zugehörige Delete-Trigger wird dabei nur mit aktivierten [rekursiven Triggern](https://www.sqlite.org/pragma.html#pragma_recursive_triggers) ausgeführt. `INSERT ... ON CONFLICT(id) DO UPDATE` ist dagegen ein [UPSERT](https://sqlite.org/lang_upsert.html), der bei diesem Konflikt den Update-Pfad der gewöhnlichen Inhaltstabelle nimmt. Nicht mit einem UPSERT direkt auf einer virtuellen FTS5-Tabelle verwechseln, den die Dokumentation nicht unterstützt.

**Ausgeführt:** Python 3.12.16 / SQLite 3.55.0 auf Linux, acht Tests in zwei vollständigen Läufen; Unterfälle setzen den PRAGMA-Wert ausdrücklich auf 0 oder 1 und lesen ihn zurück. Eine neue externe Inhaltstabelle mit ID 1 und Text `orchid`, ein FTS5-Index sowie Insert-, Update- und Delete-Trigger werden pro Fall eingerichtet. Die Trigger schreiben zusätzlich jeweils ein Ereignis in ein eigenes Audit der Testdatenbank. Der Zieltext ist `cedar`.

| Schreibfall | Trigger-Audit | MATCH orchid | MATCH cedar | Quellenabgleich rank=1 |
| --- | --- | --- | --- | --- |
| UPDATE, beide Einstellungen | update | leer | (1, cedar) | OK |
| UPSERT, beide Einstellungen | update | leer | (1, cedar) | OK |
| REPLACE, recursive_triggers=0 | insert | **(1, cedar)** | (1, cedar) | SQLITE_CORRUPT_VTAB |
| REPLACE, recursive_triggers=1 | delete, insert | leer | (1, cedar) | OK |
| Explizites DELETE, beide Einstellungen | delete | leer | leer | OK |

Der fehlerhafte REPLACE ist die entscheidende Negativkontrolle: Ein normales SELECT und die Suche nach dem **neuen** Wort sehen korrekt aus. Der interne FTS5-Integritätscheck mit rank=0 besteht ebenfalls. Trotzdem liefert die Suche nach dem **alten** Wort dieselbe ID und den neuen Text aus der Inhaltstabelle. Der alte Match ist also kein Beleg dafür, dass der übernommene Text die Suchanfrage beantwortet. Erst der zusätzliche Quellenabgleich und die Prüfung auf das verschwundene Wort erkennen diesen Fehler in der Probe.

- Zwei echte Verbindungen zu derselben temporären Datenbank: Der erste Leser ist auf recursive_triggers=1 eingestellt, der zweite Schreiber auf 0. Der korrekt eingestellte Leser findet nach der bestätigten Änderung trotzdem den alten Match. Die Einstellung eines Lesers beweist nicht den Schreibvertrag anderer Verbindungen.
- Ein explizites ROLLBACK nach UPDATE oder dem fehlerhaften REPLACE stellte im Labor Inhalt, beide Suchergebnisse und das Trigger-Audit wieder auf den Ausgangszustand zurück.
- Der dokumentierte [FTS5-Rebuild](https://www.sqlite.org/fts5.html#the_rebuild_command) reparierte den synthetischen inkonsistenten Index. Er änderte aber nicht die falsche Schreiber-Einstellung. Ein Rebuild allein ist daher keine dauerhafte Korrektur der Ursache.

**Praxis:** Wenn eine echte External-Content-Tabelle im Produkt genutzt wird, die konkrete Insert-/Update-/Delete- und Konfliktstrategie der Inhaltstabelle sowie die Initialisierung jeder schreibenden Verbindung prüfen. Vorzugsweise den expliziten UPDATE-/UPSERT-Pfad mit den tatsächlichen Triggern testen. Bei Migrationen und Fehlerbehebung Quellenabgleich (rank=1), alte und neue Suchbegriffe, Row-ID und Revision gemeinsam abnehmen. Nur den kontrollierten abgeleiteten Index neu aufbauen, nie automatisch die maßgebliche Datenquelle verändern. Zugriff/Freigabe, Zitatfrische und Suchabdeckung bleiben eigene Prüfungen.

[Reproduktionsprobe mit Standardbibliothek](../../beispiele/fts5-external-content/test_write_contract.py): `python3 beispiele/fts5-external-content/test_write_contract.py -v` vom Repository-Stamm. Die Messung betrifft genau diese SQLite-Version und das synthetische Schema. Kein C#-Treiber, ORM, echter Benutzerbestand, native RAG-Anwendung, Modell oder konkurrierender Schreiblasttest wurde geprüft. Die SQL-Prüfungen lassen sich auf den tatsächlich eingesetzten .NET-Adapter übertragen; dessen Verbindungsinitialisierung und Transaktionsverhalten sind separat zu testen.

**Nicht mehr als Treffer sichtbar ist nicht physisch gelöscht.** Die [FTS5-Spezifikation](https://www.sqlite.org/fts5.html#the_secure_delete_configuration_option) unterscheidet den persistenten FTS5-Schalter `secure-delete` vom SQLite-Kernschalter [`PRAGMA secure_delete`](https://www.sqlite.org/pragma.html#pragma_secure_delete). Der erste betrifft alte Volltext-Indexeinträge, nicht automatisch andere Kopien. Nach einem Update oder Delete mit aktivem FTS5-Schalter kann laut Doku ein FTS5 vor SQLite 3.42.0 den Index nicht mehr lesen oder schreiben. Bei einer Migration die tatsächlich geladene SQLite-Version aller vorgesehenen Leser prüfen. Suchtreffer, Dateiformat und Aufbewahrung von Backups getrennt abnehmen: `MATCH` beweist keine Löschung aus WAL, Backups oder Exporten. Quellenprüfung, kein Datenbanklauf.

**Sonderfall bei eigener Inhaltsablage:** [`contentless-delete`](https://www.sqlite.org/fts5.html#contentless_delete_tables) ist seit SQLite 3.43.0 ein eigener FTS5-Tabellentyp. Er unterstützt normales `DELETE`, aber nicht das ältere FTS5-Spezialkommando `delete`. Die aktuelle Dokumentation schließt auch `secure-delete` aus; die tatsächliche Abweisung hängt vom Versionsstand ab (siehe folgende Laufzeitprobe). Die Trigger- und Löschstrategie einer externen Inhaltstabelle daher nicht unverändert übertragen. Ein verschwundener Treffer belegt keine physische Löschung.

**Sortierung separat prüfen:** [SQLite FTS5](https://www.sqlite.org/fts5.html#the_bm25_function) liefert für bessere Treffer kleinere `bm25()`-Werte. Für die FTS5-Kandidatenliste deshalb aufsteigend sortieren, bevor RRF die Ränge verarbeitet. Eine umgedrehte Liste kann trotz korrekter Fusion schlechtere Treffer nach vorne setzen. Testvorschlag: zwei eindeutig verschieden bewertete Treffer prüfen; bei vertauschter Sortierrichtung muss dieselbe Abnahme fehlschlagen. Geprüft 11.12.2026 anhand der Herstellerdokumentation, kein Laufzeittest.

## Praxisprobe: Ein inhaltsloser FTS5-Index kennt den alten Text nicht

**Quellenstand 01.01.2027:** Die [FTS5-Dokumentation](https://www.sqlite.org/fts5.html#contentless_tables) unterscheidet gewöhnliche inhaltslose Tabellen von solchen mit `contentless_delete=1`. Für zwei normal indexierte Textspalten muss beim UPDATE des zweiten Typs für beide Spalten ein Wert angegeben werden. Der [3.53.3-Quellcode](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/ext/fts5/fts5_main.c#L1872-L1930) und [3.55.0-Quellcode](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5_main.c#L1898-L1955) prüfen, welche indexierten Spalten geändert werden. Eine Selbstzuweisung wie `body=body` ist kein Abruf des alten Originaltexts: eine inhaltslose Textspalte liefert SQL-NULL zurück.

**Ausgeführt:** Python 3.12.16/SQLite 3.55.0 und .NET 10.0.15/Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3 (Linux x64), je zwei Tabellentypen und acht unabhängige Fälle. Jede neue In-Memory-Datenbank startet mit ID 1, Titel `orchid`, Text `violet`. Die Probe fragt nach jedem Befehl alle vier Suchwörter mit gebundenem Parameter ab und prüft ID und beide Inhaltsspalten. In sämtlichen Treffern sind die beiden Inhaltswerte NULL.

| Operation | Contentless: Treffer der ID 1 | Contentless-delete: Treffer der ID 1 |
| --- | --- | --- |
| Ausgangszustand | orchid, violet | orchid, violet |
| Nur Titel auf cedar setzen | Fehler 1; orchid, violet | Fehler 1; orchid, violet |
| Titel cedar, Text explizit violet | Fehler 1; orchid, violet | OK; cedar, violet |
| Titel cedar, Text `body=body` | Fehler 1; orchid, violet | OK; **nur cedar** |
| INSERT OR REPLACE: cedar, spruce | OK; **orchid, violet, cedar, spruce** | OK; cedar, spruce |
| Normales DELETE | Fehler 1; orchid, violet | OK; keine Treffer |
| Spezialbefehl delete mit alten Originalwerten | OK; keine Treffer | Fehler 1; orchid, violet |
| secure-delete=1 (nur Konfiguration) | OK; orchid, violet | 3.53.3 OK; 3.55.0 Fehler 1; beide Treffer unverändert |

Der REPLACE-Gegenfall beim alten Tabellentyp lässt beide alten Begriffe unter derselben ID auffindbar. Beim neueren Tabellentyp ist die erfolgreiche Selbstzuweisung die Negativkontrolle: Der alte Textbegriff verschwindet, obwohl er fachlich erhalten bleiben sollte. Den vollständigen Text aus der **autoritativen Quelle** laden und als Werte binden, nicht aus den inhaltslosen Spalten zurückkopieren. Den alten und neuen Begriff jeweils prüfen. Die Tabelle im Test enthält keine UNINDEXED-Spalten oder andere besondere Inhaltsoptionen.

**Versionsunterschied beim Löschschalter:** Die zunächst gemeinsame Erwartung (Abweisung bei contentless-delete) schlug unter .NET/SQLite 3.53.3 fehl. Der [Konfigurationscode in 3.53.3](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/ext/fts5/fts5_config.c#L1019-L1030) nimmt den numerischen Wert an; die [3.55.0-Version](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5_config.c#L1023-L1038) verweigert das Aktivieren bei contentless-delete ausdrücklich. Der Test liest den Konfigurationswert in der isolierten internen ft_config-Tabelle: 3.53.3 speichert 1, 3.55.0 belässt keinen Eintrag. Der Erfolg der Konfiguration in 3.53.3 ist **kein Beleg für ihre Unterstützung oder physische Löschung**. Nicht als Ausweichweg einsetzen.

[Gemeinsame Reproduktionsprobe mit beiden tatsächlichen Adaptern](../../beispiele/fts5-contentless-write/README.md), versionsgetrennte Sollausgaben, zwei identische lokale Läufe je Adapter. Keine produktive Datenbank, keine physische Datei/WAL/Backup-Löschung, kein Zugriffstest, keine Konkurrenzmessung und kein Backend-Wechsel behauptet. Handbuch 8.5 behandelt den Rangvertrag; die konkrete Index-Schreibsemantik ist eine abgeleitete Implementierungsentscheidung, keine Korrektur des dortigen RRF-Beispiels.

## Praxisprobe: Berechtigte Treffer sind noch keine isolierten BM25-Ränge

**Fakten und Quelle:** [SQLite FTS5: BM25](https://www.sqlite.org/fts5.html#the_bm25_function) berechnet die Dokumentlänge im Verhältnis zum gesamten FTS-Korpus. Auch die Seltenheit eines Suchbegriffs (Inverse Document Frequency, IDF) hängt vom gesamten Index ab. Im [SQLite-3.55.0-Originalcode](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5_aux.c#L645-L707) werden Zeilenzahl, Tokenanzahl und die Zahl der zu einer Suchphrase passenden Zeilen über die FTS5-API bestimmt; nichtpositive IDF wird auf 0,000001 gesetzt. Ein SQL-Join mit einer Freigabeliste kann Ausgabezeilen einschränken, ändert aber nicht automatisch diese Bezugsmenge.

**Ausgeführte Gegenprobe am 29.12.2026:** Echte SQLite 3.55.0 über CPython 3.12.16/Linux x64, zwei FTS5-Tabellen im Speicher, keine Pakete oder Modelle. Sichtbar bleiben exakt ID 1 mit `alpha filler` und ID 2 mit `beta filler`. Nur im gemeinsamen Index liegen acht weitere, nicht freigegebene Zeilen. Eine getrennte Vergleichstabelle enthält nur die beiden erlaubten Texte. Abfrage: `alpha OR beta`, Sortierung aufsteigend nach `bm25` und dann ID. Die feste Test-Allowlist wird als Join **vor** dem Kandidatenlimit angewandt.

| Inhalt der acht ausgeschlossenen Zeilen | Gemeinsamer Index: sichtbare Treffer in Reihenfolge | Isolierter Index: sichtbare Treffer |
| --- | --- | --- |
| alpha filler | 2 (−1,84582669), 1 (−0,000001) | 1 (−0,000001), 2 (−0,000001) |
| beta filler | 1 (−1,84582669), 2 (−0,000001) | unverändert |
| gamma filler | 1 (−1,84582669), 2 (−1,84582669) | unverändert |

Alle Werte sind die tatsächlich ausgegebenen Scores, auf acht Nachkommastellen bzw. sechs für den kleinen Wert gerundet; keine Modellmessung. Die Fremdzeilen werden nie als Treffer zurückgegeben. Dennoch wechselt die sichtbare Reihenfolge, weil sich die Häufigkeit der Suchphrasen im gemeinsamen Index ändert. Bei gleich langer, nicht passender Zusatzmenge bleiben die Ränge gleich, aber die Zahlen ändern sich. Ein zusätzlicher Test aktualisierte nur die acht Fremdzeilen auf `beta filler` und bestätigte nach Commit den Rangwechsel bei identischen erlaubten Texten. Ein Top-1-SELECT ohne Score-Spalte liefert bei den ersten beiden Varianten unterschiedliche erlaubte IDs. Alle acht Testfälle liefen dreimal erfolgreich.

**Einordnung:** Das ist ein beobachteter Einfluss nicht freigegebener Indexinhalte auf das Ergebnisranking, kein Nachweis einer Umgehung des Zeilenfilters oder einer konkreten Datenoffenlegung eines Produkts. Wenn die Ranking-Isolation eine Schutzanforderung ist, reicht es nicht, den Score erst bei der Ausgabe zu verbergen; selbst die Auswahl von Top-1 kann sich ändern. Eine RRF-Fusion auf dieser Liste kann den Einfluss übernehmen, denn sie verarbeitet die Rangfolge, nicht die Herkunft der Rangstatistik. Das wurde hier nicht mit einer zweiten echten Retrieval-Engine gemessen.

**Praktische Abnahme:** Bei gemeinsamem Index zuerst den Zugriff unabhängig vom Ranking absichern. Dann zwei kontrollierte Teststände verwenden, in denen ausschließlich der nicht berechtigte Teil geändert wird. Erlaubte IDs und Texte, Reihenfolge, Top-k und Score getrennt prüfen. Wenn fremde Inhalte die erlaubte Auswahl nicht beeinflussen dürfen, sind ein Index pro passender Isolationsgrenze oder eine tatsächlich auf dem zulässigen Korpus berechnete Rangfunktion mögliche Lösungen. Die erste Variante wurde mit zwei synthetischen Zeilen geprüft; Aufwand, inkrementelle Pflege, wechselnde Freigaben, Cache-Invalidierung, Speicher und Mehrbenutzerbetrieb bleiben eigene Architektur- und Prüffragen. Bei Freigaben, die feiner als die Indexpartition sind, ist eine Partition pro Mandant allein nicht automatisch ausreichend. Weder Indexpartition noch SQL-Filter ersetzen die erneute Berechtigungsprüfung vor der Quellen- und Kontextausgabe.

[Reproduktionsprobe und SQL-Abfragen](../../beispiele/fts5-ranking-scope/README.md): `python3 beispiele/fts5-ranking-scope/test_ranking_scope.py -v` im Repository-Stamm. Die SQL-Abfragen sind unabhängig vom Host-Client; ein eingebetteter .NET-Treiber muss in der tatsächlich ausgelieferten SQLite-Version denselben Vertrag separat prüfen. Kein .NET-Treiber, Produktionsbestand, RAG-Dienst, Modell oder daraus abgeleiteter allgemeiner Seitenkanalnachweis.

## Praxisprobe: FTS5-Snippets sind keine Originalfundstelle

Wer Treffer in einer Wissenswerkbank hervorhebt oder als Fundstelle an einen Agenten übergibt, darf Suchtreffer, Darstellungstext und unveränderten Quelltext nicht gleichsetzen. Die [SQLite-FTS5-Referenz](https://www.sqlite.org/fts5.html#the_highlight_function) beschreibt, dass `highlight()` die gewählten Markierungstexte an passende Tokenbereiche anfügt; überlappende Phrasen können denselben markierten Bereich bilden. [`snippet()`](https://www.sqlite.org/fts5.html#the_snippet_function) wählt einen Ausschnitt aus und kann zusätzlich Auslassungsmarkierungen einfügen. Die geprüften Originalimplementierungen [3.55.0](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5_aux.c) bzw. [3.53.3](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/ext/fts5/fts5_aux.c) hängen in den Highlight- und Snippet-Pfaden Textstücke direkt aneinander. Es wird keine separat typisierte Liste von Treffer- und Kürzungspositionen zurückgegeben.

**Ausgeführt am 01.01.2027:** Sieben künstliche Datensätze, echte `unicode61`-FTS5-Tabelle im Speicher, gleiche gebundene SQL-Parameter und Solltexte in Python 3.12.16/SQLite 3.55.0 und Microsoft.Data.Sqlite 10.0.15/.NET 10.0.15/SQLite 3.53.3 unter Linux x64. Keine echte Wissensdatenbank. Die Programme prüfen auch die Row-ID und den unveränderten Originalspaltentext.

| Gegenprobe | Tatsächlich zurückgegebener Darstellungstext |
| --- | --- |
| `alpha beta`, Suche alpha | `[[H]]alpha[[/H]] beta` |
| `[[H]]beta[[/H]] alpha`, Suche alpha | `[[H]]beta[[/H]] [[H]]alpha[[/H]]` |
| Derselbe Text, anderer Marker | `[[H]]beta[[/H]] {MATCH-1}alpha{/MATCH-1}` |
| `red blue green`, zwei überlappende Phrasen red blue / blue green | `[[H]]red blue green[[/H]]` |
| `one two three needle four five six`, Snippet mit einem Token | `…[[H]]needle[[/H]]…` |
| `…needle…`, gleicher Snippet-Aufruf | `…[[H]]needle[[/H]]…` |
| `A & B <note> alpha`, HTML-artige Marker | `A & B <note> <b>alpha</b>` |

In der zweiten Zeile ist eine vorhandene Markierung um beta nicht vom neu eingefügten Markertext um alpha typisiert unterscheidbar. Ein Parser, der jedes Marker-Paar als Suchtreffer interpretiert, zählt hier zwei statt einem Treffer. Im dritten Fall wurden bewusst andere Marker verwendet und ihre Abwesenheit im **konkreten Original** nachgewiesen; das Entfernen des eingefügten Paars stellt diesen Originaltext exakt wieder her. Das ist eine begrenzte Positivkontrolle, keine allgemeine Kollisionsvermeidung für beliebige Strings.

Besonders wichtig: Die fünfte und sechste Zeile liefern **identische Snippet-Zeichenfolgen bei verschiedenen Quellen und gleichem Tokenbudget**. Ein bloßer Vergleich der Vorschau kann daher nicht einmal entscheiden, ob die Auslassungszeichen bereits im Original standen. Auch ein HTML-ähnliches Marker-Paar bewirkt nicht, dass die SQLite-Funktion den Originaltext für HTML kodiert.

**Empfehlung und Abnahme:** Originaltext und seine Revision behalten. Treffer, Anzeige-Teilstücke und ein maschinenlesbarer Fundstellenvertrag sind getrennte Daten. Falls Marker vorerst verwendet werden, die konkrete vollständige Spalte desselben konsistenten Datenstands berücksichtigen, eindeutige Marker wählen und die Rekonstruktion kontrollieren; bei Uneindeutigkeit lieber unmarkierte Vorschau als falsche Treffermarkierung. Für echte Zitate die Quell-ID, Revision und unabhängig geprüfte Textspanne mitführen, nicht den dargestellten Snippet-String als Beleg verwenden. In einer UI Textsegmente als Text rendern und nur kontrollierte Markierungen formatieren, nie ungeprüften Highlight-Text als fertiges HTML interpretieren. Die Berechtigungs- und Revisionskontrolle wird dadurch nicht ersetzt.

[Reproduktionsprobe in Python und C#](../../beispiele/fts5-markierungen/README.md) mit einem gemeinsamen Sollsatz; beide Profile je dreimal. Kein Webrenderer, XSS-Angriff, External-Content-Schema, Offset-API, paralleler Datenstandswechsel, echtes Retrieval-Produkt oder Modell ausgeführt. [Handbuch 8.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/05_Hybrid_Search_und_Reranking.md) trennt Kandidaten und Relevanz; es macht keine gegenteilige FTS5-Darstellungsaussage. Keine Handbuchänderung.

## Praxisprobe: Ein kompakter FTS5-Index kann die Rangliste verändern

**Fakten und Quelle:** Die [SQLite-Detailoption](https://www.sqlite.org/fts5.html#the_detail_option) bestimmt, ob FTS5 zusätzlich zur Row-ID die Spalte und die Tokenpositionen speichert. Bei `detail=column` fehlen die Positionen, bei `detail=none` zusätzlich die Spaltenzuordnung. Eine zweite, unabhängige Entscheidung ist die Inhaltsablage (`content=''` für eine contentless-Tabelle). Ein erfolgreicher einfacher Wort-MATCH belegt deshalb weder Phrasensuche, Vorschau noch ein brauchbares Ranking.

Die gepinnte Quellimplementierung von [SQLite 3.55.0](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5_main.c#L2353-L2401) und [3.53.3](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/ext/fts5/fts5_main.c#L2312-L2358) rekonstruiert bei reduziertem Detail und vorhandenem Text die Positionen durch erneute Tokenisierung. Bei contentless und reduziertem Detail liefert sie eine leere Positionsliste. Der BM25-Helfer summiert die Häufigkeit aus den tatsächlichen Phraseninstanzen ([3.55.0](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5_aux.c#L727-L772), [3.53.3](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/ext/fts5/fts5_aux.c#L702-L747)). Damit kann die Ranginformation fehlen, obwohl die Kandidaten noch gefunden werden.

**Ausgeführte Gegenprobe 01.01.2027:** Python 3.12.16 (SQLite 3.55.0) und C# mit .NET 10.0.15/Microsoft.Data.Sqlite 10.0.15 (SQLite 3.53.3), Linux x64. Jede der sechs Tabellen enthält dieselben künstlichen Zeilen, standardmäßige `columnsize` und Unicode61: ID 1 = Titel `beta filler`, Text `alpha filler`; ID 2 = Titel `alpha beta`, Text `alpha alpha filler`; ID 3 = Titel `filler`, Text `beta filler`. Pro Profil sieben tatsächliche SQL-Abfragen; bei nicht unterstützten Abfragen wird der SQLite-Fehlercode 1 mit entsprechender Fehlermeldung geprüft, nicht ein leeres Ergebnis.

| Inhaltsablage / Detail | Wort und AND | Phrase / NEAR | Titel-Filter | highlight / snippet | BM25 und Top-1 |
| --- | --- | --- | --- | --- | --- |
| normal / full | 1, 2 | 2 / 2 | 2 | markierter Text | unterschiedlich, 2 |
| normal / column | 1, 2 | Fehler / Fehler | 2 | markierter Text | unterschiedlich, 2 |
| normal / none | 1, 2 | Fehler / Fehler | Fehler | markierter Text | unterschiedlich, 2 |
| contentless / full | 1, 2 | 2 / 2 | 2 | SQL-NULL | unterschiedlich, 2 |
| contentless / column | 1, 2 | Fehler / Fehler | 2 | SQL-NULL | beide 0, 1 |
| contentless / none | 1, 2 | Fehler / Fehler | Fehler | SQL-NULL | beide 0, 1 |

Wort ist `alpha`, AND ist `alpha AND beta`, Phrase ist `"alpha beta"`, NEAR ist `NEAR(alpha beta, 1)`, Titel-Filter ist `title:alpha`. Vorschau und Rang beziehen sich jeweils auf den Wort-MATCH. In den normalen Tabellen entsteht für ID 1 `[alpha] filler`, für ID 2 `[alpha] [alpha] filler`, sowohl mit highlight als auch mit snippet im getesteten Budget. Bei unterschiedlich bewerteten Treffern sind die Scores ungefähr −0,000001 und −0,0000014915254, sonst jeweils numerisch 0. Die SQL-Abfrage `ORDER BY bm25(ft), rowid LIMIT 1` liefert dann ID 1 statt ID 2. Die feste Row-ID ist hier ein Tie-Breaker, kein Ersatz für Relevanz.

**Einordnung und Abnahme:** Wenn ein RAG-Index kompakter werden soll, zuerst die tatsächlich geforderten Suchformen, markierten Fundstellen und die Reihenfolge am gleichen Prüfsatz abnehmen. Ein abgelehnter Query-Typ ist kein Nichttreffer, und eine flache Liste kann die nachgelagerte RRF-Fusion verändern (hier keine echte Fusion ausgeführt). Bei contentless separat eine maßgebliche Textquelle für Zitate vorsehen. Keine allgemeine Speicherersparnis oder Beschleunigung ableiten: Der Hersteller beschreibt potenzielle Größenreduktion und zusätzliche Tokenisierungsarbeit, hier wurde weder Datenbankgröße noch Latenz gemessen. Auch externe Inhaltstabellen, andere Tokenizer, columnsize=0, gewichtete Spalten und Produktionsdaten sind nicht geprüft.

[Reproduktionsprobe in Python und C#](../../beispiele/fts5-detail/README.md) mit einem gemeinsamen exakten Sollsatz und tatsächlicher Zahlenprüfung. [Handbuch 8.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/05_Hybrid_Search_und_Reranking.md) fordert die getrennte Evaluation von Kandidatengenerierung und Rangqualität; der SQLite-Befund ergänzt diese Empfehlung, ohne einen Widerspruch zu zeigen.

## Praxisprobe: FTS5-Vokabular: Dokumenthäufigkeit ist keine Dokument-ID

Bei der Fehlersuche oder bei Suchvorschlägen kann ein Entwickler das FTS5-Vokabular abfragen. Die Spalte `doc` hat aber je nach Variante von `fts5vocab` eine andere Bedeutung. Ein Join auf die falsche Variante kann selbst dann einen Begriff aus ausgeschlossenen Dokumenten zurückgeben, wenn die normale Volltextsuche korrekt auf erlaubte IDs begrenzt ist. Auch ein contentless Index ohne gespeicherten Volltext enthält indexierte Begriffe.

**Quellenbefund (01.01.2027):** Die [FTS5-Vokabulardokumentation](https://www.sqlite.org/fts5.html#the_fts5vocab_virtual_table_module) unterscheidet die Modi `row` (pro Begriff über den Korpus aggregiert), `col` (nach Begriff und Spalte aggregiert) und `instance` (nach tatsächlichen Dokumenten und verfügbaren Positionen). Die Originalimplementierungen [SQLite 3.55.0](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5_vocab.c#L575-L636) und [3.53.3](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/ext/fts5/fts5_vocab.c#L543-L605) zählen im row/col-Modus Dokumente; bei instance wird die tatsächliche Iterator-Row-ID ausgegeben ([3.55.0](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5_vocab.c#L783-L828), [3.53.3](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/ext/fts5/fts5_vocab.c#L733-L763)). Dokumenthäufigkeit 1 bezeichnet also nicht das Dokument mit ID 1.

**Tatsächlich ausgeführt:** Derselbe SQL-Satz und dieselbe Sollausgabe in Python 3.12.16/SQLite 3.55.0 und .NET SDK 10.0.404/Runtime 10.0.15, Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3, Linux x64. In drei frischen In-Memory-FTS5-Indizes (contentless, `detail=full/column/none`) gibt es zwei künstliche Dokumente: ID 1 mit Titel `orchid`, Text `orchid orchid common`, und ID 9 mit Titel `cedar`, Text `common common`. Nur ID 1 ist in der festen erlaubten Liste. Je sieben Abfragen pro Detailgrad unterscheiden normalen MATCH, Vokabulare, falschen Join, gefilterte Instanzen und Aggregation.

| Beobachtung | full | column | none |
| --- | --- | --- | --- |
| Erlaubter MATCH common, Textspalte | ID 1, NULL | ID 1, NULL | ID 1, NULL |
| Erlaubter MATCH cedar | leer | leer | leer |
| Globale Vokabularbegriffe | cedar, common, orchid | gleich | gleich |
| Globale Vorkommen common (`row.cnt`) | 3 | NULL | NULL |
| Falscher Join über `row.doc = allowed.id` | cedar, orchid | gleich | gleich |
| Expliziter Join über `instance.doc = allowed.id`, Begriffe | common, orchid | gleich | gleich |
| Erlaubte orchid: `count(DISTINCT doc)` / `count(*)` | 1 / 3 | 1 / 2 | 1 / 1 |
| `instance.offset` / `instance.col` | Tokenposition / Spalte | NULL / Spalte | NULL / NULL |

Der falsche Join ist die negative Kontrolle. Er schließt sogar den erlaubten Begriff common aus, weil dieser global in zwei Dokumenten vorkommt; für cedar beträgt die globale Dokumenthäufigkeit 1, obwohl die tatsächliche ID 9 ist. Erst im Instance-Modus bedeutet doc eine Dokument-ID. Hier wird die Filterliste vor der Aggregation gejoint. Bei `detail=column` ist eine Zeile pro Begriff/Dokument/Spalte vorhanden, bei `none` pro Begriff/Dokument. `count(*)` misst daher nur verfügbare Indexeinträge und nicht in jedem Profil tatsächliche Wortvorkommen. SQL-NULL bei cnt bedeutet fehlende Information, nicht Häufigkeit 0. Die Positionsangabe im vollständigen Index zählt Tokens, keine Zeichen- oder Byte-Offsets.

**Konsequenz:** Vokabulare, Suchvorschläge, Statistik- und Debug-Schnittstellen brauchen ihren eigenen Ausgabe- und Freigabevertrag. Globale row/col-Statistiken nicht als mandantenbezogene Ergebnisse ausgeben. Wenn Vokabularstatistiken je Scope erforderlich sind, ausschließlich aus der tatsächlich erlaubten Menge mit nachgewiesenem Dokument-ID-Bezug berechnen oder einen getrennten Index nutzen; eine feste Liste in einem Labor ersetzt weder eine korrekte Autorisierung noch die erneute Prüfung bei Widerruf. Das gilt auch bei contentless FTS5. Kein Nachweis physischer Löschung, tatsächlicher Leckage in einer Anwendung, Timing-/Nebenkanalisolation, konkurrierender Grants, vollständiger Phrasenrekonstruktion oder Modellqualität.

[Gemeinsame Reproduktionsprobe in Python und C#](../../beispiele/fts5-vocab-scope/README.md). [Handbuch 8.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/05_Hybrid_Search_und_Reranking.md) trennt Kandidaten und Ranking; keine gegenteilige Vokabularbehauptung gefunden, keine Handbuchänderung.

## Praxisprobe: Ein MATCH-Parameter ist kein Literalsuchvertrag

**Quellenstand 01.01.2027:** Ein gebundener SQL-Parameter trennt Werte vom SQL-Text. FTS5 wertet den gebundenen Wert bei `MATCH` jedoch als eigene Suchsprache aus. Die [SQLite-Dokumentation zu FTS5-Strings](https://www.sqlite.org/fts5.html#fts5_strings) unterscheidet unquotierte Schlüsselwörter und doppelt quotierte Strings; innere Anführungszeichen werden verdoppelt. [Phrasen](https://www.sqlite.org/fts5.html#fts5_phrases) bestehen aus Tokenfolgen, nicht aus unveränderten Bytes. [Präfixsyntax](https://www.sqlite.org/fts5.html#fts5_prefix_queries), [Spaltenfilter](https://www.sqlite.org/fts5.html#fts5_column_filters) und [Boolesche Operatoren](https://www.sqlite.org/fts5.html#fts5_boolean_operators) wirken innerhalb der FTS-Sprache. Ein Stern außerhalb des quotierten Strings kann eine Präfixsuche auslösen; derselbe Stern innerhalb der Anführungszeichen wird dem Tokenizer übergeben.

Die Originalgrammatik [3.53.3](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/ext/fts5/fts5parse.y) und [3.55.0](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5parse.y) ist bytegleich. In den beiden unterschiedlichen Implementierungen des Expression-Parsers ([3.53.3](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/ext/fts5/fts5_expr.c), [3.55.0](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/ext/fts5/fts5_expr.c)) behandeln der Lexerschritt die Operatoren/Quotes und der Phrase-Schritt die dequotierten Token; das Präfix-Flag wird gesondert geführt. Der Quellvergleich belegt nicht, dass alle sonstigen Parseränderungen gleich wirken.

Die [gemeinsame Python- und C#-Probe](../../beispiele/fts5-query-contract/README.md) legt zehn synthetische Zeilen in einer jeweils frischen FTS5-Tabelle mit `unicode61` an. Beide Programme binden den Suchtext immer an denselben SQL-Parameter. Bei ausdrücklich gewählter Phrasensuche wird eine einzige doppelt quotierte FTS-String-Konstante erzeugt (`"` innerhalb des Textes durch `""` ersetzen, anschließend äußere Anführungszeichen). Bei ausdrücklich gewählter Abfragesyntax wird der Ausdruck unverändert übergeben. So bleiben die zwei Ebenen sichtbar.

| Eingabe | Roher FTS-Ausdruck: Row-IDs | Als quotierte Phrase: Row-IDs |
| --- | --- | --- |
| `orchid OR cedar` | 1, 2, 3, 4, 5 | 3 |
| `orchid NOT cedar` | 1, 4, 5 | keine |
| `title:orchid` | 1, 3 | 4 |
| `orch*` | 1, 3, 4, 5, 6 | keine |
| `ERR-17` | SQLITE_ERROR | 7, 8 (`ERR-17` und `ERR 17`) |
| `alpha"beta` | SQLITE_ERROR | 9, 10 (`alpha"beta` und `alpha beta`) |
| leer | SQLITE_ERROR | keine |
| `***` | nicht geprüft | keine |

Die zusätzliche Positivkontrolle `"orch"*` (Stern außerhalb der Phrase, als FTS-Ausdruck gebunden) ergibt dieselben fünf IDs wie `orch*`. Das ist keine Suche nach einem wörtlichen Stern. Die quotierte Form von `ERR-17` trifft zugleich `ERR 17`: Phrasensuche verhindert hier die Operatorinterpretation, aber der Tokenizer trennt beide Texte in dieselben Wörter. Leer und nur Satzzeichen können null Suchtoken ergeben, ohne dass ein Fehler auftritt. Der zurückgegebene leere Trefferbestand ist daher nicht automatisch ein Beleg dafür, dass ein semantisch sinnvoller Suchbegriff verarbeitet wurde.

**Abnahme im Betrieb:** Entscheide ausdrücklich, ob das Suchfeld freie FTS-Syntax, eine einfache Wort-/Phrasensuche oder fachlich exakte IDs anbietet. Binde den Wert in jedem Fall an SQL-Parameter; erzeuge für Phrasen die geprüfte FTS-Quoting-Regel, und für Identifikatoren gegebenenfalls einen separaten exakten Lookup mit definierter Normalisierung (siehe die [Kennungsprobe](lokale-embeddings.md)). Prüfe Query-Typ, leere Werte, Länge, Fehlerbehandlung und Suchabdeckung separat. Quell-/Workspace-Berechtigungen müssen unabhängig vom MATCH-Ausdruck durch den tatsächlichen Zugriffspfad erzwungen werden. Die hier beobachtete breitere Kandidatenmenge ist kein Nachweis einer Umgehung von Berechtigungen oder einer SQL-Injection. [Handbuch 8.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/05_Hybrid_Search_und_Reranking.md) fordert Kandidatengenerierung und Ranking getrennt; die Eingabegrammatik ist eine zusätzliche Implementierungsentscheidung, kein Widerspruch.

**Prüfumfang:** 16 gemeinsame tatsächliche Fälle je Python 3.12.16/SQLite 3.55.0 und .NET 10.0.15/Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3 (Linux x64), je zwei bytegleiche lokale Läufe. Nur geordnete künstliche Row-IDs und SQLite-Fehlercode geprüft; alle zehn Zeilen bleiben in beiden Datenbanken vorhanden. Kein allgemeiner Parserfuzzing-, Unicode-/Tokenlength-, Timing-, ACL-, Produkt- oder SQL-Injection-Nachweis. Andere Tokenizer und zukünftige Parserstände separat prüfen.

## PostgreSQL 18: Abfrageplan und Antwortzeit getrennt messen

**Quellenprüfung 12.12.2026.** [EXPLAIN in PostgreSQL 18](https://www.postgresql.org/docs/18/sql-explain.html) beschreibt zwei wichtige Grenzen: `EXPLAIN ANALYZE` führt die Abfrage wirklich aus, verschickt aber selbst mit der Option zur Serialisierung keine Ergebniszeilen an den Client. `TIMING OFF` schaltet die Zeitmessung pro Knoten ab, nicht die Gesamtlaufzeit des Statements. Bei wiederholten Knoten sind Zeilen und Zeiten laut [Using EXPLAIN](https://www.postgresql.org/docs/18/using-explain.html#USING-EXPLAIN-ANALYZE) durchschnittlich je Ausführung angegeben. Ein PostgreSQL-Block-Read ist laut [Statistikdokumentation](https://www.postgresql.org/docs/18/monitoring-stats.html) nicht automatisch ein physischer Plattenzugriff; der Betriebssystem-Cache kann ihn bedienen.

**Prüfvorschlag, nicht ausgeführt:** Exakte und approximative Suche lesend mit denselben berechtigten Zeilen, Parametern und Datenständen vergleichen. Im Plan tatsächlich berücksichtigte Zeilen, Pufferzugriffe und den gewählten Indexpfad festhalten. `Rows Removed by Filter` zeigt laut [PostgreSQL 18](https://www.postgresql.org/docs/18/using-explain.html#USING-EXPLAIN-ANALYZE) an einem konkreten Knoten verworfene Zeilen bzw. bei Joins verworfene Paare. Die Zahl erfasst weder alle intern betrachteten ANN-Kandidaten noch verpasste Treffer. Ein oberes `LIMIT` kann einen darunterliegenden Scan beenden, bevor dieser ausgeschöpft ist. Recall deshalb separat gegen die exakte Suche prüfen. Die vom Aufrufer gesehene Latenz separat mit der normalen Abfrage ohne Planinstrumentierung messen. Für C# und Python denselben synthetischen Datensatz verwenden und die Treiberläufe getrennt ausweisen. Das [Handbuchbeispiel zur exakten Suche](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/vector_search.py) ist eine Orientierung für den Ergebnisvergleich, keine PostgreSQL- oder Latenzmessung.

### pgvector: Distanzgrenze und Berechtigungsfilter gehören nicht an dieselbe Stelle

[pgvector 0.8.2](https://github.com/pgvector/pgvector/blob/cab9da72c04353f143bb06b42ab70a403daac64a/README.md#iterative-index-scans) empfiehlt für den beschriebenen Plan, eine Distanzgrenze außerhalb einer `MATERIALIZED`-CTE anzuwenden und die übrigen Filter innerhalb zu lassen. Für RAG ist diese Trennung wichtig: Berechtigungs- und Revisionsfilter entscheiden bereits vor dem `LIMIT`, welche Zeilen überhaupt zur erlaubten Suche gehören. Stehen sie erst draußen, können die fünf nächstliegenden, aber nicht zulässigen Treffer das innere Limit belegen. Die äußere Abfrage liefert dann nichts, obwohl weiter hinten erlaubte Treffer vorhanden sind. Das ist bei korrekt angewandtem äußerem Filter ein Recall-Problem, nicht automatisch ein nachgewiesener Datenabfluss.

Der gleiche Primärbeleg zeigt für `relaxed_order` eine äußere Sortierung mit `ORDER BY distance + 0` für PostgreSQL ab Version 17. Sie sortiert die bereits gefundenen Kandidaten, holt aber keine fehlenden nach. Datenbankseitige Autorisierung, Anzahl korrekter Fundstellen und Reihenfolge separat prüfen. Quellenprüfung am 14.12.2026, kein neuer Lauf auf PostgreSQL ausgeführt.

## Direkter Kontext, RAG und Live-Tool in derselben Antwort

[Serkan Cihan](https://lnkd.in/p/eYhiJ3FQ) trennt im Beispiel einer Wartungsfrage drei Wege. Wenn die richtige freigegebene Anleitung bereits bekannt ist, kann der Host sie direkt in den Kontext geben. Muss die Stelle erst gefunden werden, dient RAG der Suche über geeignete, berechtigte Revisionen. Für den aktuellen Wartungsstand ist das führende Fachsystem die Quelle, nicht ein älterer Index. Bei einer kombinierten Frage gehören Dokumentrevision und Fundstelle zum ersten Satz, System und Abrufzeit zum zweiten. Die [MCP-Tools-Spezifikation](https://modelcontextprotocol.io/specification/2025-11-25/server/tools) beschreibt den Aufruf von Werkzeugen; fachliche Autorität und Rechte muss die Anwendung passend zur Datenquelle durchsetzen.

**Keine Ergebnisse zusammenraten.** „Im berechtigten Ergebnis kein Eintrag“ ist nicht gleich „die Prüfung fand nicht statt“. Einen ordentlichen Nichttreffer, einen Berechtigungsfehler und einen ausgefallenen Connector getrennt behandeln. Wenn der Ausgang einer Prüfung nicht aktenkundig ist, nur den belegten Anleitungsteil beantworten und den Status als unbekannt kennzeichnen.

### Qwen und Gemma: Beantwortbare und unbeantwortbare Fälle separat werten

[Michael Hosts lokaler Vergleich](https://lnkd.in/p/eTrKEYrJ) meldet unter seinen Bedingungen 70 % gegenüber 46 % bestandene **beantwortbare** Fachfragen (Qwen4/Gemma 4). Bei Fragen ohne Beleg berichtet er 10 % gegenüber 0–1 % erfundene Antworten. Die veröffentlichten Werte sind ein Erfahrungsbericht: Aus ihnen lassen sich weder eine allgemeine Modellrangliste noch genaue Ergebnisse für eine konkrete andere Modellversion, Hardware oder parallele Last ableiten. Ausgaberate und Wartezeit bis zur ersten Antwort getrennt ansehen.

**Kleine eigene Prüfreihe, nicht ausgeführt:** Derselbe freigegebene Dokumentstand und dieselben Fragen, Quellenfilter sowie Abbruchgrenzen für beide Modellvarianten. Erst nur den Retrieval-Treffer prüfen; danach Antworttreue für belegte Fragen und falsche Behauptungen bei fehlendem Beleg separat zählen. Ergänzend Zeit bis zum ersten Text, Ende-zu-Ende-Latenz und Parallelbetrieb messen. Wenn eine Variante ohne Beleg häufig rät, ist höherer Durchsatz allein kein Freigabegrund. [SQuAD 2.0 als Methodenquelle für unbeantwortbare Fragen](https://aclanthology.org/P18-2124/). Quellen geprüft am 12.12.2026; kein eigener Modelllauf.

**Lexikalische Treffer im Test lassen sich nicht vom Tokenizer trennen.** SQLite FTS5 dokumentiert für [`unicode61`](https://www.sqlite.org/fts5.html#unicode61_tokenizer), dass `remove_diacritics` bei lateinischen Zeichen wirkt. Die Einstellung `1` ist Standard und lässt einen historischen Sonderfall mit mehrfach diakritischen Zeichen aus; `2` korrigiert diesen Sonderfall. Für einen Suchvergleich Eingaben, Tokenizer und Optionen festhalten und Fälle mit exakter Schreibweise, Akzenten und sprachspezifischer Umschrift getrennt prüfen. Das Weglassen eines Akzents ist keine Regel, die ein deutsches `ä` in `ae` umschreibt. Quellenprüfung 13.12.2026, kein eigener Laufzeittest.

### Qdrant: Gemeinsamer Filter und Kandidatenbudget sind zwei verschiedene Dinge

**Quellenprüfung 13.12.2026:** Die [Qdrant-Dokumentation zur Universal Query API](https://qdrant.tech/course/essentials/day-5/universal-query-api/) beschreibt einen gemeinsamen Filter für alle Suchzweige und zusätzliche, zweigspezifische Bedingungen. Der [geprüfte Planner bei `9195906`](https://github.com/qdrant/qdrant/blob/9195906acdca6701c8cff9e348e3779ba7be4a9e/lib/shard/src/query/planned_query.rs#L345-L385) kombiniert diese Filter bei verschachtelten `prefetch`-Abfragen bis zu den einzelnen Suchen. Ein Abschnitt der [Einführungsdoku](https://qdrant.tech/course/beginners/module-3/filtering/) zeigt stattdessen denselben Filter explizit in jedem Zweig. Das sind zwei beschriebene Platzierungen, kein Beleg dafür, dass ein Hauptfilter bei jeder installierten Version wirkungslos oder ausreichend ist.

Die abschließende Abfrage kann nur mit vorab gefundenen Treffern arbeiten. Der [Qdrant-Integrationstest am selben Commit](https://github.com/qdrant/qdrant/blob/9195906acdca6701c8cff9e348e3779ba7be4a9e/lib/collection/src/tests/query_prefetch_offset_limit.rs#L179-L190) erwartet bei 100 Kandidaten, Offset 95 und Limit 10 nur fünf Treffer. Das ist eine dokumentierte Testfixture, keine Obergrenze für die ganze Datenbank und kein eigener Qdrant-Lauf.

**Was sollte man sich merken?** Berechtigungsumfang vor der Kandidatenauswahl aus einer vertrauenswürdigen Identität bilden und nach der Suche vor Quellenabruf erneut prüfen. Ein Filter in einer Anfrage ist keine Berechtigungsquelle. Für die eigene Abnahme getrennt prüfen: Im Spitzenrang steht absichtlich ein nicht freigegebener Treffer, darunter zwei erlaubte. Beide Suchzweige müssen mit der erlaubten Menge arbeiten. Taucht der gesperrte Treffer nie auf, aber ein berechtigter fehlt, Kandidatenlimit, Filter und Ranking getrennt untersuchen. Für C# und Python denselben Anfragevertrag und dieselben Soll-IDs verwenden. Kein Qdrant gestartet und keine fremden Daten verarbeitet.

### Qdrant: RRF-Gewichte sind nicht nur Multiplikatoren

**Quellen- und Rechenprüfung 13.12.2026:** [Qdrant-Dokumentation zu RRF](https://qdrant.tech/documentation/search/hybrid-queries/#reciprocal-rank-fusion-rrf) und [Implementierung am Commit `9195906`, Zeilen 13–38](https://github.com/qdrant/qdrant/blob/9195906acdca6701c8cff9e348e3779ba7be4a9e/lib/segment/src/common/reciprocal_rank_fusion.rs#L13-L38). Qdrant zählt von Position 0 und dokumentiert `k = 2` als Standard. Das allgemeine Beispiel oben zählt ab Rang 1 und verwendet 60; dieselben ungewichteten Beiträge ergäben in nullbasierter Schreibweise `k = 61`, nicht 60. Bei einem Gewicht `w > 0` berechnet die geprüfte Implementierung den Beitrag als `1 / (k + (position + 1) / w - 1)`. Das Gewicht verändert den Nenner. Es multipliziert nicht einfach den ungewichteten Score.

**Kleine Rechenprobe:** Zweiter Treffer aus einem Zweig mit Gewicht 2: `1 / (2 + 2 / 2 - 1) = 0,5`. Erster Treffer aus einem Zweig mit Gewicht 1: ebenfalls `0,5`. Bei fälschlicher Multiplikation bekäme der zweite Treffer rund `0,667`. Damit kann ein C#- oder Python-Test denselben Unterschied erkennen. Der Quellstand verspricht für Gleichstände keinen stabilen Tie-Break; in einem eigenen Vergleich zulässige Gleichstände ausdrücklich behandeln. Das war eine synthetische Formelprüfung, kein Qdrant-Serverlauf und keine Aussage über die beste Gewichtung eigener Daten.
