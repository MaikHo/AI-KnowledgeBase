# Microsoft Agent Framework 1.29.0 – abgebrochener Stream und Session-Verlauf

Voraussetzungen: .NET 10, normale NuGet-Wiederherstellung der gesperrten Paketversionen.

```bash
dotnet restore beispiele/agent-framework-partial-history --locked-mode
dotnet run --project beispiele/agent-framework-partial-history --no-restore -c Release
```

Der [Prüfling](Program.cs) verwendet den echten ChatClientAgent und InMemoryChatHistoryProvider mit einem kontrollierten, netzwerkfreien IChatClient. Der Client liefert zunächst genau den Text `partial`; danach entweder einen zweiten Text `-final` oder er beobachtet die Cancellation des Aufrufers. Der Leser bricht alternativ die Enumeration ohne Cancellation ab. Das finally des Fake-Enumerators bestätigt dessen Dispose. Nach dem Terminalzustand wird der Sessionzustand über die SDK-API als JSON serialisiert, im selben Prozess neu eingelesen und bei einer tatsächlich ausgeführten Folgeanfrage geprüft. Die Sollausgabe steht in [expected.txt](expected.txt).

Die sechs Profile trennen Agent- und Run-Option, Abbruchausnahme, frühen Break und normalen Abschluss. Der experimentelle Marker `agent_framework.partial_response_message` kann nach dem JSON-Rundlauf als JsonElement vorliegen; die Probe prüft den booleschen Wert, nicht nur den CLR-Typ. Der erste naive Typvergleich mit `value is true` schlug fehl, obwohl die Teilnachricht gespeichert war.

Keine Tool-Aufrufe, keine externe Wirkung, kein Modell, kein Serviceverwaltungs-/Fortsetzungs- oder Per-Service-Call-Profil, keine Datenbank, kein Prozessneustart, kein Ausfalltest. Ein 15-Sekunden-Zeitlimit schützt die Probe; keine Latenzmessung. Linux x64, SDK 10.0.404 / Runtime 10.0.15; Microsoft.Agents.AI 1.29.0 und Microsoft.Extensions.AI 11.0.1. Die Warnungsunterdrückung gilt für den explizit experimentellen SDK-Vertrag in dieser Probe.

[Quellenstand: ChatClientAgentOptions](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgentOptions.cs#L317-L347) · [Fachartikel](../../wissen/dotnet/agent-framework-tool-aufrufe-und-freigaben.md#praxisprobe-ein-abgebrochener-agent-stream-ist-kein-bestätigter-chat-turn).
