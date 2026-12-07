# Ollama-NDJSON: Abschluss vor Werkzeugwahl

Kleine Offline-Probe für C#/.NET 10.0.404:

```sh
dotnet run --project OllamaStreamProbe.csproj -c Release
```

[Erwartete Ausgabe](result.txt), SHA-256 `65f6cbbf32692bbee5d09b85f0ed5afacb30ebccfcaee750e286a2cc538a415a`. Zwei Ausführungen auf Linux x64 waren bytegleich, 10/10 Fälle; die zweite nach sauberem Build.

- Synthetischer HTTP-Status und NDJSON-Body als MemoryStream; Lese-Buffer 7 Byte für fragmentierte Zeilen und UTF-8. Keine Pakete, kein Server, kein Modell, kein Netzwerk für den Versuch. Kein Tool wird ausgeführt.
- Das Labor akzeptiert einen `done:true`-Frame nur mit `done_reason:stop` und ohne Fehler. EOF, Fehler trotz HTTP 200, Abbruch, falsches JSON oder Budgetüberschreitung geben keine Kandidaten weiter. Trunkierung durch `length` und Cancellation vor dem Lesen sind getrennte Fälle.
- Rote Kontrolle: Im EOF-Zweig versuchsweise `new Turn(StreamEnd.Completed, proposals)` zurückgeben. Die beiden Fälle `clean-eof-is-not-done` und `partial-line` schlagen mit jeweils einem fälschlich weitergegebenen Kandidaten fehl (Exitcode 1). Änderung zurücknehmen und mit `dotnet clean -c Release` neu bauen.
- Die kleinen Byte- und Mengenlimits sind Testparameter, keine Produktionsempfehlung. Das Labor geht von vollständigen Tool-Call-Objekten aus; es setzt keine OpenAI-kompatiblen SSE-/Argument-Deltas zusammen, prüft keine Argumentautorität und beweist weder live Provider-Timeouts noch während des Lesens ausgelöste Cancellation. Eine `stop`-Policy muss gegen die ausgewählte Provider-/Modellversion geprüft werden.

[Einordnung und Primärquellen](../../wissen/agentic/tool-calling-kleine-modelle.md#praxisprobe-ein-streamfragment-ist-noch-kein-werkzeugkandidat).
