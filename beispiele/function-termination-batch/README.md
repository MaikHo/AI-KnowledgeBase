# Terminate und bereits angebotene Tool-Aufrufe

Diese Probe verwendet den tatsächlichen `FunctionInvokingChatClient` aus `Microsoft.Extensions.AI` 11.0.1 direkt. Ein künstlicher `IChatClient` schlägt in einer Antwort zwei Funktionen mit festen IDs vor. Er erzeugt nur dann `final`, wenn der Wrapper einen zweiten Modellaufruf macht. Kein Modellserver, Netzwerk im Versuch, API-Key oder Agent Framework Host.

## Start

Voraussetzung .NET 10 SDK (geprüft 10.0.404 / Runtime 10.0.15, Linux x64). Vom Repository-Stamm:

```sh
dotnet restore beispiele/function-termination-batch --locked-mode
dotnet build beispiele/function-termination-batch --no-restore -c Release -warnaserror
dotnet run --project beispiele/function-termination-batch --no-build --no-restore -c Release
```

Die Paketwiederherstellung kann NuGet-Zugriff benötigen. Die Ausführung verwendet danach nur künstliche Daten. Die zehn Zeilen müssen `expected.txt` entsprechen; Assertions prüfen auch die vollständigen Resultat-IDs (keine doppelt gezählten Resultate), tatsächlichen Resultattext und den Folgekontext. Die zwei Parallel-Aufrufe warten über TaskCompletionSource aufeinander: `stop` setzt erst nach Eintritt von `write` sein Terminate-Bit; `write` entscheidet erst nach diesem Signal über die Wirkung. Die künstliche Wirkung ist ausschließlich ein In-Memory-Zähler. Der fünfte Fall ohne Terminate ist die Positivkontrolle. Kein Sleep und keine Laufzeitmessung. Der 10-s-Watchdog ist nur eine Testgrenze.

- Serial stop first: zweiter Aufruf nicht ausgeführt, keine Resultat-ID für ihn, kein finaler Modellaufruf.
- Serial stop last: vorherige Wirkung verbleibt.
- Parallel stop: beide Funktionen bereits betreten, danach kann der zweite Adapter noch wirken.
- Parallel host gate: zweite Funktion wurde betreten, aber der künstliche Widerruf wird vor ihrer Wirkung geprüft.
- Parallel continue: beide Resultate gelangen in den zweiten Modellaufruf.

Keine allgemeine Garantie für Abbruch, Transaktion, Rechteprüfung bei verteilten Systemen oder Nutzungsbudget. Der Host-Gate-Fall hat eine bewusst kontrollierte Reihenfolge; in produktiven Systemen ist die Prüfung mit der echten Zielwirkung zu koppeln. SDK-Quellstand `1e8c914781cf8378f3bbb547bcb024518a2be74c` und Einordnung siehe [Fachartikel](../../wissen/dotnet/agent-framework-tool-aufrufe-und-freigaben.md#praxisprobe-terminate-ist-kein-stoppsignal-für-alle-tools).
