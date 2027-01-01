---
title: "Lokale Embeddings mit Ollama und LM Studio wechseln"
kind: guide
updated: 2027-01-01
tags: [rag, embeddings, ollama, lm-studio, postgresql, pgvector]
---

# Lokale Embeddings mit Ollama und LM Studio wechseln

## Fakten

Ollama dokumentiert `POST /api/embed` mit einem Text oder einer Liste als Eingabe. LM Studio dokumentiert den OpenAI-kompatiblen Endpunkt `POST /v1/embeddings`. pgvector unterstützt exakte Vektorsuche und approximative HNSW- und IVFFlat-Indizes. Ein gleiches API-Format oder eine gleiche Dimension garantiert keinen gemeinsamen Embedding-Raum.

## Einordnung

Implementiere eine kleine Provider-Grenze. Speichere pro Index eine feste Kombination aus Modell-ID und Revision, Dimension, Distanzmetrik und Version der Chunking-Strategie. Indexiere Dokumente und Suchanfragen konsistent. Ein neues Embedding-Modell kommt in einen separaten Index; erst nach Vergleich der Treffer umschalten. Anwendungsseitig jede gelieferte Vektordimension prüfen. API-, Runtime-, Modell- und Datenlizenzen getrennt bewerten.

Ein Retrieval-Index ist kein vollständiges Agentengedächtnis: Für langlebige Entscheidungen sind Herkunft, Gültigkeit und Änderungen wichtiger als Ähnlichkeit allein. Ableitungen bei einer gelöschten oder korrigierten Quelle gezielt entfernen bzw. neu berechnen.

## Praxischeck

1. Zehn öffentliche Markdown-Dateien an Überschriften aufteilen; Dateipfad, Abschnitt und Commit-SHA mitführen.
2. Zwanzig Fragen mit erwarteten Quellenabschnitten erfassen, darunter Fragen ohne Antwort im Korpus.
3. Mit exakter Suche beginnen. `Recall@5` für Fragen mit erwarteter Quelle und Fehlantworten bei den übrigen Fragen getrennt messen; danach erst prüfen, ob ein ANN-Index nötig ist.
4. Bei Wechsel des Modells dieselben Fragen erneut laufen lassen. Keine inhaltliche Gleichwertigkeit aus der technischen API-Kompatibilität ableiten.

## Gefilterte Suche: Zugriff und Recall getrennt messen

Das [Handbuchlabor](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/vector_search.py) filtert vor der exakten Suche. Bei [pgvector mit ANN](https://github.com/pgvector/pgvector#filtering) kann ein restriktiver Filter nach dem Indexscan dazu führen, dass weniger als k zulässige Kandidaten übrig bleiben. Iterative Scans können zusätzliche Kandidaten sammeln. Sie sind kein Ersatz für Zugriffskontrolle: Die Datenbankabfrage muss die zulässigen Dokumente begrenzen, bevor Ergebnisse an einen Reranker oder ein Modell gehen. Als Baseline exakte Suche derselben zulässigen Teilmenge verwenden, nicht globale Nachbarn. Miss Recall, p95 und zu kurze Trefferlisten; **unzulässige Treffer sind ein separates Fail-Kriterium**. Details im [Quellenreview](../agentic/handbuch-quellenreview.md#stichprobe-2-exakte-acl-suche-ist-keine-garantie-für-ann-recall).


## Praxisprobe: RLS schützt Zeilen, aber nicht den ANN-Recall

**Gemessen am 07.12.2026:** [Ausführbares Labor](../../beispiele/rag-ann-rls/README.md), 5.000 synthetische dreidimensionale Vektoren, zwölf feste Suchvektoren, k=10. Linux x86_64, Node 24.22.3, PGlite 0.6.1 (eingebettetes PostgreSQL/WASM, gemeldete Serverversion `19.0`) und pgvector-Erweiterung `0.8.7` aus `@electric-sql/pglite-pgvector@0.1.1`. Kein nativer PostgreSQL-Server oder Embedding-Dienst. Zwei frische Datenbanken und ein zusätzlicher Lauf nach frischem `npm ci --offline` lieferten dieselbe Ergebnisdatei.

Dieselbe nicht privilegierte Rolle führt exakte Suche, HNSW mit `ef_search=40` und HNSW mit `iterative_scan=strict_order` aus. Nur RLS setzt den Scope der Abfrage. Das Labor prüft exemplarisch pro Modus und Scope den Plan: `Seq Scan` plus Sortierung für exakt, `Index Scan` auf dem HNSW-Index für beide ANN-Pfade. Die genaue Referenz liefert in jeder der 36 Scope/Query-Kombinationen zehn zulässige IDs. Recall@10 ist der Anteil dieser Referenz-IDs, die ANN zurückgibt. Unterfüllung zählt separat, weil die Referenz in jedem Fall zehn Treffer liefern konnte.

| Sichtbarer Bestand | HNSW Recall@10, zu kurze Listen | Iterativer HNSW Recall@10, zu kurze Listen |
| --- | --- | --- |
| 1 % (50 Zeilen) | 3,3 %, 12/12 | 100 %, 0/12 |
| 10 % (500 Zeilen) | 46,7 %, 11/12 | 100 %, 0/12 |
| 50 % (2.500 Zeilen) | 100 %, 0/12 | 100 %, 0/12 |

**Separater Zugriffstest:** Keine der ausgegebenen IDs lag außerhalb ihres Scopes. Eine vierte Rolle ohne zulässige Zeilen erhielt null Treffer. Deaktivierte RLS innerhalb einer zurückgerollten Transaktion im synthetischen Test zeigte für diese Rolle zehn unerlaubte Treffer; nach Rollback wieder null. Das bestätigt die Empfindlichkeit des Orakels, nicht die Sicherheit einer realen Anwendungs-/Identitätskette.

**Folgerung:** Bei kleiner zulässiger Teilmenge zuerst exakte Suche messen; nicht von „keine fremden Zeilen“ auf gute Treffermenge schließen. Der iterative Scan verbesserte Recall in dieser Fixture, ersetzt aber weder RLS noch die Prüfung des tatsächlich gewählten Query-Plans. Hier wurden angeforderte Pläne erzwungen und anschließend geprüft; keine Aussage zur Planner-Auswahl im realen Betrieb. Der nächste Schritt ist ein nativer Serverlauf mit realistischeren Dimensionen, Datenverteilungen, kaltem/warmem Cache und p95. Aus diesen WASM-Läufen keine Latenz-, Durchsatz- oder Produktionszusagen ableiten. Mechanismen: [pgvector Filtering](https://github.com/pgvector/pgvector#filtering), [PostgreSQL RLS](https://www.postgresql.org/docs/18/ddl-rowsecurity.html) und [EXPLAIN](https://www.postgresql.org/docs/18/using-explain.html).

### Fachprüfung: Gleichstand an Rang k ist kein verpasster Nahbereich

**Geprüft am 13.12.2026.** Das vorhandene [ANN-Labor](../../beispiele/rag-ann-rls/lab.mjs) vergleicht die gelieferten IDs mit einer exakten Referenz und sortiert dafür nur nach Distanz. Das misst Übereinstimmung mit **dieser Trefferliste**. Bei gleicher Distanz am letzten Platz sind ohne zweite Sortierregel mehrere exakte Top-k-Listen möglich. [PostgreSQL 18 zu `LIMIT`](https://www.postgresql.org/docs/18/queries-limit.html) warnt vor nicht eindeutig sortierten Teilmengen; [`ORDER BY`](https://www.postgresql.org/docs/18/queries-order.html) kann eine zweite Sortierspalte zur Auflösung verwenden. In der gespeicherten Laborprobe wurde nicht geprüft, ob ein Gleichstand am Rand auftritt. Deshalb ist das hier eine Grenze der Auswertung, keine nachträgliche Korrektur ihres Messergebnisses.

**Kleine Rechenprobe:** Bei k=3 sind A und B echt näher, C, D und E gleich weit entfernt. Wenn die Referenz A/B/C liefert und die Suche A/B/D, ergibt der reine ID-Vergleich 2/3. Für eine distanztolerante Auswertung zählen A und B plus höchstens ein Treffer aus der Gleichstandsgruppe: hier 3/3. Die Rechnung wurde mit synthetischen Listen nachvollzogen, nicht in PostgreSQL ausgeführt.

**Für die eigene Abnahme:** Eine exakte Referenz mit Distanz und stabiler ID sortieren, wenn die Oberfläche deterministische IDs verlangt. Wenn der Test dagegen die Distanzqualität isolieren soll, Gleichstandsgruppe am k-ten Abstand sichtbar machen und eine solche Mehrfachlösung zulassen. Einen zweiten Sortierschlüssel nicht blind in die ANN-Abfrage übernehmen: den dadurch tatsächlich gewählten Plan separat prüfen. Scope, unzulässige IDs und Unterfüllung bleiben harte, getrennte Prüfungen. Das konkretisiert die Trennung von Kandidatengenerierung und Rangqualität aus [Handbuch Kap. 8.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/05_Hybrid_Search_und_Reranking.md).

## Praxisprobe: Git-Zitat ist nicht automatisch aktuell

Ein Index kann Text finden, den es in der aktuellen Quelle nicht mehr gibt. [Kap. 8.5 des Handbuchs](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/05_Hybrid_Search_und_Reranking.md) trennt Rangqualität von Aktualität. Die Probe macht diese Grenze an zwei realen Adaptern messbar: [SQLite FTS5](https://www.sqlite.org/fts5.html) liefert Kandidaten, [Git `<revision>:<path>`](https://git-scm.com/docs/gitrevisions) bestimmt die vorhandene Datei im vom Host gewählten Snapshot.

**Ausgeführt am 06.12.2026:** Linux x86_64, Git 2.56.1, Python 3.12.16, SQLite 3.53.1. Zwei Läufe mit jeweils **4/4 Tests**, frische synthetische Repositories. Der Index enthält den ersten Commit, vier Dokumentausschnitte und das alte Suchwort. Im Folgecommit bleibt eine Datei unverändert, eine ändert sich, eine wird gelöscht und eine umbenannt.

| Abnahme für den Folgecommit | Beobachtung |
| --- | --- |
| Alten FTS-Treffern ungeprüft vertrauen | 4 Kandidaten, davon 3 am alten Pfad nicht mehr gültig. |
| Nur exakte Gleichheit der Commit-SHAs zulassen | 0 gültige Treffer; auch der unveränderte Text fällt heraus. |
| Aktuellen Commit einmal fixieren, Git-Blob am selben Pfad vergleichen und Zeilen neu aus dem Snapshot lesen | 1 gültiges Zitat; 1 Änderung und 2 fehlende alte Pfade getrennt erkannt. Ein zusätzlicher sachfremder Commit ändert das gültige Zitat nicht. |

Doppelte Abschnittstitel im selben Markdown zeigen, warum eine Überschrift allein nicht eindeutig ist. Ein konkretes Zitat trägt Repo/Scope, gewählten Commit, Pfad und Zeilenbereich; Titel dient zur Orientierung. Der gelöschte Text ist im älteren Git-Snapshot weiterhin nachlesbar, aber kein aktueller Treffer. Beim Umbenennen wird nicht geraten: gezielt neu indexieren. Die weggelassenen Ergebnisse sollten sichtbare Reindex-Hinweise sein, nicht als leere Antwort kaschiert werden.

**Grenze:** Der Blobvergleich ist ein konservativer Frischecheck auf Dateiebene, kein Autorisierungsnachweis, kein semantischer Abschnittsvergleich und keine Verfolgung von Umbenennungen. Er kennt nicht den Inhalt noch nicht indexierter Dateien und sagt nichts über Änderungen nach Wahl des Snapshots. Ein produktiver Adapter muss Grant und Scope unabhängig prüfen; historische Inhalte nur bei ausdrücklich historischer Anfrage und zulässigem Zugriff verwenden. Kein Embedding, Reranker, Modell oder ANN in diesem Versuch ausgeführt.

[Reproduktionscode](../../beispiele/rag-git-zitate/test_git_citations.py): vom Repository-Stamm `python3 beispiele/rag-git-zitate/test_git_citations.py -v`.
## Praxisprobe: Ein Widerruf darf nicht auf den Reindex warten

**Ausgeführt am 07.12.2026:** Zwei Läufe mit jeweils **5/5 Tests** auf Linux x86_64, Python 3.12.16 und SQLite 3.53.1 mit FTS5 und WAL. Zwei synthetische Dokumente und zwei getrennte Identitäten. Der Retrieval-Adapter filtert mit einem Join gegen die Freigabe und gibt nur Referenzen mit Freigabegeneration aus. Der Context Builder prüft Identität, Freigabe und Generation erneut, bevor er Text übernimmt. Zwei Verbindungen und explizite Transaktionsgrenzen legen die Reihenfolge fest; kein Sleep, kein Modell.

| Fall | Beobachtung |
| --- | --- |
| Freigabe unverändert | Jede Identität findet ihr Dokument. Der Context Builder verwirft die Referenz der anderen Identität. |
| Widerruf vor der Suche | Der Rohindex liefert weiterhin 2 Treffer. Die betroffene Identität erhält keinen Kandidaten, die andere weiterhin ihren Text. |
| Widerruf nach der Suche | Der zuvor zulässige Kandidat enthält nur eine Referenz. Die aktuelle Prüfung liefert keinen Text. |
| Erneute Prüfung in derselben offenen Lesetransaktion | Der alte WAL-Snapshot sieht die alte Freigabe auch nach dem Commit des Widerrufs. Die Prüfung über eine frische Verbindung verwirft dieselbe Referenz. |
| Widerruf und Wiederfreigabe | Die Referenz aus Generation 1 bleibt unbrauchbar; eine neue Suche liefert Generation 3. Ohne Generationsvergleich schlug diese Regression wie erwartet fehl. |

**Einordnung:** [Kap. 8.4 mit dem Vektorlabor](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/04_Vektordatenbanken.md) begrenzt Kandidaten bereits im Retrieval. Das bleibt nötig; die Probe ergänzt die Prüfung in einer späteren Pipeline-Stufe. Sie bestätigt die dokumentierte [Snapshot-Isolation in SQLite](https://www.sqlite.org/isolation.html) für dieses Fixture. Eine frische Verbindung ist hier nur das Mittel für einen frischen Lesestand, keine allgemeine Sicherheitsanforderung an Connection Pooling. In einer verteilten Architektur genügt ein neuer Read auf einer verzögerten Replica oder einem alten Cache nicht. Prüfe vor jedem externen Reranker oder Modell, der den Text zu sehen bekommt; auch eine Wiedervorlage aus Cache oder Queue muss erneut geprüft werden.

**Grenze:** Der Versuch belegt die Sequenz bis zum Lesen des Texts, nicht das Rennen zwischen letzter Prüfung und tatsächlichem Versand. Dafür braucht ein Produkt eine explizite Zusage, ab welchem bestätigten Zeitpunkt ein Widerruf für laufende Auslieferungen gilt, und einen passenden Test am echten Gateway. Bereits gesendete Inhalte werden nicht zurückgerufen. Kein ANN, keine Netzwerkauslieferung, kein gemessener Recall während eines Reindex. FTS-Treffer, Zugriff und Reindex damit getrennt bewerten.

[Reproduktionscode](../../beispiele/rag-git-zitate/test_rag_grants.py): vom Repository-Stamm `python3 beispiele/rag-git-zitate/test_rag_grants.py -v`.

### Beim erneuten Prüfen zählt der Lesestand, nicht die Verbindung

Mit [Python 3.12 und `sqlite3.connect(..., autocommit=False)`](https://docs.python.org/3.12/library/sqlite3.html#transaction-control-via-the-autocommit-attribute) öffnet der Treiber auch nach `rollback()` wieder eine Transaktion. SQLite legt den WAL-Lesestand bei [`BEGIN DEFERRED`](https://www.sqlite.org/lang_transaction.html#deferred_immediate_and_exclusive_transactions) aber erst beim ersten Tabellenzugriff fest. Deshalb zeigt `in_transaction == True` allein nicht, ob die Prüfung einen alten Stand sieht.

**Gegenprobe, 20.12.2026 (Python 3.12.16, SQLite 3.55.0):** In einer temporären WAL-Datenbank setzt eine zweite Verbindung die Testfreigabe von `1` auf `0` und bestätigt die Änderung. Wer vor diesem Commit gelesen hatte und in derselben Lesetransaktion bleibt, sieht weiter `1`. Wer die Transaktion früher geöffnet, aber erst nach dem Commit auf die Tabelle zugreift, sieht `0`. Auch derselbe Leser sieht nach `rollback()` beim ersten neuen Tabellenzugriff `0`. In SQLite-Autocommit sahen zwei vollständig gelesene Einzelabfragen die jeweils bestätigten Werte `0` und `1`.

Für einen reinen Berechtigungscheck also einen neuen, maßgeblichen Lesestand herstellen und ihn im Test kontrollieren. Kein pauschales `rollback()` auf fremden oder schreibenden Transaktionen: Die Anwendung muss die Prüfeinheit selbst besitzen. Die Probe belegt weder das Verhalten eines Replica-Caches noch eine atomare Sperre zwischen Prüfung und Datenausgabe.

### SQLite data_version ist ein Cache-Hinweis, keine Freigabe

[`PRAGMA data_version`](https://sqlite.org/pragma.html#pragma_data_version) ist für den Vergleich auf derselben SQLite-Verbindung gedacht. Eigene Commits ändern den Wert auf dieser Verbindung nicht. Werte aus zwei Verbindungen sind nicht als gemeinsame Versionsnummer vergleichbar. Auch eine Cache-Prüfung mit diesem Signal braucht den richtigen Lesestand.

**Vier Gegenproben, 20.12.2026 (Python 3.12.16, SQLite 3.55.0, WAL):** Zwei Verbindungen betrachten eine synthetische Freigabe (`1` = erteilt, `0` = entzogen). Die Leseverbindung legt ihren Snapshot jeweils mit einem Tabellenzugriff fest; die Tests warten nicht auf Zeitabläufe.

| Zwischen zwei Abfragen auf derselben Verbindung | Beobachtung |
| --- | --- |
| Diese Verbindung entzieht die Freigabe und committet | Wert der Freigabe ändert sich, `data_version` nicht. |
| Andere Verbindung entzieht und committet; Leser hat keine offene Lesetransaktion | `data_version` ändert sich, die Abfrage sieht den Widerruf. |
| Andere Verbindung entzieht und committet; Leser hat den älteren WAL-Snapshot bereits geöffnet | `data_version` und Freigabe bleiben zunächst alt. Erst nach Ende der Lesetransaktion werden beide Änderungen sichtbar. |
| Andere Verbindung ändert die Freigabe und rollt zurück | Weder Signal noch Freigabe ändern sich. |

Für einen UI- oder Retrieval-Cache ist das Signal ein möglicher Anlass zum Neuladen, kein Beweis, dass eine bestimmte Freigabe unverändert ist. Eigene Schreibvorgänge müssen den betroffenen Cache zudem separat aktualisieren oder verwerfen. Vor Übernahme von Text aus einem gespeicherten Treffer den aktuellen Zugriff und die konkrete Quellrevision aus einem maßgeblichen Lesestand prüfen. Der Versuch belegt keinen Schutz vor einem Widerruf zwischen Prüfung und Ausgabe. Kein .NET-Treiber-, Modell- oder Lasttest.

Eine konkrete .NET-Referenz für OCR-Fallback, Indexgeneration und Seitenanker ist die [PDF-Inhaltssuche am Jellyfin-Beispiel](dotnet-pdf-inhaltssuche.md).

## Versuchsplan: Widerruf vor Antwort, Stream und Replay

**Befund aus Primärquellen (08.12.2026):** PostgreSQL 18 verwendet bei `READ COMMITTED` einen neuen Sichtstand pro Anweisung, während `REPEATABLE READ` spätere fremde Commits in einer laufenden Transaktion nicht sichtbar macht. Eine frische Prüfung sieht einen bereits committeten Widerruf, bindet aber nicht den nachfolgenden HTTP-Schreibvorgang. In ASP.NET Core 10 reicht ein `BodyWriter.FlushAsync` Daten an den darunterliegenden Response-Body weiter; `HttpResponse.HasStarted` bezieht sich auf die Header und ist kein Nachweis, welche Inhaltsbytes ein Client empfangen hat. Im SSE-Standard dient `Last-Event-ID` der Wiederverbindung, nicht der Autorisierung gespeicherter Ereignisse. [PostgreSQL 18](https://www.postgresql.org/docs/18/transaction-iso.html) · [ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/request-response?view=aspnetcore-10.0) · [HasStarted](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.http.httpresponse.hasstarted?view=aspnetcore-10.0) · [WHATWG SSE](https://html.spec.whatwg.org/multipage/server-sent-events.html#the-last-event-id-header).

**Entwurf:** Für widerrufbare Inhalte zunächst gepufferte Modellantwort, dazu optional inhaltsfreie Fortschrittsmeldungen. Vor der finalen Ausgabe die tatsächlich in den Modellkontext übernommenen Quellenrevisionen und Freigabegenerationen für den Empfänger frisch prüfen. Nur die angezeigten Zitate zu prüfen reicht nicht: Die Antwort kann Inhalte paraphrasieren, die nicht zitiert wurden. Bei erkanntem Widerruf den Entwurf verwerfen; eine neue Antwort nur auf erneut geprüftem Kontext erzeugen. Antwortcache, Download und SSE-Replay sind eigenständige Auslieferungen. Weder ein alter Cursor noch eine vorherige erfolgreiche Prüfung berechtigt zu ihnen.

**Offene Garantie:** Eine frische Prüfung und ein anschließendes Schreiben lassen ein Zeitfenster. Für die strengere Zusage „keine neue serverseitige Ausgabe nach bestätigtem Widerruf“ müssen Widerrufsbestätigung und Übergabe an den Ausgabekanal an einem gemeinsamen Entscheidungspunkt geordnet sein. Das ist ein zusätzlicher Vertrag, keine Folge von SQL-Isolation. Bei mehreren Gateway-Instanzen genügt ein lokaler Lock nicht. Schon an den Transport übergebene Bytes können erst später beim Empfänger ankommen; bereits beobachtete Inhalte lassen sich nicht zurückziehen. Ein Anbieteraufruf hat wiederum eine eigene Grenze: Ein späterer Ausgabestopp holt bereits ans Modell gesendeten Kontext nicht zurück.

| Deterministischer Haltepunkt | Abnahme am synthetischen HTTP-Client |
| --- | --- |
| Modellkontext gegeben, Entwurf fertig, finale Prüfung noch blockiert | Widerruf committen, Prüfung freigeben. Kein vertrauliches Markerwort in Body, Zitaten oder Replay; ungefährlicher Status bleibt möglich. |
| Prüfung erlaubt, erster Ausgabeschritt noch blockiert | Widerruf bestätigen, dann Ausgabe freigeben. Ohne gemeinsamen Entscheidungspunkt ist dies die erwartete rote Kontrolle für die strengere Zusage. |
| Erster Frame empfangen, nächster Frame noch blockiert | Nach Widerruf keine weitere Inhaltsübergabe ab der vereinbarten Grenze; bereits empfangener Frame bleibt sichtbar. Reconnect mit altem Cursor und erneut erteilter Freigabe darf keinen Entwurf der alten Generation ausliefern. |

Mit zwei unabhängigen Identitäten und einem synthetischen, **unzitierten** Quellenmarker prüfen; erlaubter Kontrolllauf muss den Marker tatsächlich erhalten. SQL-Commit, Gateway-Ausgabe und beobachtete Client-Bytes getrennt aufzeichnen. Zuerst Loopback/Kestrel mit Synchronisationssignalen statt Sleeps, anschließend bei Bedarf dieselbe Messung hinter dem tatsächlichen Proxy. **Teillauf ausgeführt (09.12.2026 MEZ):** Ein echter .NET-10-Kestrel-Server auf Loopback und ein eigener HTTP-Client haben vier Fälle bestanden: initialer SSE-Marker, widerrufener gepufferter Entwurf (403, leerer Body), weiterhin erlaubte Kontrollidentität und alter SSE-Cursor nach Wiederfreigabe (nur inhaltsfreie Stoppmeldung). Der Widerruf fand zwischen Entwurf und finaler Prüfung statt. Das Labor prüft weder das Rennen **nach** dieser Prüfung noch Flush-/Proxy-Verhalten, Datenbank oder Produktionsauthentisierung. [Quellcode und Bedingungen](../../beispiele/rag-http-auslieferung/README.md).

Das [Handbuchkapitel 8.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/06_Agentic_RAG.md) fordert Host-Zugriffskontrolle und Zitatprüfung; sein [Vektorlabor](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/vector_search.py) prüft den vorgelagerten Suchschritt, nicht diese Transportgrenze.

## .NET-Praxisprobe: Volltextphrase ist keine exakte ID-Suche

Eine Suche nach einer bekannten Ticket-ID, einem Fehlercode oder einem Symbol hat eine andere Erfolgsbedingung als Volltext. [FTS5-Phrasen](https://sqlite.org/fts5.html#fts5_phrases) vergleichen Folgen von Tokens, nicht die ursprüngliche Zeichenfolge. Nach den [Regeln von unicode61](https://sqlite.org/fts5.html#unicode61_tokenizer) sind Satzzeichen standardmäßig Trennzeichen. Der SQL-Parameter bindet einen Wert, verhindert aber nicht, dass `MATCH` diesen Wert als eigene Suchsprache auswertet. Erst die [FTS5-Quotierung](https://sqlite.org/fts5.html#fts5_strings) macht aus den betreffenden Zeichen eine Phrase; auch das macht aus FTS keine Feldgleichheit.

**Ausgeführt:** Linux x86_64, .NET SDK 10.0.404, Microsoft.Data.Sqlite 10.0.15 und native SQLite 3.53.3. Vier synthetische Dokumente: `OPS-17`, `OPS 17` und `OPS‑17` in Team A, zusätzlich dieselbe echte ID in Team B. Der dritte Text nutzt einen geschützten Bindestrich (U+2011). Die Proben verwenden immer den angegebenen Team-Scope; das ist kein Nachweis einer Benutzerautorisierung.

| Abfrage in Team A | Beobachtetes Ergebnis |
| --- | --- |
| Gebundener MATCH-Wert `OPS-17` ohne FTS-Quotierung | SQLite meldet einen Fehler in der Match-Auswertung. |
| Phrase `"OPS-17"` mit Standard-Tokenizer | Alle drei Schreibweisen erscheinen. |
| Dieselbe Phrase mit ASCII-Bindestrich als Tokenbestandteil | Nur `OPS-17` erscheint. Aber die Wortsuche nach `OPS` findet dieses Dokument dann nicht mehr. |
| Typisierter ID-Lookup nach `ops-17` (ASCII-Regel und Großschreibung) | Genau das gewünschte Objekt. Dieselbe ID ist in Team B ein anderes Objekt. |

[Fixture, Lockfile und Ergebnis](../../beispiele/fts5-identifikatoren/README.md): neun Prüfungen zweimal mit identischer Ausgabe; die Negativkontrolle ersetzt den expliziten Lookup durch die Volltextphrase und scheitert an drei statt einem Treffer. Kein Modell, kein Ranking- oder Geschwindigkeitstest.

**Entscheidung:** Bekannte IDs als typisierte Schlüssel im autorisierten Namensraum nachschlagen. Volltext für Wörter und Phrasen, Embeddings für Bedeutung nutzen. Treffer erst auf Dokumentrevision und Scope prüfen, dann fusionieren; ein optionaler lexikalischer Treffer ist kein Ersatz, wenn eine exakte ID angefragt war. Ob Leerzeichen, führende Nullen, Großschreibung oder Unicode-Striche gleich sind, legt das Fachschema fest, nicht der Tokenizer. [Handbuch Kap. 8.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/05_Hybrid_Search_und_Reranking.md) empfiehlt lexikalische Suche für Kennungen; diese Probe ergänzt die Grenze zwischen lexikalischem Signal und verbindlicher Identität.

## Quellen

- [Ollama: Generate embeddings](https://docs.ollama.com/api/embed)
- [LM Studio: Embeddings](https://lmstudio.ai/docs/developer/openai-compat/embeddings)
- [pgvector: Indexing und Lizenzhinweise](https://github.com/pgvector/pgvector#indexing)


## Quellennotiz: Backup-Vollständigkeit ist eine andere Abnahme als RLS

**Dokumentierter Mechanismus (.NET-unabhängig, PostgreSQL 18):** `pg_dump` setzt standardmäßig `row_security=off`. Das schaltet RLS für eine eingeschränkte Rolle nicht aus. PostgreSQL meldet einen Fehler, wenn eine Policy Zeilen filtern würde. `--enable-row-security` erlaubt dagegen bewusst einen Dump mit dem für die Rolle sichtbaren Ausschnitt. Bei Datenwiederherstellung unter RLS sind `COPY FROM` und `INSERT` nicht austauschbar. Siehe [RLS-Referenz](https://www.postgresql.org/docs/18/ddl-rowsecurity.html), [pg_dump](https://www.postgresql.org/docs/18/app-pgdump.html) und [pg_restore](https://www.postgresql.org/docs/18/app-pgrestore.html).

**Konsequenz für einen mandantenfähigen RAG-Index:** Plattform-Backup und einzelner Mandantenexport als verschiedene Artefakte benennen. Für das Plattform-Backup eine getrennte, kontrollierte Backup-Rolle und ein unverwechselbares Restore-Testziel vorsehen; der Retriever behält die eingeschränkte Anwendungsrolle. Kein automatischer Wechsel auf einen gefilterten Dump, wenn das Vollbackup scheitert. Ein grüner Export beweist weder, dass alle Mandanten enthalten sind, noch dass die Zielrechte nach dem Restore stimmen.

**Vorgesehene Abnahme, nicht ausgeführt:** Zwei isolierte synthetische Mandanten mit disjunkten Referenz-IDs. Den Standard-Dump mit der eingeschränkten Rolle als kontrollierte Ablehnung erwarten; einen absichtlichen Mandantenexport nach Restore auf genau dessen Referenz-IDs prüfen. Den getrennten Voll-Dump in einer zweiten Zielumgebung prüfen: beide ID-Mengen samt Zuordnungen vorhanden, die ursprünglichen Anwendungsrollen sehen jeweils weiterhin nur ihren Scope. Exitcode und Vollständigkeit sind verschiedene Prüfschritte. [Handbuch Kap. 8.4](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/04_Vektordatenbanken.md) benennt Backups als eigene Betriebsdimension; das Vektorlabor prüft diese nicht.

## Quellennotiz: RLS und mandantenbezogene Schlüssel schützen verschiedene Dinge

**Dokumentierter Mechanismus (PostgreSQL 18):** Interne Integritätsprüfungen für Eindeutigkeit, Primär- und Fremdschlüssel laufen unabhängig von der Zeilensichtbarkeit durch RLS. Die PostgreSQL-Dokumentation warnt davor, daraus eine Vertraulichkeitsgarantie für Schreibpfade abzuleiten. [Row Security Policies](https://www.postgresql.org/docs/18/ddl-rowsecurity.html) · [CREATE POLICY – Notes](https://www.postgresql.org/docs/18/sql-createpolicy.html) · [Constraints](https://www.postgresql.org/docs/18/ddl-constraints.html).

**Entwurfsregel für einen mandantenfähigen RAG-Index:** Wenn die Dokument-ID fachlich pro Mandant vergeben wird, muss auch ihre Eindeutigkeit den Mandanten enthalten. Referenzen vom Chunk auf das Dokument sollten beide Schlüsselbestandteile binden, damit die Datenbank die Mandantenzuordnung als Teil der Beziehung prüft. Das ersetzt keine RLS-Regeln für Rollen und Operationen. Die lesende Retrieval-Rolle erhält keine Schreibrechte; ein getrennt autorisierter Indexer verarbeitet nur den Scope seines Auftrags.

**Vorgesehene Abnahme, nicht ausgeführt:** Eine synthetische gleichlautende Dokument-ID darf für zwei getrennte Mandanten jeweils regulär eingespielt werden. Der Indexer muss einen Chunk ohne passendes Dokument im eigenen Scope zurückweisen; keine versehentliche Anbindung an einen anderen Mandanten. Der Retriever darf nur die eigene Dokumentreferenz und deren eigene Chunks ausgeben. [Handbuch Kap. 8.4](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/04_Vektordatenbanken.md) und [das exakte Vektorlabor](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/vector_search.py) behandeln die Retrieval-Seite; die relationale Integritätsprüfung ergänzt sie.

## Hugging Face Cookbook: Reranking, Eval-Cache und Belege getrennt prüfen

Der vollständige Quellenreview steht unter [Hugging Face Cookbook: Reranking, Eval-Cache und Belege getrennt prüfen](hugging-face-cookbook-rag-evaluation.md).

[HTTP-Folgeprobe in Kestrel und Python](widerruf-und-http-auslieferungsgrenze.md): erste Prüfung, finale Entscheidung und tatsächlich vom Client gelesener Frame getrennt; vier synthetische Fälle je Sprache.

## Zu langer Text, zu kurzer Vektor: zwei getrennte Regeln

**Quellcodeprüfung vom 11.12.2026 für Ollama v0.15.5, nativer Endpunkt `POST /api/embed`.** Nach einem passenden 400-Fehler kann der [Handler](https://github.com/ollama/ollama/blob/v0.15.5/server/routes.go#L713-L754) eine zu lange Eingabe auf einen Token-Präfix begrenzen und wiederholen. `truncate: false` schaltet diesen automatischen Kürzungsversuch ab. Ein erfolgreicher Request mit Standardwert belegt damit nicht, dass der gesamte Text eingeflossen ist. Die separate [Dimensionslogik](https://github.com/ollama/ollama/blob/v0.15.5/server/routes.go#L759-L776) kürzt und normalisiert den ausgegebenen Vektor erneut, wenn eine positive kleinere Dimension angefordert ist. Eine größere Dimension füllt der Handler nicht mit zusätzlichen Werten auf.

**Für den Import:** Eingabegrenze, Kürzungsentscheidung und tatsächlich zurückgegebene Dimension getrennt prüfen. Lege fest, ob eine zu lange Passage kontrolliert geteilt oder abgelehnt wird; indiziere sie nicht stillschweigend als vollständig. Die gleiche Vektorlänge beweist keinen kompatiblen Embedding-Raum; siehe [Handbuch Kap. 8.2](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/02_Embeddings.md). Eine synthetische Probe mit einer eindeutigen Zeile am Ende einer langen Passage kann die Importgrenze sichtbar machen. Kein eigener Modelltest und keine Übertragung auf LM Studio oder andere API-Versionen.

### Ollama v0.40.26: Strikte Eingabe ist endpunktspezifisch

**Gezielte Versionsprüfung am 29.12.2026.** Die ältere Aussage oben gilt nur für v0.15.5. Die beiden nativen Handler unterscheiden sich inzwischen konkret:

| Grenze | v0.15.5 | v0.40.26 (lokaler Runner, Text) |
| --- | --- | --- |
| Zu langer Eingabetext, Standard | Erst Embedding versuchen; bei 400 und zu vielen Tokens auf Präfix kürzen und erneut versuchen. | Vorab tokenisieren, Kontextlimit (inkl. BOS/EOS) berücksichtigen, bei Bedarf kürzen. Überschreitung beim Runner mit 413 kann einen zweiten Versuch unter Berücksichtigung von NumBatch auslösen. Andere Runner-Fehler, etwa 400, werden nicht als Kürzungsanlass behandelt. |
| Explizit truncate=false | Kein automatischer Kürzungsretry. | Vorabtokenisierung mit Ablehnung bei Überschreitung (400); kein Kürzungsretry bei 413. |
| Positive angeforderte Dimension | Nur bei kleinerer als gelieferter Länge kürzen und erneut normalisieren. Größere Anforderung wird nicht erfüllt, aber auch nicht deshalb abgelehnt. | Größere Anforderung wird abgelehnt. Meldet der Runner eine nichtleere Liste trainierter Dimensionen, muss die angeforderte Dimension darin vorkommen. Eine zulässige kleinere Dimension wird gekürzt und erneut normalisiert. |

Belege: [gepinnt v0.15.5, Eingabe und Retry](https://github.com/ollama/ollama/blob/8a4b77f9daccc2509596753c0cb5564918b4ada0/server/routes.go#L713-L754) und [Dimensionen](https://github.com/ollama/ollama/blob/8a4b77f9daccc2509596753c0cb5564918b4ada0/server/routes.go#L759-L778); [gepinnt v0.40.26, Tokenisierung, Limits und Runner-Fehler](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/server/routes.go#L1251-L1366) sowie [Dimensions-/Batchlogik](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/server/routes.go#L1368-L1432). Der Server kann zusätzlich Cloud-Modelle und Medieneingaben behandeln; diese Untersuchung gilt ausdrücklich nicht für diese anderen Pfade.

**Nicht blind auf OpenAI-Kompatibilität übertragen:** Der native [EmbedRequest](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/api/types.go#L786-L824) enthält truncate und options. Das [kompatible Request-Modell](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/openai.go#L105-L110) enthält diese Felder nicht. Die [Middleware für /v1/embeddings](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/middleware/openai.go#L496-L544) erstellt für den nativen Handler einen neuen Request nur aus Modell, Input und Dimension. Ein zusätzlich gesendetes truncate=false darf daher nicht als transportierter strikter Vertrag behandelt werden. Für einen strikten lokalen Ollama-Import den nativen /api/embed ausdrücklich verwenden oder den konkreten kompatiblen Adapter gesondert gegen überlange Eingaben testen. Keine Aussage über LM Studio oder einen anderen OpenAI-kompatiblen Anbieter.

**Batch-Nachweis:** Der Handler legt einen Vektorplatz je Input an, schreibt das Ergebnis an die ursprüngliche Position und summiert die zurückgegebenen Tokenzahlen. Bei einem Fehler in der Gruppe liefert er einen Fehler statt einer normalen erfolgreichen Vektorliste. Daraus folgt keine Datenbanktransaktion beim Importeur. Die Summe prompt_eval_count enthält keine Kürzungsmarkierung pro Eingang; auch der [OpenAI-Response-Konverter](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/openai.go#L565-L596) verwendet die Summe als Prompt-/Total-Tokens. Ein einzelner erfolgreich zurückgegebener Batch mit richtiger Vektoranzahl ist deshalb kein Beweis, dass jeder ursprüngliche Chunk vollständig verarbeitet wurde. Die offizielle [API-Dokumentation](https://docs.ollama.com/api/embed) nennt truncate mit Standard true und dokumentiert die Gesamt-Tokenzahl; sie ersetzt nicht den versionsgebundenen Middleware-Abgleich.

**Ausgeführte synthetische Host-Probe:** [Python-Import-Gate](../../beispiele/ollama-embedding-import/README.md), Python 3.12.16, neun Fälle zweimal grün. Zwei künstliche 2D-Vektoren; Route, expliziter Kürzungswunsch, HTTP-Fehler, leere Eingabe, Antwortanzahl, Dimension, ungültige oder Nullvektoren werden getrennt geprüft. Als rein rechnerische Negativkontrolle besitzen unterschiedliche hypothetische Tokenverteilungen (4,4) und (2,6) dieselbe Summe 8. Das ist weder ein tatsächlicher Tokenizerbefund noch ein Nachweis, dass Ollama solche Verteilungen für eine bestimmte Eingabe erzeugt. Die Probe verhindert ein stilles Akzeptieren einer nicht vereinbarten Route; sie testet keine Server-, SDK- oder Modelllaufzeit.

**Importempfehlung:** Für jedes Modell-/Indexprofil die Verbindungsroute und Kürzungsregel festlegen, die Modellrevision separat verifizieren, bei Überlänge den Chunk kontrolliert aufteilen oder als fehlgeschlagen vormerken, Antwortanzahl, Dimension und endliche Nicht-Null-Vektoren vor der Publikation prüfen. Tags wie 768 allein beweisen weder Vollständigkeit noch Modellraum. Das [Handbuch Kap. 8.2](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/02_Embeddings.md) fordert bereits kompatible Modelle, Eingabeformat und Normalisierung; der neue Befund erweitert diese Abnahme um den endpunktspezifischen Vertrag. Die nächste getrennte Laufzeitprüfung wäre ein gepinntes lokales Embedding-Modell mit kurzer und absichtlich überlanger Passage und eindeutiger Schlussmarke, mit und ohne truncate sowie unterschiedlichen Dimensionen. Kein Modell dafür in diesem Lauf heruntergeladen.

## pgvector: Sortierte Treffer sind nicht automatisch die besten k

**Gezielte Quellenprüfung vom 11.12.2026.** [pgvector v0.8.1: Iterative Index Scans](https://github.com/pgvector/pgvector/blob/v0.8.1/README.md#iterative-index-scans) unterscheidet `strict_order` (Distanzreihenfolge der gelieferten Treffer) von `relaxed_order` (kleine Abweichungen in dieser Reihenfolge sind möglich). Für den zweiten Fall dokumentiert pgvector eine materialisierte CTE mit äußerer Sortierung; ab PostgreSQL 17 nutzt das Beispiel `ORDER BY distance + 0`. Die äußere Sortierung kann nur Kandidaten umordnen, die die CTE tatsächlich geliefert hat. Sie kann weder fehlende Treffer nachholen noch die Gleichheit mit exaktem Top-k garantieren.

**Indexgrenze nachgeprüft, pgvector v0.8.1:** [HNSW](https://github.com/pgvector/pgvector/blob/v0.8.1/src/hnsw.c#L20-L26) registriert `strict_order` und `relaxed_order`; [IVFFlat](https://github.com/pgvector/pgvector/blob/v0.8.1/src/ivfflat.c#L23-L28) bietet neben `off` nur `relaxed_order`. Ein Beispiel mit HNSW und `strict_order` lässt sich daher nicht durch Umbenennen der Einstellung auf IVFFlat übertragen. Der [README-Hinweis zur äußeren CTE-Bedingung](https://github.com/pgvector/pgvector/blob/v0.8.1/README.md#iterative-index-scans) betrifft einen **Distanzschwellenwert**, nicht Mandantengrenze oder fachliche Berechtigungen. Die Scope-Bedingung gehört in die innere SQL-Abfrage. Das heißt nicht, dass die Indeximplementierung nur erlaubte Vektoren durchsucht: Bei approximativen Indizes kann der [SQL-Filter erst nach dem Indexscan](https://github.com/pgvector/pgvector/blob/v0.8.1/README.md#filtering) greifen. Das verringert unter Umständen die Trefferzahl innerhalb des erlaubten Scopes. Sichtbare Ergebnisse dürfen trotzdem nur aus dem autorisierten Scope stammen; Datenbankrolle und RLS sind getrennt zu prüfen. Quellcodeprüfung, kein neuer SQL-Lauf.

**Für den Abgleich:** Scope und Zugriffsschutz bleiben in der Datenbankabfrage, bevor Kandidaten außerhalb der DB sichtbar werden. Für das Urteil über den Kandidatenpool unter derselben Anwendungsrolle (1) keine fremde ID, (2) Recall gegenüber exaktem Top-k, (3) Trefferzahl und (4) die Distanzreihenfolge getrennt prüfen. Der [bisherige PGlite-Test](../../beispiele/rag-ann-rls/README.md) misst `strict_order`, nicht `relaxed_order` mit äußerer Sortierung. Die [Handbuchgrundlage 8.4](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/04_Vektordatenbanken.md) trennt exakte und approximative Suche; diese Quellenprüfung konkretisiert die Sortiergrenze.

**Nicht ausgeführt:** Eine native Zielversion mit identischen Query-/Scope-Fällen für strikt, entspannt und entspannt plus äußerer Sortierung vergleichen. Erwartet: Äußere Sortierung ordnet die übergebene Menge; sie ändert deren IDs nicht und ist deshalb kein Recall-Gewinn. Wenn eine Variante im Test mehr Kandidaten vor dem abschließenden Limit lädt, ist das eine getrennte Änderung mit eigener Recall- und Latenzprüfung.

## pgvector 1.0.0: HNSW und IVFFlat starten unterschiedlich

**Quellenprüfung vom 11.12.2026.** Der [Changelog zu pgvector 1.0.0](https://github.com/pgvector/pgvector/blob/5ffa949c3f286ec8fe3b37ec4c17dd24d2522afc/CHANGELOG.md#100-2026-12-08) meldet iterative HNSW-Scans standardmäßig aktiv. Im exakten Release-Quellstand registriert [HNSW](https://github.com/pgvector/pgvector/blob/5ffa949c3f286ec8fe3b37ec4c17dd24d2522afc/src/hnsw.c#L107-L109) den Standard als `strict_order`, während [IVFFlat](https://github.com/pgvector/pgvector/blob/5ffa949c3f286ec8fe3b37ec4c17dd24d2522afc/src/ivfflat.c#L69-L71) bei `off` bleibt. `strict_order` ordnet die gefundenen Kandidaten und macht ANN nicht zu exakter Suche. Bestehende Einstellungen können die Defaults überschreiben; die frühere PGlite-Messung mit 0.8.7 ist deshalb kein 1.0.0-Messergebnis.

**IVFFlat: Startbudget geändert, iterative Scans weiterhin separat.** Der [0.8.7-Quellstand](https://github.com/pgvector/pgvector/blob/v0.8.7/src/ivfflat.h#L54-L61) setzt standardmäßig einen Probe an. Der [1.0.0-Quellstand](https://github.com/pgvector/pgvector/blob/5ffa949c3f286ec8fe3b37ec4c17dd24d2522afc/src/ivfflat.h#L60-L67) setzt stattdessen den Stellvertreterwert `-1`. Laut [Release-README, Query Options](https://github.com/pgvector/pgvector/blob/5ffa949c3f286ec8fe3b37ec4c17dd24d2522afc/README.md#query-options-1) steht er für `sqrt(lists)`. Deshalb ist der mit `SHOW ivfflat.probes` angezeigte Wert `-1` keine negative Zahl besuchter Listen. Ein fest konfigurierter Wert bleibt von diesem Wechsel des Defaults zu unterscheiden. Zuerst Indexparameter, effektive Einstellung und Plan erfassen; Recall und Latenz nicht allein auf die Versionsnummer zurückführen. Quellenprüfung 12.12.2026, kein Upgrade oder Lasttest.

Für einen späteren Vorher-Nachher-Vergleich je Index die aktive Einstellung (z. B. `SHOW hnsw.iterative_scan`), tatsächlichen Plan, Recall und Latenz gemeinsam erfassen. Der [Paket-Metadatensatz](https://github.com/pgvector/pgvector/blob/5ffa949c3f286ec8fe3b37ec4c17dd24d2522afc/META.json#L13-L17) verlangt für 1.0.0 PostgreSQL 15+. Das ist ein Versionsbeleg, keine Empfehlung, eine ungepatchte Minor-Version einzusetzen. Keine native Messung oder Upgrade-Probe.

### Cosine Similarity anzeigen, aber nach der rohen Distanz suchen

**Fachprüfung am 13.12.2026:** Die Aussage zur Reihenfolge und zum Kandidatenumfang oben bleibt richtig. Ergänzung zur tatsächlichen Nutzung des Index: Im [gepinnten pgvector-Stand 1.0.0](https://github.com/pgvector/pgvector/blob/5ffa949c3f286ec8fe3b37ec4c17dd24d2522afc/README.md#L847-L862) verlangt die indexfähige Top-k-Abfrage den passenden Distanzoperator aufsteigend in `ORDER BY` und ein `LIMIT`. Für Cosine ist `ORDER BY embedding <=> $1 LIMIT 10` bei passender Operator-Klasse eine indexfähige Form; der Planner kann trotzdem einen anderen Plan wählen. Die mathematisch entsprechende Sortierung `ORDER BY 1 - (embedding <=> $1) DESC LIMIT 10` ist dafür nicht indexfähig. Wer Ähnlichkeit anzeigen will, kann sie im `SELECT` berechnen, ohne die Sortierform der Kandidatensuche zu ändern.

**Gegenprobe, nicht ausgeführt:** Beide SQL-Formen mit identischem Parameter, gleicher Operator-Klasse, demselben Scope und denselben Daten per `EXPLAIN` nebeneinander prüfen. Die ungeeignete Form darf in dieser Testfrage nicht als ANN-Indexpfad gewertet werden, auch wenn sie dieselben Treffer liefert. Erst danach Recall gegenüber einer exakten, gleich gefilterten Referenz bewerten. Der Plan ist ein anderer Nachweis als die fachliche Trefferqualität.

## Fehlende Embeddings und Nullvektoren vor der Suche unterscheiden

**Quellenprüfung 11.12.2026, pgvector 1.0.0.** Die Referenz nennt für [HNSW](https://github.com/pgvector/pgvector/blob/5ffa949c3f286ec8fe3b37ec4c17dd24d2522afc/README.md#L889-L900) und [IVFFlat](https://github.com/pgvector/pgvector/blob/5ffa949c3f286ec8fe3b37ec4c17dd24d2522afc/README.md#L907-L919) zwei Sonderfälle: SQL-`NULL` wird nicht indiziert; Nullvektoren (alle Komponenten null) bleiben bei Cosine Distance ebenfalls außerhalb des Index. Eine Zeile kann also vorhanden sein und durch die Zugriffsprüfung kommen, ohne bei der ANN-Suche einen Kandidaten zu liefern. Iterative Scans können solche nicht indizierten Zeilen nicht zurückholen.

Für einen Indexlauf daher getrennt zählen: Dokumente ohne Embedding, abgelehnte Nullvektoren bei Cosine und gültige indexierbare Embeddings. Prüfe Dimension und Norm vor dem Schreiben; ersetze ein fehlgeschlagenes Embedding nicht still durch einen Nullvektor. Der zulässige Volltextpfad bleibt davon getrennt. Das folgt aus dem dokumentierten Indexverhalten; in dieser Nachprüfung wurde kein Laufzeit- oder Recall-Test ausgeführt.

## Praxisprobe: Ein endlicher Float32-Vektor garantiert keine brauchbare Cosine Distance

**Quellenstand 01.01.2027:** Im [pgvector-Original 0.8.7](https://github.com/pgvector/pgvector/blob/v0.8.7/src/vector.c#L650-L695) werden das Skalarprodukt und beide Quadratsummen für `<=>` zunächst in Float32 akkumuliert. Erst danach wird für die Division nach Double konvertiert. Dagegen multipliziert [vector_norm](https://github.com/pgvector/pgvector/blob/v0.8.7/src/vector.c#L767-L786) die Komponenten bereits als Double. Der [1.0.0-Stand](https://github.com/pgvector/pgvector/blob/5ffa949c3f286ec8fe3b37ec4c17dd24d2522afc/src/vecutils.c#L47-L63) enthält die gleiche Akkumulationsform im ausgelagerten `vecutils.c`. In beiden Fällen kann der mathematische Wert definiert sein, obwohl ein Float32-Zwischenergebnis unter- oder überläuft. Die [mathematische Erklärung in Handbuch 8.2](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/02_Embeddings.md) ist konsistent; sie ist keine Zusicherung der numerischen Implementierung.

**Tatsächlich ausgeführt:** [Reproducer im vorhandenen Vektorlabor](../../beispiele/rag-ann-rls/README.md#cosine-distance-und-float32-grenzen), PGlite 0.6.1 (PostgreSQL 19.0/WASM), pgvector 0.8.7 aus dem bestehenden gelockten Paket, Node 24.24.0/Linux x64. Acht künstliche zweidimensionale Vektorpaare. SQL prüft `vector_norm(a)`, `a <=> b` sowie `l2_normalize(a) <=> l2_normalize(b)`. Die C#/.NET-10.0.15- und Python-3.12.16-Referenzen runden die Eingaben erst auf Float32 und berechnen anschließend die Einheitvektoren und deren Distanz in Double. Sie sind unabhängige mathematische Kontrollen, keine Reimplementierung des SQL-Operators.

| Vektor a / b | Norm a | Rohe SQL-Distanz | SQL nach Normalisierung | mathematische Referenz |
| --- | --- | --- | --- | --- |
| (1,0) / (1,0) | 1 | 0 | 0 | 0 |
| (1,0) / (-1,0) | positiv | 2 | 2 | 2 |
| (1,0) / (0,1) | positiv | 1 | 1 | 1 |
| (10⁻³⁰,0) / (1,0) | positiv | 0 | 0 | 0 |
| (10³⁰,0) / (1,0) | positiv | 1 | 0 | 0 |
| (10³⁰,0) / (10³⁰,0) | positiv | NaN | 0 | 0 |
| (10⁻³⁰,0) / (10⁻³⁰,0) | positiv | NaN | 0 | 0 |
| (0,0) / (1,0) | 0 | NaN | NaN | nicht definiert |

Im großen Einheitvektor-Fall ist die **rohe Distanz sogar endlich, aber fachlich falsch**: Der große Vektor zeigt in dieselbe Richtung, die SQL-Distanz meldet trotzdem 1. Das kleine asymmetrische Paar trifft hier den Sollwert 0; das beweist nicht, dass andere kleine Vektoren unproblematisch sind. In der 0.8.7-Probe liefert der vorherige `l2_normalize`-Schritt für die sieben nichtleeren Paare die mathematisch erwartete Distanz. Der echte Nullvektor bleibt undefiniert und ist kein Normalisierungserfolg. Positive `vector_norm` allein ist kein Distanznachweis.

**Für die eigene Abnahme:** Endliche Werte, Dimension, positive Norm und die zum Modell/Metrik-Profil passende Normalisierung getrennt prüfen. Wenn Cosine vorgesehen ist, Query- und Dokumentpfad gemeinsam festlegen und eine repräsentative Stichprobe mit tatsächlicher SQL-Distanz gegen eine unabhängige Referenz vergleichen; nicht nur NaN/Infinity, sondern auch endlich-falsche Werte als Fehler erfassen. Unzulässige Nullvektoren nicht als gültige Kandidaten zählen. Die vorhandene Index-/Metrik-Konfiguration entscheidet, ob Normalisierung passend ist; diese acht Achsenbeispiele begründen keine allgemeine Umstellung des produktiven Modells oder der Metrik. **Grenze:** nur 0.8.7-WASM-Laufzeit, 1.0.0 nur Quelle; kein nativer PostgreSQL-, ANN-/Indexplan-, Modell-, Last-, allgemeiner Numerik- oder Produktionsnachweis.

## Suchanfrage und Dokument unterschiedlich vorbereiten

**Quellenprüfung vom 11.12.2026.** Die [Modellkarte für Qwen3-Embedding-0.6B am gepinnten Stand](https://huggingface.co/Qwen/Qwen3-Embedding-0.6B/blob/97b0c614be4d77ee51c0cef4e5f07c00f9eb65b3/README.md) zeigt asymmetrische Aufbereitung: In Sentence Transformers erhält die Suche `prompt_name="query"`, der Dokumenttext keinen solchen Prompt. Das reine Transformers-Beispiel setzt die Aufgabenbeschreibung explizit vor die Suchanfrage. Aus einem einheitlichen HTTP-Feld `input` folgt nicht, dass die Runtime das Modellprompt ergänzt. Bei manueller Aufbereitung und SDK-Prompt nicht beides gleichzeitig aktivieren. Bei anderen Modellen deren eigene Regeln prüfen.

Die folgenden beiden synthetischen Beispiele illustrieren nur die gleiche Vorformatierung wie das Transformers-Beispiel, keinen Aufruf und keine behauptete Verbesserung:

```python
query_input = f"Instruct: {task}\nQuery:{query}"
document_input = passage
```

```csharp
var queryInput = $"Instruct: {task}\nQuery:{query}";
var documentInput = passage;
```

**Für die Ablage:** Modellrevision, Dokumentaufbereitung und Anfrageprompt getrennt versionieren. Eine reine Änderung der Suchanweisung lässt vorhandene Dokumentvektoren technisch unverändert; ihre Trefferqualität trotzdem erneut vergleichen. Ändert sich die Dokumentaufbereitung oder der Embedding-Raum, den Index getrennt neu aufbauen. Kein SDK-, Ollama- oder Qualitätslauf in dieser Quellenprüfung.

### Partieller Index: Den tatsächlichen Plan der parametrisierten Suche prüfen

**Quellenprüfung: PostgreSQL 18, 13.12.2026.** Einen [partiellen Index](https://www.postgresql.org/docs/18/indexes-partial.html) kann der Planner nur berücksichtigen, wenn er aus der Abfragebedingung auf das Indexprädikat schließen kann. Beispiel: Ein Index erfasst nur aktive Dokumente. Ein generischer Plan kann aus `is_active = $2` nicht ableiten, dass immer aktive Dokumente gemeint sind. Wenn ein Endpunkt ausschließlich aktive Dokumente sucht, kann die feste fachliche Bedingung im SQL selbst stehen; Vektor und andere variable Eingaben bleiben Parameter. Ein [Custom Plan](https://www.postgresql.org/docs/18/sql-prepare.html) kann Parameterwerte beim Planen berücksichtigen. Keine der Varianten garantiert, dass der Index nach Kostenabwägung gewählt wird. Ein partieller Index ist keine Zugriffskontrolle.

**Synthetische Abnahmeidee, nicht ausgeführt:** Generischen und wertgebundenen Plan mit gleicher Abfrage und Datenverteilung vergleichen. [`EXPLAIN (GENERIC_PLAN)`](https://www.postgresql.org/docs/18/sql-explain.html) zeigt nur den generischen Plan ohne Messung; es lässt sich nicht mit `ANALYZE` kombinieren. Separat den tatsächlich verwendeten Plan und die Trefferqualität messen. Kein eigener Datenbanklauf.

### PostgreSQL 18: Serverplan und Antwortzeit des Clients getrennt messen

[PostgreSQL 18: `EXPLAIN`, Option `SERIALIZE`](https://www.postgresql.org/docs/18/sql-explain.html) führt bei `EXPLAIN (ANALYZE, SERIALIZE TEXT)` zusätzlich die Umwandlung der Ergebniszeilen ins Textformat aus; `SERIALIZE BINARY` prüft entsprechend das Binärformat. Standardmäßig wird diese Umwandlung ausgelassen. Auch mit `SERIALIZE` sendet `EXPLAIN` die Ergebniszeilen nicht zum Client. Das misst folglich weder Netzwerkübertragung noch das Einlesen durch die Anwendung.

**Version und Messschalter:** Die [Release Notes zu PostgreSQL 17](https://www.postgresql.org/docs/17/release-17.html) führen `EXPLAIN ... SERIALIZE` bereits als Neuerung auf. Für die oben genannte PostgreSQL-18-Prüfung gilt: Mit `TIMING OFF` werden die Zeiten der einzelnen Planknoten und die Serialisierungszeit nicht gesondert gemessen. Die Laufzeit der gesamten Anweisung wird weiterhin gemessen. Fehlende Einzelzeit also nicht als null Millisekunden protokollieren. [Referenz: `SERIALIZE` und `TIMING`](https://www.postgresql.org/docs/18/sql-explain.html).

**Abnahmevorschlag, nicht ausgeführt:** Bei der Suche einmal nur IDs/Abstände und einmal dieselben Treffer samt Text messen. Serverplan, Größe und Ausgabeformat der Antwort sowie die gemessene Zeit bis zum vollständigen Einlesen im Client getrennt protokollieren. Mit identischem Rechtefilter und identischen Treffern vergleichen. Schneller Indexzugriff allein belegt keine kurze Antwortzeit bei vielen Textpassagen. Quellenprüfung: 13.12.2026.

## Embedding-Antworten: JSON-Floats und Base64 sind verschiedene Formate

Quellenprüfung am 14.12.2026: Die [.NET-Methoden](https://github.com/openai/openai-dotnet/blob/eea51b8cb99a525765b478fe9ba4587a02197d60/OpenAI/src/Custom/Embeddings/EmbeddingClient.cs#L254-L315) für einzelne bzw. mehrere Texte verlangen im geprüften Stand Base64; das [.NET-Antwortobjekt](https://github.com/openai/openai-dotnet/blob/eea51b8cb99a525765b478fe9ba4587a02197d60/OpenAI/src/Custom/Embeddings/OpenAIEmbedding.cs#L56-L69) akzeptiert Base64-Strings und JSON-Arrays und stellt `ToFloats()` bereit. Der [geprüfte Python-SDK-Pfad](https://github.com/openai/openai-python/blob/249599d8c6a48288735a5815cbabbd52c03f13de/src/openai/lib/_parsing/_embeddings.py) verlangt ebenfalls Base64, wenn `encoding_format` fehlt, und konvertiert dann String-Antworten zu Float-Listen. Bei ausdrücklich gesetztem Format lässt dieser Python-Nachbearbeitungspfad die Antwort unverändert. Damit kann derselbe Server für zwei scheinbar gleiche Aufrufe unterschiedliche Darstellungen liefern, obwohl das Modell unverändert ist.

Die Aussage gilt für die verlinkten Commit-Stände, nicht für jedes alte oder neue SDK und nicht automatisch für [Ollamas nativen Endpunkt](https://docs.ollama.com/api/embed) oder [LM Studios kompatiblen Endpunkt](https://lmstudio.ai/docs/developer/openai-compat/embeddings). Für einen Adaptertest zunächst dieselben künstlichen Vektorelemente als Array und als Base64-kodierte Float32-Bytes prüfen. Danach getrennt auf Rückgabereihenfolge, Anzahl, Dimension und endliche Werte achten. Gleiche Zahlen beweisen in dieser Prüfung nur die Dekodierung; gleicher Embedding-Raum oder Modellrevision sind andere Abnahmepunkte. Kein SDK-, Modell- oder Serverlauf in dieser Quellenprüfung.


### Praxisprobe: Ein Embedding-Batch braucht eine eindeutige Indexzuordnung

Zwei gültige Vektoren können dem jeweils falschen Dokument zugeordnet werden, selbst wenn Anzahl, Dimension, Modellkennung und Format korrekt aussehen. Speichere beim Start eines Batch-Aufrufs eine unveränderliche Zuordnung von Eingabeposition zu Chunk-ID und Revision; ordne Ergebnisse nach dem Vertrag des tatsächlich verwendeten Endpunkts zu, nicht nach der Abschlussreihenfolge parallel arbeitender Tasks.

**Quellenstand 31.12.2026:** [Ollama v0.40.26, nativer EmbedHandler](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/server/routes.go#L1369-L1427) reserviert ein Array in Eingabelänge, schreibt die Ergebnisse der parallelen Arbeit gezielt in `embeddings[i]` und wartet vor der Antwort auf die Gruppe. Der native [EmbedResponse](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/api/types.go) enthält dieses Array ohne einzelnen Index. Der [Kompatibilitätskonverter](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/openai.go#L567-L604) übernimmt diese Position als explizites `index`-Feld und kodiert Base64 als Little-Endian-Float32. Das ist ein belegter Vertrag dieses Ollama-Stands, nicht eine Zusicherung aller kompatiblen Server. Das [Python-Embedding-Antwortmodell](https://github.com/openai/openai-python/blob/249599d8c6a48288735a5815cbabbd52c03f13de/src/openai/types/embedding.py) und der [Parser](https://github.com/openai/openai-python/blob/249599d8c6a48288735a5815cbabbd52c03f13de/src/openai/lib/_parsing/_embeddings.py) führen den Index bzw. dekodieren die Werte in der vorhandenen Liste; das allein ist keine Prüfung einer vollständigen, eindeutigen Indexmenge. Die [.NET-Collection](https://github.com/openai/openai-dotnet/blob/eea51b8cb99a525765b478fe9ba4587a02197d60/OpenAI/src/Custom/Embeddings/OpenAIEmbeddingCollection.cs) kapselt die gelieferten Elemente. Die SDKs wurden in dieser Probe nicht ausgeführt.

**Eigene Host-Prüfung mit künstlichen Daten:** Zwei Eingabe-IDs A und B, jeweils zwei Float32-Koordinaten. Der native Vertrag ist positionsbezogen. Beim explizit indizierten Vertrag wird zunächst die vollständige Menge 0 bis n−1 erwartet, ohne Doppelbelegung; erst danach entsteht die Zuordnung zu den beim Request erfassten IDs. Die im Test absichtlich vertauschte Antwort ist kein beobachteter Fehler von Ollama.

| Fall | Konkretes Ergebnis |
| --- | --- |
| Native Antwort in Eingabereihenfolge | A=(1,0), B=(0,1) |
| Native Antwort absichtlich vertauscht | Formal gültig, A=(0,1), B=(1,0); der Adapter kann die Vertauschung ohne Zusatzbelege nicht erkennen. |
| Indizierte Antwort in Reihenfolge | A=(1,0), B=(0,1) |
| Indizierte Antwort vertauscht, Array und Base64 gemischt | Indexgemäß wieder A=(1,0), B=(0,1); falsches Zip liefert A=(0,1), B=(1,0). |
| Doppelte, fehlende, zu große, negative, String- oder Boolean-Indizes | Kompletter Batch abgewiesen. |
| Falsche Dimension, zu kurze Base64-Bytes, NaN, Nullvektor oder zu kurze native Antwort | Kompletter Batch abgewiesen. |

**Ausgeführt:** [Gemeinsame Fixture und zwei Reproducer](../../beispiele/embedding-batch-zuordnung/README.md), Python 3.12.16 und .NET 10.0.15 / SDK 10.0.404, Linux x64; 16 Fälle und separate negative Zip-Kontrolle. Beide Ausgaben stimmen überein. Das Prüfgate ist eine eigene, kleine Host-Policy mit ausdrücklich gewähltem Modus, kein allgemeiner JSON- oder Base64-Konformitätstest. Es erkennt keinen absichtlich falsch beschrifteten Index und prüft nicht, ob die Vektoren tatsächlich aus dem behaupteten Modell stammen. Keine SDK-, HTTP-, Modell-, Datenbank- oder atomare Publikationsausführung.

**Konsequenz:** Vor Indexeintrag und Zitatausgabe den kompletten Batch mit der erfassten Eingabe-ID, Revision und Modellgeneration abgleichen. Nur wenn der Anbieter die Positionszuordnung für die native Route belegt, diese als Vertrag benutzen. Bei expliziten Indizes die Zielslots eindeutig belegen oder aus Sicherheitsgründen eine abweichende Reihenfolge ablehnen, statt Werte unbemerkt an andere Dokumente zu hängen. Eine falsche Beschriftung kann beide Methoden täuschen; bekannte einzelne Referenzeingaben sind ein separater Integrationstest. [Handbuch Kap. 8.2](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/02_Embeddings.md) ist zur Modell-/Dimensionsgrenze konsistent; die Zuordnung ist eine zusätzliche Host-Aufgabe.

## FTS5: Akzente entfernen ist keine sprachliche Umschrift

Für durchsuchbare PDFs und andere mehrsprachige Quellen ist die Tokenisierung Teil des Suchvertrags. [SQLite `unicode61`](https://sqlite.org/fts5.html#unicode61_tokenizer) unterscheidet `remove_diacritics 0` (beibehalten), `1` (Standard mit einer dokumentierten Ausnahme für bestimmte vorkomponierte Buchstaben mit mehreren diakritischen Zeichen) und `2` (Akzente bei lateinischen Zeichen auch in diesen Fällen entfernen).

**Geprüft mit CPython 3.12.16 und SQLite 3.55.0:** Neun Prüfungen an künstlichen FTS5-Tabellen im Arbeitsspeicher. `Muller` findet `Müller` bei Einstellung `1` und `2`, aber nicht bei `0`. Bei `2` bleiben `Müller` und `Mueller` verschiedene Suchwörter; `STRASSE` trifft `Strasse`, nicht `Straße`. `Ho` trifft die vorkomponierte Form `Hộ` bei `2`, nicht bei `1`; die kanonisch zerlegte Form trifft schon bei `1`. Das gespeicherte Textfeld blieb unverändert. Kein PDF-Parser, Embedding-Modell oder produktiver Index war beteiligt.

Lege die Suchvarianten ausdrücklich fest und teste dazu erwartete Treffer **und** Nichttreffer. Wenn eine Anwendung `Mueller` auch als `Müller` finden soll, sind explizite Varianten eine separate Produktentscheidung. Originaltext und Seitenherkunft der Fundstelle bleiben erhalten; technisch exakte Kennungen weiterhin als Feldgleichheit prüfen.

## Praxisprobe: Ähnlichkeitsgrenze ist kein Vollständigkeitsnachweis

**Quellenprüfung am 25.12.2026:** [Cormack, Clarke und Büttcher, SIGIR 2009, Abschnitt 1](https://cormack.uwaterloo.ca/cormack/cormacksigir09-rrf.pdf) definiert Reciprocal Rank Fusion (RRF) anhand der Rangpositionen, nicht der ursprünglichen Ähnlichkeitswerte. Der dort gewählte Parameter 60 beeinflusst die Ranggewichtung, ist aber keine kalibrierte Qualitäts- oder Ähnlichkeitsschwelle. Die [Elasticsearch-RRF-Referenz](https://www.elastic.co/docs/reference/elasticsearch/rest-apis/reciprocal-rank-fusion) verdeutlicht zusätzlich die vorgelagerten begrenzten Kandidatenlisten und den Beitrag eines Dokuments aus nur einer Rangliste. Ein RRF-Score von 0,016 ist weder eine Cosine Similarity von 0,016 noch eine Wahrscheinlichkeit für eine richtige Antwort. Das [Handbuch Kap. 8.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/05_Hybrid_Search_und_Reranking.md) trennt Rangfusion, Kandidatengenerierung und Reranking entsprechend.

**Praktische Gegenprobe:** Fünf künstliche Dokument-IDs, vorgegebene lexikalische Rangliste C/A, Relevanz A/B/D, feste zweidimensionale Vektoren für A, B, C und E; D besitzt keinen Vektor. C ist lexikalisch gefunden, aber irrelevant. Cosine Similarity zu (1,0) liegt für A und B oberhalb 0,75, für C und E darunter. Das sind bewusst konstruierte Werte; die Grenze ist keine Empfehlung für ein tatsächliches Modell. In beiden Programmen gilt als ausdrücklich gewählte Fehlerpolitik: Ein erkannter ungültiger Eintrag macht den semantischen Beitrag unbrauchbar; ein lediglich fehlender oder gültiger, zu niedrig bewerteter Eintrag nicht. RRF fusioniert nur die zugelassenen semantischen Ränge mit der vorgegebenen lexikalischen Liste.

| Fall | Fehlend / ungültig / unter Grenze | Ausgegebene Reihenfolge | Relevante Treffer / Referenz | Fehlertreffer |
| --- | --- | --- | --- | --- |
| Ohne Ähnlichkeitsgrenze | 1 / 0 / 0 | A, C, B, E | 2/3 | 2 |
| Grenze 0,75 | 1 / 0 / 2 | A, C, B | 2/3 | 1 |
| Grenze 0,99 | 1 / 0 / 4 | C, A | 1/3 | 1 |
| B veraltet, Grenze 0,75 | 1 / 1 / 2 | C, A | 1/3 | 1 |
| B Nullvektor, Grenze 0,75 | 1 / 1 / 2 | C, A | 1/3 | 1 |
| Kein Vektorbestand | 5 / 0 / 0 | C, A | 1/3 | 1 |

**Ausgeführt:** Python 3.12.16 und .NET 10.0.404 (Runtime 10.0.15), Linux x86_64. Sechs Fälle plus zwei Gegenproben mit NaN bzw. ungültigem Grenzwert pro Sprache, jeweils zweimal bytegleich. [Ausführbare Rechenprobe und feste Ausgangsdaten](../../beispiele/rag-ranking-grenzen/README.md). Kein echtes FTS, kein ANN, kein Modell, keine Last- oder Laufzeitmessung. Es handelt sich nicht um eine produktive Zugriffs- oder Revisionsprüfung.

**Folgerung:** Die Grenze entfernt hier E, aber C bleibt über die lexikalische Rangliste vorhanden. Weil D in keiner Kandidatenliste vorkommt, kann RRF D nicht auffinden. Eine vollständige Rangliste der vorhandenen Vektoren ist deshalb kein Nachweis der Abdeckung aller Dokumente. Auch der [geprüfte pgvector-Stand 1.0.0](https://github.com/pgvector/pgvector/blob/5ffa949c3f286ec8fe3b37ec4c17dd24d2522afc/README.md#L889-L919) unterscheidet fehlende und bei Cosine nicht indizierte Nullvektoren; eine erweiterte ANN-Kandidatensuche kann solche Einträge nicht wiederherstellen. Gültige Einträge unter einer gewählten Grenze dagegen wurden in der Probe tatsächlich bewertet und bewusst ausgeschlossen.

**Abnahme für eine Anwendung:** Vorab zulässige Referenzbelege und den Korpusstand festlegen; Indexabdeckung, fehlgeschlagene oder veraltete Vektoren, gültige Treffer unter der modellbezogenen Grenze und RRF-Resultate separat zählen. Für Fragen ohne zulässigen Beleg begründeten Belegverzicht statt eines erfundenen Recall-Werts prüfen. An denselben Fragen die unabhängige FTS-Basis und den Hybridmodus vergleichen, einschließlich Kandidatenbudget, Latenz und Zugriffskontrolle. Eine niedrige Ähnlichkeit nicht als Index- oder Integritätsfehler zählen. Die Indexfrische und der Rechtefilter bleiben getrennte Fail-Kriterien.

## Praxisprobe: Trigram-Teilstrings sind kein universeller Suchvertrag

Eine Code- oder Dokumentensuche soll auch kurze Textteile und Zeichen wie Unterstrich oder Prozent finden. Dafür reicht es nicht, eine Wortsuche durch den FTS5-Trigram-Tokenizer auszutauschen. Die [SQLite-FTS5-Dokumentation](https://www.sqlite.org/fts5.html#the_trigram_tokenizer) unterscheidet MATCH von LIKE/GLOB: MATCH kann keine Teilstrings mit weniger als drei Unicode-Zeichen finden. Für LIKE/GLOB ohne ausreichend lange zusammenhängende Literalfolge kann ein vollständiger Scan notwendig sein; mit ESCAPE ist laut Dokumentation die Trigram-LIKE-Optimierung nicht verfügbar. Die [SQL-LIKE-Semantik](https://www.sqlite.org/lang_expr.html#the_like_glob_regexp_match_and_extract_operators) behandelt Prozent und Unterstrich als Musterzeichen und hat standardmäßig nur ASCII-Case-Folding.

**Eigene Laufzeitprobe, 29.12.2026:** Python 3.12.16 mit SQLite 3.55.0 und C#/.NET 10.0.15 mit Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3, Linux x64. Dieselben acht fiktiven Texte in einer frischen In-Memory-FTS5-Tabelle mit `tokenize='trigram'`. Je elf gebundene Abfragen, Treffer-ID und Plantext unabhängig pro Adapter geprüft.

| Eingabe/Ausdruck | Beobachtete IDs | Bedeutung |
| --- | --- | --- |
| MATCH-Phrase AB / LIKE %AB% | keine / 1, 2 | kurzer Teilstring braucht einen anderen Suchweg |
| MATCH-Phrase AB_ | 1 | Unterstrich ist im Trigram-Text hier Bestandteil |
| LIKE %AB_12% / LIKE %AB!_12% ESCAPE '!' | 1, 2 / 1 | Musterzeichen sonst nicht literal |
| MATCH-Phrase 😀y / x😀y | keine / 3 | UTF-16-Länge darf die Drei-Zeichen-Grenze nicht bestimmen |
| MATCH-Phrase äpf / LIKE %äpf% | 5, 6 / 6 | unterschiedliche nicht-ASCII-Groß-/Kleinschreibung |
| LIKE %100%% / LIKE %100!%% ESCAPE '!' | 7, 8 / 7 | auch das Prozent braucht bei literaler Suche Behandlung |

ID 1 enthält AB_12, ID 2 ABX12, ID 3 x😀y, ID 4 xy, ID 5 Äpfel, ID 6 äpfel, ID 7 a100%, ID 8 a100X. Die Planbeschreibungen endeten in beiden Versionen bei MATCH auf M0, bei LIKE ohne ESCAPE auf L0, bei LIKE mit ESCAPE auf einem leeren Indexsuffix. Auch die kurze LIKE-Abfrage hatte L0: Der Plantext allein belegt deshalb keine Nutzung selektiver Trigram-Kandidaten oder einen Performancegewinn. Keine Laufzeitmessung durchgeführt.

**Empfehlung:** Den Suchmodus ausdrücklich definieren: exakte Kennung, Wortsuche, literal gemeinter Teilstring oder bewusstes Wildcard-Muster. Für literal gemeinte LIKE-Muster Escape-Zeichen vor den Wildcards selbst escapen, Parameter binden und ESCAPE-Klausel setzen; eine separate zulässige Kurztextstrategie vorsehen. Bei einer UI in .NET Unicode-Skalarwerte statt String.Length für die Trigram-Mindestlänge berücksichtigen. Keine automatische Normalisierung oder Case-Folding-Garantie aus diesem Beispiel ableiten. Berechtigungen, Vollständigkeit mit realen Dokumenten und fusionaler Ranking-Effekt separat prüfen. [Reproduktionsprobe in Python und C#](../../beispiele/fts5-substring/README.md).
