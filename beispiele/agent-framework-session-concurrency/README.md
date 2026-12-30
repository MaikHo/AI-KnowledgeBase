# Microsoft Agent Framework 1.29.0 – Session und Turn-Parallelität

## Start

Voraussetzungen: .NET 10, die per Lockfile gepinnten NuGet-Pakete und ein normaler .NET-Restore.

```bash
dotnet restore beispiele/agent-framework-session-concurrency --locked-mode
dotnet run --project beispiele/agent-framework-session-concurrency --no-restore -c Release
```

Der [C#-Prüfling](Program.cs) nutzt den echten ChatClientAgent und InMemoryChatHistoryProvider, jedoch einen synthetischen IChatClient ohne Netzwerk. Zwei explizite Ereignisschranken halten A an der Modellgrenze und erlauben B, bevor A abgeschlossen ist. Im serialisierten Profil hält der Host ein SemaphoreSlim für die testweise gemeinsame Session während des gesamten Agentenlaufs. In einer mehrmandantenfähigen Anwendung muss der Host eine passende autorisierte Session-Identität für diese Koordination verwenden.

| Profil | B überholt A? | Welche frühere Unterhaltung sieht B? | Reihenfolge beim Rücklesen |
| --- | --- | --- | --- |
| shared-unguarded | Ja | seed-a, ack:seed-a, nicht A | B, A |
| shared-tools-serial | Ja | seed-a, ack:seed-a, nicht A | B, A |
| separate-sessions | Ja | Nur seed-b, ack:seed-b | Jede Session separat |
| shared-serialized | Nein | seed-a, ack:seed-a, a, ack:a | A, B |

Nach Terminalzustand beider Turns wird die Session über die SDK-Serialisierung in JSON gesichert, im selben Prozess neu eingelesen und als Folgeaufruf tatsächlich wieder verwendet. Die Sollausgabe steht in [expected.txt](expected.txt); alle vier Profile prüfen die exakten Nachrichtenfolgen, auch beide getrennten Sessions. Ein Zeitlimit von 15 Sekunden schützt nur den Test vor Hängern; es ist keine gemessene Latenz.

Linux x64, SDK 10.0.404 / Runtime 10.0.15; Microsoft.Agents.AI 1.29.0, Microsoft.Extensions.AI 11.0.1. Die Probe behauptet keine zufällige Speicherbeschädigung, keine Wiederaufnahme nach Prozessabsturz, keine DB-Persistenz, keine gezielte Fehlerbehandlung bei Lock-Verlust, keine Tool-Ausführung und keinen echten Modell- oder Lasttest. Es wurde bewusst ein vom SDK nicht unterstützter Parallelfall untersucht; nicht als produktiven Ablauf übernehmen.

[Versionierte Regeln zur Session](https://github.com/microsoft/agent-framework/blob/05e5fe82a560672d6a04d688e294f5d1732daefc/skills/agent-framework-builder-dotnet/references/agent-builder.md#sessions) · [Fachartikel](../../wissen/dotnet/agent-framework-tool-aufrufe-und-freigaben.md#praxisprobe-eine-session-ist-kein-paralleler-turn-kanal).
