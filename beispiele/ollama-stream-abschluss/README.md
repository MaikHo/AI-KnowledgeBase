# Ollama-NDJSON: Abschluss vor Werkzeugwahl

C#/.NET 10.0.404, ohne Zusatzpakete. Zehn Parserfälle und vier Messfälle mit `MemoryStream`, vier Fälle über echtes HTTP auf `127.0.0.1`. Der Loopback-Peer ist synthetisch und führt weder Modell noch Werkzeug aus.

```sh
dotnet run --project OllamaStreamProbe.csproj -c Release
```

[Erwartete Ausgabe](result.txt), SHA-256 `b9a6f18cbf0671d9744fd81bacc743155d71246910828e85aacc6e2e5660f285`. Zwei Läufe mit .NET SDK 10.0.404 auf Linux x64 waren bytegleich, **18/18 Fälle** (14 bisherige und vier Messfälle).

## Parser

- Lese-Buffer 7 Byte für fragmentierte Zeilen und UTF-8. Nur `done:true` mit `done_reason:stop` und ohne Fehler schließt den Labor-Turn erfolgreich ab. EOF, Fehler trotz HTTP 200, Cancellation, falsches JSON, Trunkierung oder Budgetüberschreitung geben keine Kandidaten weiter.
- Rote Kontrolle der ersten Probe: Im EOF-Zweig versuchsweise `new Turn(StreamEnd.Completed, proposals)` zurückgeben. Zwei Fälle schlagen mit je einem fälschlich weitergegebenen Kandidaten fehl (Exitcode 1).

## HTTP-Body und Cancellation

- Der Peer sendet `200 OK`, Ankündigung der vollständigen Länge und einen gültigen Vorschlag. Er hält den Terminalframe hinter einer Freigabe zurück. Der Beobachter signalisiert erst, wenn der erste Frame vollständig gelesen wurde und das nächste Netzwerk-`ReadAsync` tatsächlich aussteht.
- Freigabe des Peers ergibt einen Kandidaten. Expliziter Aufruferabbruch oder Ablauf des Body-Budgets liefern je `Canceled` und **null** Kandidaten. Ein `HttpClient.Timeout` von 800 ms schützt dieses Body-Lesen nicht: Im Vergleich blieb es ohne separates Body-Budget noch während des anschließenden Beobachtungsfensters von 1100 ms offen und gelang erst nach Freigabe.
- Rote Kontrolle: Im `ObservedBody` den Transporttoken nach dem ersten Frame durch `CancellationToken.None` ersetzen. Die beiden Abbruchfälle verfehlen die Abnahme (äußerer `TimeoutException`, Exitcode 1). Änderung zurücknehmen und mit `dotnet clean -c Release` neu bauen.

Die Zeit- und Bytebudgets sind Testparameter, keine Produktionsvorgabe; das Body-Testbudget beginnt kontrolliert erst beim ausstehenden Lesen, ein gesamtes Body-Budget im Host dagegen vor dem ersten Lesen. Kein realer Provider, TLS/Proxy, SSE, Tool-Dispatch, Stoppen der Modellinferenz oder Abbruch eines bereits ausgeführten Zieleffekts getestet. Die `stop`-Policy muss gegen die ausgewählte Provider-/Modellversion geprüft werden.

[Einordnung und Primärquellen](../../wissen/agentic/tool-calling-kleine-modelle.md#folgeprobe-http-header-timeout-ist-kein-body-timeout).

## Zeitpunkte und Abschlussstatus

Vier zusätzliche Fälle verwenden eine synthetische Uhr, die pro beobachtetem Frame um einen Tick weiterläuft. Thinking bei 1, leerer Text bei 2 und nichtleerer Text bei 3 müssen unterscheidbar bleiben. Tool-only hat keinen Textzeitpunkt. Ein Streamfehler nach Text belässt den vorläufigen Textzeitpunkt, liefert aber keinen erfolgreichen Abschluss und keine Usage. Ein für diese Probe nicht akzeptiertes `length`-Ende liefert ebenfalls keine Usage. In einem Produktionsclient wäre die Uhr monoton ab Request-Beginn zu messen und der Ausgang unabhängig von den Zeitmarken zu erfassen.

Rote Kontrolle: Im `Text`-Zweig von `FrameMeter.Observe` vorübergehend `HasText(message, "content")` durch `HasText(message, "thinking")` ersetzen. Die Probe meldet fälschlich Text bei Tick 1 statt 3 und endet mit Exitcode 1. Diese vier Tests messen Parser- und Metrik-Semantik; sie erzeugen keine reale TTFT oder Lastmessung. [Einordnung](../../wissen/dotnet/lokale-inferenz-prefill-und-kv-cache.md#net-praxisprobe-thinking-ist-kein-erstes-sichtbares-token).
