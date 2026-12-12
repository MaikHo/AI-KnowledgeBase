---
title: "RAG: Chunking und Hybrid Search mit überprüfbaren Fundstellen"
kind: guide
updated: 2026-12-12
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

**Änderung eines bestehenden Texts:** Der [FTS5-Trigger im SQLite-Handbuch](https://www.sqlite.org/fts5.html#external_content_tables) entfernt beim UPDATE die Token der alten Zeile mit dem `delete`-Kommando und fügt dann die neue Fassung ein. Dabei verwendet der erste Schritt `old`, der zweite `new`. Der `delete`-Befehl erwartet die ursprünglich indexierten Inhalte, nicht den Ersatztext. Bei einer Suchabnahme deshalb dieselbe Zeile vor und nach einem Update prüfen: altes eindeutiges Wort nicht mehr auffindbar, neues Wort mit derselben Zeilen-ID auffindbar. Ein Test nur auf neue Treffer kann stehengebliebene alte Treffer übersehen. Quellenprüfung, kein Datenbanklauf.

**Sortierung separat prüfen:** [SQLite FTS5](https://www.sqlite.org/fts5.html#the_bm25_function) liefert für bessere Treffer kleinere `bm25()`-Werte. Für die FTS5-Kandidatenliste deshalb aufsteigend sortieren, bevor RRF die Ränge verarbeitet. Eine umgedrehte Liste kann trotz korrekter Fusion schlechtere Treffer nach vorne setzen. Testvorschlag: zwei eindeutig verschieden bewertete Treffer prüfen; bei vertauschter Sortierrichtung muss dieselbe Abnahme fehlschlagen. Geprüft 11.12.2026 anhand der Herstellerdokumentation, kein Laufzeittest.

## PostgreSQL 18: Abfrageplan und Antwortzeit getrennt messen

**Quellenprüfung 12.12.2026.** [EXPLAIN in PostgreSQL 18](https://www.postgresql.org/docs/18/sql-explain.html) beschreibt zwei wichtige Grenzen: `EXPLAIN ANALYZE` führt die Abfrage wirklich aus, verschickt aber selbst mit der Option zur Serialisierung keine Ergebniszeilen an den Client. `TIMING OFF` schaltet die Zeitmessung pro Knoten ab, nicht die Gesamtlaufzeit des Statements. Bei wiederholten Knoten sind Zeilen und Zeiten laut [Using EXPLAIN](https://www.postgresql.org/docs/18/using-explain.html#USING-EXPLAIN-ANALYZE) durchschnittlich je Ausführung angegeben. Ein PostgreSQL-Block-Read ist laut [Statistikdokumentation](https://www.postgresql.org/docs/18/monitoring-stats.html) nicht automatisch ein physischer Plattenzugriff; der Betriebssystem-Cache kann ihn bedienen.

**Prüfvorschlag, nicht ausgeführt:** Exakte und approximative Suche lesend mit denselben berechtigten Zeilen, Parametern und Datenständen vergleichen. Im Plan tatsächlich berücksichtigte Zeilen, Pufferzugriffe und den gewählten Indexpfad festhalten. `Rows Removed by Filter` zeigt laut [PostgreSQL 18](https://www.postgresql.org/docs/18/using-explain.html#USING-EXPLAIN-ANALYZE) an einem konkreten Knoten verworfene Zeilen bzw. bei Joins verworfene Paare. Die Zahl erfasst weder alle intern betrachteten ANN-Kandidaten noch verpasste Treffer. Ein oberes `LIMIT` kann einen darunterliegenden Scan beenden, bevor dieser ausgeschöpft ist. Recall deshalb separat gegen die exakte Suche prüfen. Die vom Aufrufer gesehene Latenz separat mit der normalen Abfrage ohne Planinstrumentierung messen. Für C# und Python denselben synthetischen Datensatz verwenden und die Treiberläufe getrennt ausweisen. Das [Handbuchbeispiel zur exakten Suche](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/vector_search.py) ist eine Orientierung für den Ergebnisvergleich, keine PostgreSQL- oder Latenzmessung.

## Direkter Kontext, RAG und Live-Tool in derselben Antwort

[Serkan Cihan](https://lnkd.in/p/eYhiJ3FQ) trennt im Beispiel einer Wartungsfrage drei Wege. Wenn die richtige freigegebene Anleitung bereits bekannt ist, kann der Host sie direkt in den Kontext geben. Muss die Stelle erst gefunden werden, dient RAG der Suche über geeignete, berechtigte Revisionen. Für den aktuellen Wartungsstand ist das führende Fachsystem die Quelle, nicht ein älterer Index. Bei einer kombinierten Frage gehören Dokumentrevision und Fundstelle zum ersten Satz, System und Abrufzeit zum zweiten. Die [MCP-Tools-Spezifikation](https://modelcontextprotocol.io/specification/2025-11-25/server/tools) beschreibt den Aufruf von Werkzeugen; fachliche Autorität und Rechte muss die Anwendung passend zur Datenquelle durchsetzen.

**Keine Ergebnisse zusammenraten.** „Im berechtigten Ergebnis kein Eintrag“ ist nicht gleich „die Prüfung fand nicht statt“. Einen ordentlichen Nichttreffer, einen Berechtigungsfehler und einen ausgefallenen Connector getrennt behandeln. Wenn der Ausgang einer Prüfung nicht aktenkundig ist, nur den belegten Anleitungsteil beantworten und den Status als unbekannt kennzeichnen.

### Qwen und Gemma: Beantwortbare und unbeantwortbare Fälle separat werten

[Michael Hosts lokaler Vergleich](https://lnkd.in/p/eTrKEYrJ) meldet unter seinen Bedingungen 70 % gegenüber 46 % bestandene **beantwortbare** Fachfragen (Qwen4/Gemma 4). Bei Fragen ohne Beleg berichtet er 10 % gegenüber 0–1 % erfundene Antworten. Die veröffentlichten Werte sind ein Erfahrungsbericht: Aus ihnen lassen sich weder eine allgemeine Modellrangliste noch genaue Ergebnisse für eine konkrete andere Modellversion, Hardware oder parallele Last ableiten. Ausgaberate und Wartezeit bis zur ersten Antwort getrennt ansehen.

**Kleine eigene Prüfreihe, nicht ausgeführt:** Derselbe freigegebene Dokumentstand und dieselben Fragen, Quellenfilter sowie Abbruchgrenzen für beide Modellvarianten. Erst nur den Retrieval-Treffer prüfen; danach Antworttreue für belegte Fragen und falsche Behauptungen bei fehlendem Beleg separat zählen. Ergänzend Zeit bis zum ersten Text, Ende-zu-Ende-Latenz und Parallelbetrieb messen. Wenn eine Variante ohne Beleg häufig rät, ist höherer Durchsatz allein kein Freigabegrund. [SQuAD 2.0 als Methodenquelle für unbeantwortbare Fragen](https://aclanthology.org/P18-2124/). Quellen geprüft am 12.12.2026; kein eigener Modelllauf.
