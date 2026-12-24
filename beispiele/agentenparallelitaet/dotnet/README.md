# .NET-Gegenprobe: Queue-Ende, paralleler Fehler und Slotgrenze

Voraussetzung: .NET 10 SDK. Keine zusätzlichen Pakete oder Modellserver.

```bash
dotnet restore Probe.csproj
dotnet build Probe.csproj -c Release --no-restore
dotnet run --project Probe.csproj -c Release --no-build --no-restore
```

Erwartete Ausgabe:

```text
PASS Channel completion before effect
PASS WhenAll waits without cancelling sibling
PASS Semaphore does not bound waiting tasks
PASS Semaphore counts, does not verify owner
4/4 scenarios passed.
```

Ausgeführt am 24.12.2026 unter Linux mit SDK 10.0.404: Release-Build mit 0 Warnungen/0 Fehlern, zwei vollständige Läufe mit je 4/4 Szenarien. Gates statt Sleeps, Timeouts nur als Hängeschutz. Der simulierte fachliche Effekt ist eine lokale boolesche Variable, kein dauerhaftes Commit oder externe Publikation. Die absichtlich falsche Freigabe demonstriert Zählersemantik, keine Schwachstelle in .NET. Kein LLM-, Datenbank-, Last- oder Netzwerktest.

[Einordnung und Originalquellen](../../../wissen/agentic/agentenparallelitaet-und-fachlicher-abschluss.md#c-gegenprobe-wartende-tasks-und-fachlicher-abschluss).
