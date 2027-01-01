# Agent Framework 1.29.0: Streaming und Agent-Run-Middleware

Voraussetzungen: .NET 10 und die gesperrten NuGet-Pakete.

```bash
dotnet restore beispiele/agent-framework-stream-middleware --locked-mode
dotnet build beispiele/agent-framework-stream-middleware --no-restore -c Release -warnaserror
dotnet run --project beispiele/agent-framework-stream-middleware --no-build -c Release
```

Der [Prüfling](Program.cs) baut fünf separate echte `AIAgentBuilder`-Pipelines mit einem synthetischen `IChatClient` auf. Die Batch-Methode liefert `first-final` erst nach einer expliziten Abschlussbarriere. Die Streaming-Methode liefert `first`, wartet am selben Gate und liefert dann `-final`. Die Probe zählt die tatsächlich verwendete Clientmethode und den Middleware-Callback; bei Streaming wartet sie auf tatsächlichen Text vor der Freigabe, nicht auf Metadaten. Bei erwarteter Batch-Ausgabe prüft sie nach bestätigtem Client-Eintritt, dass die Antwort noch aussteht, und gibt erst dann das Gate frei. Die [Sollausgabe](expected.txt) enthält die fünf Profile; überall ist der vollständige Text identisch.

Der gemeinsame Callback benötigt in dieser Probe keinen Zugriff auf Ausgaben. Die Ausgabe des nichtstreamenden Aufrufs mit nur Streaming-Callback lässt sich erst nach Abschluss als ganze Antwort lesen. Das 15-Sekunden-Zeitlimit ist ein Schutz vor hängenden Tests, keine Latenzmessung.

Linux x64, SDK 10.0.404, Runtime 10.0.15; Microsoft.Agents.AI 1.29.0 / Microsoft.Extensions.AI 11.0.1. Kein echter Anbieter, Modell, Netzwerk, Token- oder Zeitmessung, keine Tool-Wirkung, keine Abbruch-/Fehlersimulation und kein Nachweis anderer Middlewareebenen oder Python-SDK-Versionen.

[Builder](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/AIAgentBuilder.cs) · [Wrapper](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/AnonymousDelegatingAIAgent.cs) · [Fachartikel](../../wissen/dotnet/agent-framework-tool-aufrufe-und-freigaben.md#praxisprobe-streaming-middleware-und-erstes-sichtbares-update).
