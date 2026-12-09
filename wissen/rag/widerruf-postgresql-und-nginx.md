---
title: "RAG-Widerruf mit PostgreSQL und nginx: Wann ist eine Prüfung frisch?"
kind: guide
updated: 2026-12-09
tags: [rag, postgresql, nginx, authorization, sse]
---

# RAG-Widerruf mit PostgreSQL und nginx: Wann ist eine Prüfung frisch?

Die [Loopback-Probe mit zwei Gateways](widerruf-mehrere-gateways-und-proxy.md) hat zwei unterschiedliche Grenzen gemessen: Eine veraltete Policy kann eine **neue** Ausgabe fälschlich zulassen; ein Proxy kann hingegen eine **bereits zugelassene** Ausgabe noch nach dem Widerruf weitergeben. Diese Notiz übersetzt beide Grenzen in überprüfbare Anforderungen für PostgreSQL und nginx. **Quellenprüfung am 09.12.2026, kein eigener Lauf mit diesen beiden Produkten.**

## PostgreSQL: Neue Abfrage ist nicht immer neuer Stand

| Leseweg | Dokumentierte Semantik | Konsequenz für die Freigabeprüfung |
| --- | --- | --- |
| `READ COMMITTED` auf dem bestätigenden Primary | Ein normales `SELECT` liest den Stand zum Anweisungsbeginn; aufeinanderfolgende Abfragen können unterschiedliche Snapshots sehen. [PostgreSQL 18: Isolation](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED) | Beginnt die Prüfung nach bestätigt abgeschlossenem Widerruf auf demselben Primary, sieht das neue Statement den geänderten Stand, sofern er nicht durch eine weitere Änderung ersetzt wurde. Eine schon vorher gestartete Abfrage reicht für diese Zusage nicht. |
| Langlebiges `REPEATABLE READ` auf dem Primary | Der Snapshot der ersten relevanten Anweisung bleibt für die nachfolgenden Abfragen der Transaktion erhalten. [PostgreSQL 18: Repeatable Read](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-REPEATABLE-READ) | Kein offener Retrieval-Snapshot als Autorität für spätere Stream-Freigaben. Nicht jeder erneute Treiberaufruf öffnet einen neuen Sichtstand. |
| Hot Standby mit asynchronem Replay | Der Commit wird auf dem Standby erst nach WAL-Replay für neue Snapshots sichtbar. [PostgreSQL 18: Hot Standby](https://www.postgresql.org/docs/18/hot-standby.html) | Ein frischer Snapshot kann auf dem falschen Knoten einen alten Freigabestand sehen. `remote_apply` wartet auf die beteiligten synchronen Standbys, nicht auf jedes beliebige Lese-Backend. [PostgreSQL 18: WAL](https://www.postgresql.org/docs/18/runtime-config-wal.html#GUC-SYNCHRONOUS-COMMIT) |

**Empfehlung:** Für den ersten Entwurf einen expliziten Policy-Leseweg am Primary nutzen, getrennt von langen Retrieval-Transaktionen. Empfänger, Ressource, Status und Freigabegeneration in derselben Entscheidungsabfrage prüfen. Timeout, ungeklärtes Failover oder fehlender Datensatz gewähren keinen Zugriff. Nach Wiederfreigabe darf die neue Generation einen alten Cursor nicht wieder gültig machen. Ein Datenbank-Commit und ein HTTP-Schreibvorgang sind damit **nicht** atomar gekoppelt.

## nginx: Streaming-Konfiguration ist keine Berechtigung

- **Pufferung und Cache sind getrennt.** nginx kann Antworten mit aktivem `proxy_buffering` im Speicher und gegebenenfalls temporär auf Platte halten. Ein Upstream kann über `X-Accel-Buffering` Einfluss nehmen, sofern nginx den Header nicht ignoriert. Für personalisierte Teststreams die effektive Location-Konfiguration und den getrennten Cachepfad prüfen; `proxy_cache off` deaktiviert auch geerbtes Proxy-Caching für diese Location. [nginx: Buffering](https://nginx.org/en/docs/http/ngx_http_proxy_module.html#proxy_buffering) · [Cache](https://nginx.org/en/docs/http/ngx_http_proxy_module.html#proxy_cache) · [Headerbehandlung](https://nginx.org/en/docs/http/ngx_http_proxy_module.html#proxy_ignore_headers)
- **Abbruch, Stille und Reconnect separat prüfen.** `proxy_ignore_client_abort` betrifft die Upstream-Verbindung bei Client-Abbruch. `proxy_read_timeout` begrenzt die Stille zwischen Leseoperationen und ist kein Gesamtbudget. Ein Reconnect mit `Last-Event-ID` setzt den Stream fort, ersetzt aber keine erneute Freigabeprüfung. [nginx: Client-Abbruch](https://nginx.org/en/docs/http/ngx_http_proxy_module.html#proxy_ignore_client_abort) · [Read-Timeout](https://nginx.org/en/docs/http/ngx_http_proxy_module.html#proxy_read_timeout) · [WHATWG: EventSource](https://html.spec.whatwg.org/multipage/server-sent-events.html#the-last-event-id-header)

**Einordnung:** Weniger Pufferung kann die Übergabe früher sichtbar machen, aber bereits übergebene Bytes nicht zurückholen. Ein Commit-Zeitpunkt, ein Prozesslog und ein Client-Empfangsnachweis beantworten drei verschiedene Fragen. Transportabnahme und [ANN-Recall auf erlaubten Dokumenten](lokale-embeddings.md) bleiben separate Prüfungen.

## Nächste Praxisprobe

Dies ist ein **Versuchsplan**, kein Testergebnis. Mit einem synthetischen Dokument und demselben Treiber für Python und C# beginnen:

1. Client A hält einen alten Snapshot, der Writer bestätigt den Widerruf, Gateway B prüft auf dem Primary in einem neuen Statement. Als Vergleich denselben Fall mit dem gehaltenen Snapshot ausführen. Die Ereignisreihenfolge mit expliziten Signalen belegen, nicht durch Sleeps annehmen.
2. Policy-Leseweg gezielt unterbrechen. Vormals erlaubte neue Frames dürfen während des Fehlers nicht als Ersatz aus dem Cache kommen. Nach Wiederfreigabe getrennt zeigen, dass der neue Cursor funktioniert und der alte gesperrt bleibt.
3. Über den Zielproxy den ersten synthetischen Frame beim Client nachweisen; einen späteren Frame vor seiner finalen Prüfung anhalten, widerrufen und erst dann weiterlaufen lassen. Der spätere Frame darf am Client nicht ankommen. Einen schon vom Proxy übernommenen Frame getrennt betrachten; ohne Beleg, dass der Proxy ihn übernommen hat, ist der Pufferfall nicht ausgewertet. Client-Abbruch und Reconnect als eigene Fälle erfassen.

Erst die aufgezeichnete Reihenfolge, die tatsächlichen Client-Bytes und die verwendeten DB-/Proxy-Versionen erlauben eine Aussage zum konkreten Aufbau. Keine Garantie für Failover, Mehrmandantenbetrieb oder produktive Latenzen aus dieser Quellenprüfung ableiten.

## Quellen

- PostgreSQL 18: [Transaction Isolation](https://www.postgresql.org/docs/18/transaction-iso.html), [Hot Standby](https://www.postgresql.org/docs/18/hot-standby.html), [Write Ahead Log](https://www.postgresql.org/docs/18/runtime-config-wal.html).
- nginx: [HTTP Proxy Module](https://nginx.org/en/docs/http/ngx_http_proxy_module.html).
- WHATWG: [HTML Living Standard, Server-Sent Events](https://html.spec.whatwg.org/multipage/server-sent-events.html).
