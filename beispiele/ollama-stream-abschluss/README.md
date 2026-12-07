# Ollama-NDJSON: Abschluss vor Werkzeugwahl

C#/.NET 10.0.404, ohne Zusatzpakete. Zehn Parserfälle mit `MemoryStream`, vier Fälle über echtes HTTP auf `127.0.0.1`. Der Loopback-Peer ist synthetisch und führt weder Modell noch Werkzeug aus.

```sh
dotnet run --project OllamaStreamProbe.csproj -c Release
```

[Erwartete Ausgabe](result.txt), SHA-256 `822daa79eee498315eac9b58f792f6be15d8abb05a39f2636731513e98059ec4`. Zwei Ausführungen auf Linux x64 waren bytegleich, **14/14 Fälle**. Nach Rücknahme der Socket-Mutation und sauberem Neubau blieb die Ausgabe bytegleich.

## Parser

- Lese-Buffer 7 Byte für fragmentierte Zeilen und UTF-8. Nur `done:true` mit `done_reason:stop` und ohne Fehler schließt den Labor-Turn erfolgreich ab. EOF, Fehler trotz HTTP 200, Cancellation, falsches JSON, Trunkierung oder Budgetüberschreitung geben keine Kandidaten weiter.
- Rote Kontrolle der ersten Probe: Im EOF-Zweig versuchsweise `new Turn(StreamEnd.Completed, proposals)` zurückgeben. Zwei Fälle schlagen mit je einem fälschlich weitergegebenen Kandidaten fehl (Exitcode 1).

## HTTP-Body und Cancellation

- Der Peer sendet `200 OK`, Ankündigung der vollständigen Länge und einen gültigen Vorschlag. Er hält den Terminalframe hinter einer Freigabe zurück. Der Beobachter signalisiert erst, wenn der erste Frame vollständig gelesen wurde und das nächste Netzwerk-`ReadAsync` tatsächlich aussteht.
- Freigabe des Peers ergibt einen Kandidaten. Expliziter Aufruferabbruch oder Ablauf des Body-Budgets liefern je `Canceled` und **null** Kandidaten. Ein `HttpClient.Timeout` von 800 ms schützt dieses Body-Lesen nicht: Im Vergleich blieb es ohne separates Body-Budget noch während des anschließenden Beobachtungsfensters von 1100 ms offen und gelang erst nach Freigabe.
- Rote Kontrolle: Im `ObservedBody` den Transporttoken nach dem ersten Frame durch `CancellationToken.None` ersetzen. Die beiden Abbruchfälle verfehlen die Abnahme (äußerer `TimeoutException`, Exitcode 1). Änderung zurücknehmen und mit `dotnet clean -c Release` neu bauen.

Die Zeit- und Bytebudgets sind Testparameter, keine Produktionsvorgabe; das Body-Testbudget beginnt kontrolliert erst beim ausstehenden Lesen, ein gesamtes Body-Budget im Host dagegen vor dem ersten Lesen. Kein realer Provider, TLS/Proxy, SSE, Tool-Dispatch, Stoppen der Modellinferenz oder Abbruch eines bereits ausgeführten Zieleffekts getestet. Die `stop`-Policy muss gegen die ausgewählte Provider-/Modellversion geprüft werden.

[Einordnung und Primärquellen](../../wissen/agentic/tool-calling-kleine-modelle.md#folgeprobe-http-header-timeout-ist-kein-body-timeout).
