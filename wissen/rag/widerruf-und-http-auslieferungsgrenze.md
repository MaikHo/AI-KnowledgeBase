---
title: "RAG-Widerruf: Wann ein HTTP-Ergebnis wirklich freigegeben ist"
kind: guide
updated: 2026-12-09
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

[Mehrinstanz-Folgeprobe mit Loopback-Proxy](widerruf-mehrere-gateways-und-proxy.md) prüft lokalen Altstand und einen bereits außerhalb des Gateways gepufferten Body in Python und C#.
