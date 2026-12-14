---
title: "C# Channels: TryWrite bestätigt keine Auftragsannahme"
kind: guide
updated: 2026-12-14
tags: [dotnet, channel, queue, backpressure, orchestration]
description: "Eine C#-Übung zu bounded Channels, verworfenen Nachrichten und verlässlicher Auftragsannahme."
---

# C# Channels: TryWrite bestätigt keine Auftragsannahme

Ein Channel mit zwei Plätzen ist voll. Du bietest Auftrag C an. `TryWrite(C)` liefert `true`, aber kein Leser bekommt C. Das passiert im Modus `DropWrite`: Der Channel verwirft den neu angebotenen Eintrag. Wenn deine API aus dem Rückgabewert „Auftrag angenommen“ macht, verspricht sie mehr, als der Channel zusichert.

## Direkt ausprobieren

Mit Git und .NET 10 SDK. Keine weiteren Pakete, kein Modellserver:

```sh
git clone https://github.com/MaikHo/AI-KnowledgeBase.git
cd AI-KnowledgeBase
dotnet run --file beispiele/channel-auftragsvertrag/ChannelContract.cs
```

Der [C#-Versuch](../../beispiele/channel-auftragsvertrag/ChannelContract.cs) befüllt einen Channel der Größe zwei mit A und B und bietet dann C an. Bis dahin liest niemand. Anschließend leert der Test den Channel und vergleicht Rückgabewert, gelesene Elemente und den Drop-Callback getrennt.

| Voll-Modus | `TryWrite(C)` | Leser erhält | Drop-Callback erhält |
| --- | --- | --- | --- |
| `Wait` | `false` | A, B | nichts |
| `DropNewest` | `true` | A, C | B |
| `DropOldest` | `true` | B, C | A |
| `DropWrite` | `true` | A, B | C |

**Wenn der Drop-Callback wirft:** In .NET 10.0.0 ruft `TryWrite` den Callback synchron nach Freigabe der internen Sperre, aber vor der Rückgabe auf. Bei `DropOldest` und `DropNewest` kann der Callback eine Exception auslösen, obwohl der Channel den Puffereintrag bereits ersetzt hat. Ein Fehler im Callback macht den Schreibvorgang also nicht rückgängig. Verwende den Callback für kurze, nicht werfende Telemetrie, nicht als Bestätigung oder als Anlass für einen blinden Wiederholungsversuch. [Quellcode in .NET 10.0.0](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L412-L446), geprüft am 10.12.2026; der bestehende C#-Versuch testet keine werfenden Callbacks.

**Callback und asynchrone Fortsetzung nicht verwechseln:** `AllowSynchronousContinuations` ist standardmäßig `false` und steuert Fortsetzungen wartender asynchroner Channel-Operationen. Es macht den Drop-Callback nicht asynchron: Der Konstruktor erhält die Option und den Callback getrennt. Bei `true` kann ein Produzent zusätzlich Arbeit aus der Fortsetzung eines wartenden Lesers übernehmen. Für einen kurzen Anfragepfad den Standard beibehalten, bis eine Messung einen guten Grund zur Änderung zeigt. [Microsoft-Dokumentation](https://learn.microsoft.com/en-us/dotnet/api/system.threading.channels.channeloptions.allowsynchronouscontinuations?view=net-10.0) · [Channel-Factory in .NET 10.0.0](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.Channels/src/System/Threading/Channels/Channel.cs#L49-L66). Quellenprüfung am 10.12.2026, keine Durchsatzmessung.

**`WaitToWriteAsync` ist keine Platzreservierung.** Im Modus `Wait` können zwei wartende Produzenten nach dem Freigeben eines einzigen Platzes beide `true` erhalten. Der erste `TryWrite` füllt den Slot, der zweite liefert dann `false`. Für das Muster aus Warten und Schreiben muss der zweite Produzent erneut warten; alternativ übernimmt `WriteAsync` das Warten. In einem Drop-Modus kann `WaitToWriteAsync` sogar bei vollem Puffer `true` liefern. Keines dieser Signale ersetzt eine dauerhafte Auftragsquittung.

Quellenprüfung am 14.12.2026: [.NET 10.0.0, Benachrichtigung wartender Produzenten](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L255-L279), [Platz-/Modusprüfung](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L467-L496) und [Microsofts Erklärung des Mehrproduzentenfalls](https://devblogs.microsoft.com/dotnet/an-introduction-to-system-threading-channels/). Reproduktionsidee: Einen `Wait`-Channel mit Kapazität eins vorbefüllen, zwei Schreibbereitschaften abwarten lassen, einen Eintrag lesen, die beiden `TryWrite`-Aufrufe anschließend nacheinander durchführen. Erwartung: beide Bereitschaftssignale `true`, Schreibresultate `true` und `false`. Diese Mehrproduzentenprobe wurde nicht ausgeführt; die sechs vorhandenen Sollfälle bleiben unverändert.

Zwei weitere Fälle zeigen: `WriteAsync` wartet im Modus `Wait` auf freien Platz. Ein neu erstellter Channel enthält keinen alten Weckhinweis; der Test stellt ihn aus einer getrennten **In-Memory-Liste** offener Aufträge wieder her.

**Gegenprobe:** Ändere in einer Kopie der Datei die Erwartung für `DropWrite` von `(true, "A,B", "C")` auf `(false, "A,B", "C")`. Starte die Kopie statt des Originals. Der Test bricht ab, weil das beobachtete `true` eben nicht bedeutet, dass C beim Leser ankommt.

**Erneut ausgeführt am 09.12.2026:** Linux x64, .NET SDK 10.0.404. Sechs Sollfälle bestanden, die Gegenprobe schlug am erwarteten Vergleich fehl. Der neu erzeugte Channel simuliert den Verlust eines flüchtigen Hinweises. Kein Absturz eines realen Prozesses, keine Datenbankpersistenz, keine Aussage zu Durchsatz oder Fairness.

## Ein Annahmevertrag für echte Aufträge

1. **Auftrag speichern:** Wenn er einen Neustart überstehen muss, schreibt die API zuerst den Auftrag mit eindeutiger ID in den autoritativen Speicher. Erst ein bestätigter Commit rechtfertigt „Auftrag angenommen“. Das heißt noch nicht „Worker gestartet“.
2. **Worker wecken:** Der Channel kann danach die ID als Hinweis transportieren. Ein Drop ist ein nützliches Telemetriesignal, aber kein Update am fachlichen Auftrag.
3. **Offene Arbeit wiederfinden:** Beim Start und über einen begrenzten Abgleich liest der Worker offene Aufträge aus dem führenden Speicher. So kann er auch den Fall behandeln, dass der Auftrag gespeichert wurde, der Prozess aber vor dem Weckhinweis ausfiel. Vor der Ausführung braucht er einen gültigen Claim.

Das ist ein Entwurf, keine Messung der Produktionszuverlässigkeit. Der nächste überprüfbare Schritt ist die [Reservierung erst nach Commit](sqlite-claim-erst-nach-commit.md). Der [Crash nach der Zielwirkung](crash-nach-ziel-commit.md) ist eine weitere, getrennte Abnahme.

## Quellen

- Microsoft: [System.Threading.Channels und Verhalten bei vollem Channel](https://learn.microsoft.com/de-de/dotnet/core/extensions/channels#vollmodusverhalten), geprüft am 09.12.2026.
- [Technisches Handbuch, Kapitel 7.6: Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) zum getrennten Auftragszustand.
