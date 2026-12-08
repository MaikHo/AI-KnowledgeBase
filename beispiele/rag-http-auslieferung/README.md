# RAG-Widerruf: synthetische Kestrel-Teilstrecke

Am 09.12.2026 MEZ auf Linux x86_64 mit SDK 10.0.404 ausgeführt. In-Memory-Freigabegeneration, zwei feste synthetische Identitäten, echte HTTP-Abfragen gegen einen Kestrel-Loopback-Port. Kein Modell, keine Datenbank, kein Proxy, keine Drittanbieterpakete und keine echten Dokumente.

```sh
DOTNET_CLI_TELEMETRY_OPTOUT=1 dotnet restore --source .
DOTNET_CLI_TELEMETRY_OPTOUT=1 dotnet run --no-restore --no-launch-profile
```

Der Server wartet am Entwurf auf ein Signal. Der Client widerruft die Freigabe und lässt erst danach die Abschlussprüfung laufen. Die Frist im Test dient nur zum Abbruch; die Reihenfolge beruht nicht auf Sleeps. Der Client fordert anschließend einen alten SSE-Cursor trotz neuer Freigabegeneration an und vergleicht den vollständigen Body.

```text
PASS SSE initial control received marker
PASS revoked draft not returned
PASS second identity still receives marker
PASS old SSE cursor not reusable after regrant
```

Die SSE-Verbindung wird hier durch zwei explizite HTTP-Aufrufe modelliert, nicht durch einen Browser oder ein laufendes Mehr-Frame-Streaming. Die fest verdrahteten Identitäten sind keine Authentisierung, die In-Memory-Generation keine Datenbankgarantie. Keine Aussage über atomare Autorisierung und Auslieferung **nach** der letzten Prüfung, Netzwerkpuffer oder ein Produktionssystem. [Versuchsplan und Bedingungen](../../wissen/rag/lokale-embeddings.md#versuchsplan-widerruf-vor-antwort-stream-und-replay).
