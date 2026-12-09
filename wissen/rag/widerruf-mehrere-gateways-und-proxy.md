---
title: "RAG-Widerruf über zwei Gateways: frische Policy und gepufferte Antworten"
kind: guide
updated: 2026-12-09
tags: [rag, authorization, proxy, python, dotnet, sse]
---

# RAG-Widerruf über zwei Gateways: frische Policy und gepufferte Antworten

Die [erste HTTP-Probe](widerruf-und-http-auslieferungsgrenze.md) prüfte die Grenze zwischen letzter Kontrolle und tatsächlichem Client-Empfang im Einzelprozess. Hier gibt es **zwei getrennte Gateway-Prozesse** hinter einem Loopback-Proxy. Eine gemeinsame Policy-Instanz hält die Freigabegeneration. Sie beantwortet bei jeder frischen Prüfung eine neue HTTP-Anfrage; das Gegenbeispiel verwendet stattdessen absichtlich einen beim Start eingelesenen lokalen Wert.

## Was beobachtet wurde

| Fall | Tatsächlicher Befund |
| --- | --- |
| Freigegebener Zugriff über A | Der Client liest den erwarteten synthetischen Marker durch den Proxy. |
| Widerruf, danach B mit lokalem Altstand (Gegenprobe) | Der Marker kommt unerwünscht an. Ein Wechsel des Gateway-Prozesses hilft nicht, wenn der neue Prozess einer alten Momentaufnahme vertraut. |
| Derselbe Widerruf, B fragt die gemeinsame Policy frisch ab | Der Client bekommt nur eine inhaltsfreie Stoppmeldung. |
| Wiederfreigabe | Die neu erlaubte Generation liefert den Marker, ein alter Replay-Stand nicht. Gleiche Ressource ist nicht gleiche Freigabegeneration. |
| A hat einen erlaubten Body bereits an den Proxy übergeben, der ihn noch nicht zum Client weiterreicht | Nach dem Widerruf blockiert B eine neue Ausgabe für denselben Stand. Wenn der Proxy anschließend seinen **bereits gelesenen Body** weitergibt, kommt dieser trotzdem beim Client an. |

**Ausgeführt am 09.12.2026:** [gemeinsamer Testtreiber](../../beispiele/rag-widerruf-zwei-gateways/README.md), Linux x86_64, Python 3.12.16 und .NET SDK 10.0.404. Zwei Python-Gateways und zwei Kestrel-Gateways jeweils separat gestartet, PIDs und Ports abgeglichen. In beiden Varianten **6/6 Prüfungen in jeweils drei Durchläufen**, Ausgaben bytegleich; C# Release-Build 0 Warnungen/0 Fehler. Der absichtlich beobachtete Marker im Altstand- und im Pufferfall zählt als erbrachtes Gegenbeispiel, nicht als sichere Ausgabe.

## Architekturfolge

1. **Eine Autorität.** Prüfe Freigabegeneration und Empfänger an jeder neuen Inhaltsübergabe gegen eine aktuelle Policy; nur explizit definierte konsistente Lesesemantik zulassen. Autorisierung nicht aus Cursor, Cache-Hit oder einer früheren Freigabe ableiten. Bei nicht erreichbarer oder zweifelhafter Autorität den Inhalt nicht liefern. Das Ausfallverhalten ist hier eine Empfehlung, kein geprüfter Fall.
2. **Die Zusage genau formulieren.** „Nach bestätigtem Widerruf genehmigt das Gateway keine neue Ausgabe“ ist nicht „der Client sieht nach dem Widerruf keine zuvor verschickten Bytes“. Bei Bedarf eine strengere Grenze am tatsächlich kontrollierbaren Ausgabepunkt koordinieren. Die Folgeprobe prüft frische Folgerequests, **keine atomare Kopplung** von Autoritätsabfrage und Sendepunkt über mehrere Hosts.
3. **Proxy und Cache gesondert abnehmen.** Zielproxy mit konkreten Einstellungen, Antwortkompression, Buffering, Abbruch und Reconnect separat prüfen. Die [nginx-Primärdoku zu `proxy_buffering`](https://nginx.org/en/docs/http/ngx_http_proxy_module.html#proxy_buffering) beschreibt, dass Antworten beim Proxy zwischengespeichert werden können. Selbst ein ausgeschalteter Proxy-Puffer bedeutet nicht, dass bereits übergebene Bytes rückholbar werden. Der [SSE-Standard](https://html.spec.whatwg.org/multipage/server-sent-events.html#the-last-event-id-header) beschreibt `Last-Event-ID` als Reconnect-Information, nicht als Berechtigung.

**Grenze des Labors:** Der kontrollierte Python-Proxy liest einen vollständigen synthetischen Frame-Body und hält ihn per Signal zurück. Der Replay-Stand ist ein Test-Queryparameter; kein Browser-`EventSource`, kein echter Mehr-Frame-Reconnect. Keine Produktionseinstellungen, kein nginx-Lauf, keine persistente Datenbank, Mehrmandanten-Auth, externen Daten, echten Dokumente oder Modelle. Die [Handbuchgrundlage zu Filtern in Vektordatenbanken](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/04_Vektordatenbanken.md) bleibt von dieser Transportprüfung getrennt.

**Weiter:** [PostgreSQL-Policy und nginx: Quellenbefund und nächste Prüfungen](widerruf-postgresql-und-nginx.md).
