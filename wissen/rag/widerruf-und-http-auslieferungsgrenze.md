---
title: "RAG-Widerruf: Wann ein HTTP-Ergebnis wirklich freigegeben ist"
kind: guide
updated: 2026-12-26
tags: [rag, authorization, sse, kestrel, python, dotnet]
---

# RAG-Widerruf: Wann ein HTTP-Ergebnis wirklich freigegeben ist

Ein Nutzer verliert den Zugriff auf eine Quelle, während eine Antwort schon vorbereitet ist. Die Frage ist nicht nur, **ob** es eine Berechtigungsprüfung gab, sondern **wann** sie relativ zu Widerruf, Ausgabeentscheidung und Client-Empfang stattfindet. Die [vorige Probe](../../beispiele/rag-http-auslieferung/README.md) prüfte Widerruf vor der letzten Kontrolle und altes SSE-Replay. Diese Folgeprobe isoliert, was danach noch passieren kann.

## Gemeinsamer Versuchsvertrag

[C#-Kestrel und Python-HTTP-Server](../../beispiele/rag-http-publikationsgrenze/README.md) verarbeiten dieselben vier synthetischen Abläufe auf Loopback. Signale steuern die Reihenfolge; die Timeout-Werte begrenzen lediglich die Ausführung. Ein Lock ordnet Generation und Prüfentscheidung. In der Variante nach finaler Entscheidung wird die Entscheidung im laufenden Request gehalten; das ist **keine** persistente Quittung oder Zustellgarantie.

| Reihenfolge | In beiden Implementierungen am Client beobachtet |
| --- | --- |
| Erste Prüfung erlaubt; Widerruf; Ausgabe ohne erneute Prüfung | Marker kommt noch an. Erwartetes Gegenbeispiel zur stärkeren Garantie. |
| Erste Prüfung; Widerruf; erneute Prüfung unmittelbar vor der Ausgabeentscheidung | Marker wird nicht geliefert; nur inhaltsfreie Stoppmeldung. |
| Finale Entscheidung erlaubt; Widerruf bei gesperrtem Schreiben; erst danach Ausgabe | Marker kommt an. Eine final entschiedene Antwort kann die noch nicht begonnenen tatsächlichen Bytes überleben. |
| Frame 1 wirklich gelesen; Widerruf; nächste Frame-Entscheidung | Bereits gelesener Frame bleibt beim Client; Frame 2 fehlt. |

**Ausgeführt am 09.12.2026:** Linux x86_64, .NET SDK 10.0.404 und Python 3.12.16; Release-Build 0 Warnungen/0 Fehler. Beide Programme je vier erwartete Fälle in drei vollständigen Wiederholungen, Ausgaben je Wiederholung identisch. PASS bei „early“ oder „after-commit“ heißt, dass das erwartete **Gegenbeispiel** beobachtet wurde, nicht dass die Antwort sicher war. Kein Modell, keine echten Dokumente oder Rechte, keine externe Verbindung.

## Was aus der Probe folgt

- **Sinnvolle Voreinstellung:** Inhalt puffern, kurz vor der Ausgabe alle tatsächlich zum Entwurf verwendeten Quellen und die aktuelle Freigabegeneration prüfen, nicht nur Zitate. Bei Widerruf stoppen; zunächst höchstens inhaltsfreie Fortschrittsmeldungen streamen.
- **Präzise Zusagen statt „Atomarität“:** Gilt der Widerruf bis zur finalen Ausgabeentscheidung oder bis zur Übergabe an den Transport? Bei der zweiten, strengeren Zusage den tatsächlichen Ausgabeübergang und Widerruf an demselben autoritativen Punkt ordnen. Ein bloßer erneuter Check mit folgendem `await` schließt das Fenster nicht. Bei mehreren Gateways reicht ein lokaler Lock nicht aus. Bereits empfangene Bytes kann kein Gate zurückholen.
- **Transport- und Beobachtungsgrenze:** [ASP.NET Core beschreibt BodyWriter und Flush](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/request-response?view=aspnetcore-10.0), und [Kestrel v10.0.16](https://github.com/dotnet/aspnetcore/blob/v10.0.16/src/Servers/Kestrel/Core/src/Internal/Http/HttpProtocol.cs#L1509-L1520) delegiert an den Output. Im Experiment ist Client-`ReadLine` der tatsächliche Empfangsbeleg; `FlushAsync` am Server oder `HasStarted` allein ist keiner. Reverse Proxy, TCP-Puffer, Client-Reconnect, persistente Policy und mehrere Worker wurden in dieser Folgeprobe nicht nachgebildet. Der [SSE-Standard](https://html.spec.whatwg.org/multipage/server-sent-events.html#the-last-event-id-header) trägt bei Wiederverbindung eine Ereignis-ID, **keine** Autorisierung für einen alten Inhalt.
- **Nächster belastbarer Schritt:** Dieselben Markerfälle mit dem tatsächlich eingesetzten Proxy und einer gemeinsamen Freigabequelle für zwei Gateway-Instanzen wiederholen. Danach Messung von ANN-Recall und Unterfüllung unter selektiven ACLs als eigenes Thema behandeln, nicht mit Vertraulichkeit verrechnen.

Grundlage: [Technisches Handbuch 8.4 zu Vektordatenbanken und Filtern](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/04_Vektordatenbanken.md) und [bisherige ACL-/Snapshot-Nachweise](lokale-embeddings.md#praxisprobe-ein-widerruf-darf-nicht-auf-den-reindex-warten). Suchfilter, frischer Datenbank-Sichtstand und tatsächliche HTTP-Ausgabe sind unterschiedliche Grenzen.

## Reale Modellprobe: vollständige Modellantwort trotz widerrufener Quelle

Eine HTTP-Simulation zeigt die Auslieferungsgrenze gezielt. Ergänzend wurde am 26.12.2026 in einem tatsächlichen C#/.NET-Desktop-RAG-Pfad (B-Studio, Avalonia Headless) geprüft, ob **ein korrektes und vollständig generiertes Modellergebnis** trotz Widerruf von der Anwendung zurückgehalten wird. Das ist eine eigene Grenze: Der Modellserver hat den Prompt schon erhalten; der Desktop darf daraus nach einem Widerruf keine neue sichtbare Antwort machen.

**Versuchsaufbau:** isoliertes Linux-x64-CPU-Labor, .NET 10, echter Ollama-Adapter mit NDJSON-Transport, [Ollama 0.40.25](https://github.com/ollama/ollama/releases/tag/v0.40.25) und [Qwen2.5 14B Q3_K_M](https://ollama.com/library/qwen2.5%3A14b-instruct-q3_K_M), geprüftes Gewicht, 2048 Kontexttokens, vorgewärmtes Modell, eine Anfrage gleichzeitig mit 30 Sekunden Timeout. Cloud-Funktionen waren deaktiviert. Temporäre SQLite-Quellen bestanden ausschließlich aus synthetischem Markdown: eine explizit ausgewählte Fundstelle mit erwarteter Kennung und eine nicht ausgewählte Kontrollquelle. Ein Testadapter erfasste den tatsächlich gesendeten Prompt und den tatsächlichen Stream; HTTP und Modellantwort waren nicht simuliert.

| Prüffall | Beobachtete Provider-Ausgabe | Beobachtete Desktop-Ausgabe |
| --- | --- | --- |
| Erfolg, zweimal | Vollständige JSON-Antwort mit erwarteter Kennung und einem angebotenen Referenzschlüssel | Passende Quelle, relativer Pfad und Revision; ausdrückliches Öffnen der Referenz trifft die richtige Datei. |
| Abbruch nach dem ersten echten Delta | Cancellation im Client, kein erfolgreicher Streamabschluss | Keine Teilantwort, keine Referenz, kein Speichern. |
| SQLite-Grant nach dem ersten echten Delta widerrufen | Vollständige, syntaktisch gültige Antwort mit erwarteter Kennung und angebotenem Referenzschlüssel | Weder Antwort noch Referenz sichtbar, kein Speichern. |

In allen vier Anfragen fehlte die nicht ausgewählte Kontrollquelle im tatsächlich übertragenen Prompt. Das gezielte Negativorakel für den Widerruf war nicht bloß eine leere Anzeige: Die Instrumentierung musste eine **gültige, ansonsten akzeptable** Provider-Antwort sehen, damit beispielsweise ein JSON-Parsefehler den Test nicht fälschlich grün macht. Die Referenzschlüssel gehören zum Anwendungsprotokoll und werden von der Anwendung auf die angebotenen Quellidentitäten abgebildet; sie sind keine neue Zugriffsfreigabe durch das Modell.

**Für eigene Implementierungen:** In C# ebenso wie in Python den ausgewählten und autorisierten Quellstand vor dem Modellaufruf binden, Stream-Inhalt bis zur fachlichen Validierung zurückhalten, Freigabe und Revision bei Abschluss erneut prüfen, dann erst anzeigen. In Negativtests das erste echte Delta als Synchronisationspunkt verwenden und die vollständige gültige Modellantwort sowie die fehlende Client-Ausgabe getrennt belegen. Falls die Benutzeroberfläche Teiltext bereits anzeigt, ist eine spätere Unterdrückung der endgültigen Antwort kein Nachweis, dass kein Inhalt offengelegt wurde.

**Beleg und Grenzen:** [Produktprüfstand und reproduzierbarer opt-in Testpatch](https://github.com/MaikHo/MaiksB-Studio/blob/a11659746fe05bd266734b7ef79872d8bcf1dc50/docs/issue-119-rag-antwortfreigabe.md) · [strukturierte Laufdaten](https://github.com/MaikHo/MaiksB-Studio/blob/a11659746fe05bd266734b7ef79872d8bcf1dc50/docs/evidence/issue-119-real-loopback-smoke.json). Der geprüfte Produktcommit war `2f552fbecc2f4b921396e893ede68201c60edad7`; das Ergebnis ist anschließend unverändert als Dokumentation integriert worden. Vier echte Einzelanfragen, davon zwei erfolgreiche Antworten, keine statistische Qualitäts- oder Latenzaussage, kein Parallelitäts-/Lasttest und keine neue Modellmessung für diesen Artikel. Der Test belegt die kontrollierte Desktop-Ausgabe, nicht die globale Rückholbarkeit bereits gesendeter Daten, eine atomare Netzwerk-Auslieferung, native GUI-Abnahme, LAN-Sicherheit oder Freigabe von Inferenzkapazität bei beliebigen Servern. Die Referenz ist überprüfbar; inhaltliche Wahrheit ist dadurch nicht automatisch garantiert.

[Mehrinstanz-Folgeprobe mit Loopback-Proxy](widerruf-mehrere-gateways-und-proxy.md) prüft lokalen Altstand und einen bereits außerhalb des Gateways gepufferten Body in Python und C#.
