---
title: "Lokale Embeddings mit Ollama und LM Studio wechseln"
kind: guide
updated: 2026-12-08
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

**Quellenreview, 09.12.2026:** [Apache-2.0 am geprüften Cookbook-Stand](https://github.com/huggingface/cookbook/blob/b23df069425fe24cd9a38f8a86c5cb9e163917a0/LICENSE); Modelle, Datensätze und Bibliotheken separat prüfen. Die Notebooks wurden gelesen, nicht installiert oder ausgeführt.

- **Reranking isolieren.** [Advanced RAG](https://github.com/huggingface/cookbook/blob/b23df069425fe24cd9a38f8a86c5cb9e163917a0/notebooks/en/advanced_rag.ipynb) holt standardmäßig 30 Kandidaten und gibt nach optionalem Reranking höchstens fünf an den Reader. Bei der Übergabe wird auf reinen Text reduziert und die Quelle durch eine laufende Nummer im Prompt dargestellt. Für zitierfähige Dokumente stattdessen `(SourceId, Revision, Seite/Offset, Text)` durch Retrieval, Ranking und Antwort tragen. Nicht nur nach Text deduplizieren: Identischer Text kann aus Quellen mit unterschiedlichen Rechten oder Revisionen stammen.
- **Eval und Cache revisionsbinden.** [RAG Evaluation](https://github.com/huggingface/cookbook/blob/b23df069425fe24cd9a38f8a86c5cb9e163917a0/notebooks/en/rag_evaluation.ipynb) generiert Fragen synthetisch und filtert nach Belegbarkeit, Relevanz und Verständlichkeit. Der eigentliche Vergleich lädt später ein vorerzeugtes Dataset und variiert im gezeigten Loop bei festem Chunkwert und Embedding-Modell nur Reranking an/aus. Der lokale Indexname enthält Chunkgröße und Modellname, nicht die Korpusrevision. Ein wiederaufgenommener Antwortlauf überspringt vorhandene Fragen nach Fragetext, der Judge nach gespeichertem Score-Feld. Für wiederholbare Läufe Korpus- und Prüffallversion, Chunker/Tokenizer, Modell-/Promptrevision, Reranker und Bewertungsrubrik pinnen. Der gezeigte Judge sieht Frage, generierte und Referenzantwort, nicht die tatsächlich abgerufenen Belege. Sein Score ersetzt weder Recall@k noch eine Beleg- oder ACL-Prüfung.
- **Visuelle Suche als Testzweig, nicht als Pflicht.** Das [multimodale Notebook](https://github.com/huggingface/cookbook/blob/b23df069425fe24cd9a38f8a86c5cb9e163917a0/notebooks/en/multimodal_rag_using_document_retrieval_and_reranker_and_vlms.ipynb) demonstriert Bild-Retrieval mit ColQwen2, bildbasiertes Reranking und Antwort mit einem Vision-Modell. Die zusammengesetzte Funktion gibt Antworttext aus, keine gebundene Seitenreferenz. Für Scans, Diagramme und Tabellen gegen PDF-Text/OCR+FTS unter gleicher Kandidatenzahl und auf denselben Fixtures vergleichen.

**Eigene kleine Strukturprobe:** JavaScript, drei synthetische Belegmetadaten, keine Dokumente, Indexe oder Modellaufrufe. Zwei Scopes haben denselben Text; eine weitere Revision ändert den Grenzwert. Acht Strukturprüfungen erfolgreich: Text-Dedupe mit dem zuerst fremden Treffer verliert die erlaubte Quelle, zusammengesetzte Identität erhält alle drei, der kleine Revisionsfilter hält nur die vorgesehene Fassung, und Korpus-/Judge-Version bzw. Reranker-Wahl ändern den Eval-Schlüssel. Das zeigt nur die Konsequenz der Schlüsselfelder in dieser Fixture, keine produktive Zugriffskontrolle oder Ranking-/Antwortqualität.

**Praxisabnahme für .NET:** gleiche synthetische Fragen und Referenzseiten, dieselbe ACL/Korpusrevision und dieselbe Latenzmessung für FTS, Vektorsuche und Reranking. Vier Ergebnisse getrennt ausweisen: null unzulässige Treffer, Recall der Referenzseiten vor/nach Ranking, korrekte Zitate bzw. Belegverzicht sowie Antwortqualität. Visuelle oder externe Evaluatoren erst hinzufügen, wenn sie im Vergleich eine konkrete Lücke schließen. Keine Cookbook-Benchmarks auf eigene Dokumente oder lokale Modelle übertragen.
