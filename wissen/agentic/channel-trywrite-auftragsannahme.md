---
title: "C# Channels: TryWrite bestätigt keine Auftragsannahme"
kind: guide
updated: 2026-12-24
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

**Wenn der Drop-Callback wirft:** In .NET 10.0.0 ruft `TryWrite` den Callback synchron nach Freigabe der internen Sperre, aber vor der Rückgabe auf. Bei `DropOldest` und `DropNewest` kann der Callback eine Exception auslösen, obwohl der Channel den Puffereintrag bereits ersetzt hat. Ein Fehler im Callback macht den Schreibvorgang also nicht rückgängig. Verwende den Callback für kurze, nicht werfende Telemetrie, nicht als Bestätigung oder als Anlass für einen blinden Wiederholungsversuch. [Quellcode in .NET 10.0.0](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L412-L446), geprüft am 10.12.2026; damals noch ohne eigenen Lauf der Callback-Fehlerfälle. Der folgende Praxisnachweis hat diese Lücke inzwischen geschlossen.

**Callback und asynchrone Fortsetzung nicht verwechseln:** `AllowSynchronousContinuations` ist standardmäßig `false` und steuert Fortsetzungen wartender asynchroner Channel-Operationen. Es macht den Drop-Callback nicht asynchron: Der Konstruktor erhält die Option und den Callback getrennt. Bei `true` kann ein Produzent zusätzlich Arbeit aus der Fortsetzung eines wartenden Lesers übernehmen. Für einen kurzen Anfragepfad den Standard beibehalten, bis eine Messung einen guten Grund zur Änderung zeigt. [Microsoft-Dokumentation](https://learn.microsoft.com/en-us/dotnet/api/system.threading.channels.channeloptions.allowsynchronouscontinuations?view=net-10.0) · [Channel-Factory in .NET 10.0.0](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.Channels/src/System/Threading/Channels/Channel.cs#L49-L66). Quellenprüfung am 10.12.2026, keine Durchsatzmessung.

**`WaitToWriteAsync` ist keine Platzreservierung.** Im Modus `Wait` können zwei wartende Produzenten nach dem Freigeben eines einzigen Platzes beide `true` erhalten. Der erste `TryWrite` füllt den Slot, der zweite liefert dann `false`. Für das Muster aus Warten und Schreiben muss der zweite Produzent erneut warten; alternativ übernimmt `WriteAsync` das Warten. In einem Drop-Modus kann `WaitToWriteAsync` sogar bei vollem Puffer `true` liefern. Keines dieser Signale ersetzt eine dauerhafte Auftragsquittung.

Quellenprüfung am 14.12.2026: [.NET 10.0.0, Benachrichtigung wartender Produzenten](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L255-L279), [Platz-/Modusprüfung](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L467-L496) und [Microsofts Erklärung des Mehrproduzentenfalls](https://devblogs.microsoft.com/dotnet/an-introduction-to-system-threading-channels/). Reproduktionsidee: Einen `Wait`-Channel mit Kapazität eins vorbefüllen, zwei Schreibbereitschaften abwarten lassen, einen Eintrag lesen, die beiden `TryWrite`-Aufrufe anschließend nacheinander durchführen. Erwartung: beide Bereitschaftssignale `true`, Schreibresultate `true` und `false`. Diese Mehrproduzentenprobe wurde am 24.12.2026 ergänzt und ausgeführt; der nachfolgende Praxisnachweis enthält auch die drei Drop-Modi.

Zwei weitere Fälle zeigen: `WriteAsync` wartet im Modus `Wait` auf freien Platz. Ein neu erstellter Channel enthält keinen alten Weckhinweis; der Test stellt ihn aus einer getrennten **In-Memory-Liste** offener Aufträge wieder her.

**Gegenprobe:** Ändere in einer Kopie der Datei die Erwartung für `DropWrite` von `(true, "A,B", "C")` auf `(false, "A,B", "C")`. Starte die Kopie statt des Originals. Der Test bricht ab, weil das beobachtete `true` eben nicht bedeutet, dass C beim Leser ankommt.

**Erneut ausgeführt am 09.12.2026:** Linux x64, .NET SDK 10.0.404. Sechs Sollfälle bestanden, die Gegenprobe schlug am erwarteten Vergleich fehl. Der neu erzeugte Channel simuliert den Verlust eines flüchtigen Hinweises. Kein Absturz eines realen Prozesses, keine Datenbankpersistenz, keine Aussage zu Durchsatz oder Fairness.

## Praxisnachweis: Exception und Bereitschaft am echten Channel

Am 24.12.2026 wurde der vorhandene [C#-Versuch](../../beispiele/channel-auftragsvertrag/ChannelContract.cs) von sechs auf 16 Sollfälle erweitert und zweimal mit SDK 10.0.404, Runtime 10.0.15, Linux x64 ausgeführt: jeweils 16/16 bestanden. Der neue Test verwendet die tatsächliche Channel-Implementierung, nicht einen Fake.

Bei Kapazität zwei liegen A und B im Puffer. Der Drop-Callback registriert das verworfene Element und wirft absichtlich eine Exception. Die aufrufende Methode meldet einen Fehler, aber der bereits eingetretene Puffereffekt bleibt erhalten:

| Voll-Modus | Ergebnis von TryWrite und WriteAsync | Danach gelesene Elemente | Callback hat erfasst |
| --- | --- | --- | --- |
| DropWrite | Exception | A, B | C |
| DropOldest | Exception | B, C | A |
| DropNewest | Exception | A, C | B |

Ob `C` tatsächlich im Puffer liegt, hängt also vom Modus ab, nicht davon, ob die Methode eine Exception gemeldet hat. Ein erneuter Versuch mit derselben fachlichen ID ist nur bei einem ausdrücklich definierten Idempotenzvertrag sicher. Bei einer flüchtigen Hinweis-Queue kann ein nicht werfender Callback Verluste zählen; der Task Store entscheidet weiterhin über die Auftragsannahme.

In einer separaten Probe warten zwei Producer auf denselben vollen `Wait`-Channel (ein Platz). Nach dem Lesen von A erhalten beide `WaitToWriteAsync`-Aufrufe `true`. Das erste `TryWrite(B)` gelingt, das zweite `TryWrite(C)` scheitert. Im jeweils vollen Channel mit `DropWrite`, `DropOldest` und `DropNewest` liefert die Bereitschaftsprüfung ebenfalls `true`, obwohl die Anzahl der Elemente weiterhin der Kapazität entspricht. Damit sind Bereitschaft, Aufnahme und Verlust eigenständige Messgrößen.

Quellabgleich mit [.NET Runtime 10.0.15, TryWrite und Callback](https://github.com/dotnet/runtime/blob/a3788b71495457354b64ca8040b6ded5ff6ca4f9/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L412-L445), [WaitToWriteAsync](https://github.com/dotnet/runtime/blob/a3788b71495457354b64ca8040b6ded5ff6ca4f9/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L467-L496) und [WriteAsync](https://github.com/dotnet/runtime/blob/a3788b71495457354b64ca8040b6ded5ff6ca4f9/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L593-L618). Die Probe ordnet konkrete Zustandsübergänge ein, keine Performance-, Fairness-, Persistenz- oder Inferenzmessung. Für Python bleibt der separate ausgeführte Queue-Vergleich unten maßgeblich; die native Python-Queue besitzt nicht dieselben Drop-Modi.

## Ein Annahmevertrag für echte Aufträge

1. **Auftrag speichern:** Wenn er einen Neustart überstehen muss, schreibt die API zuerst den Auftrag mit eindeutiger ID in den autoritativen Speicher. Erst ein bestätigter Commit rechtfertigt „Auftrag angenommen“. Das heißt noch nicht „Worker gestartet“.
2. **Worker wecken:** Der Channel kann danach die ID als Hinweis transportieren. Ein Drop ist ein nützliches Telemetriesignal, aber kein Update am fachlichen Auftrag.
3. **Offene Arbeit wiederfinden:** Beim Start und über einen begrenzten Abgleich liest der Worker offene Aufträge aus dem führenden Speicher. So kann er auch den Fall behandeln, dass der Auftrag gespeichert wurde, der Prozess aber vor dem Weckhinweis ausfiel. Vor der Ausführung braucht er einen gültigen Claim.

Das ist ein Entwurf, keine Messung der Produktionszuverlässigkeit. Der nächste überprüfbare Schritt ist die [Reservierung erst nach Commit](sqlite-claim-erst-nach-commit.md). Der [Crash nach der Zielwirkung](crash-nach-ziel-commit.md) ist eine weitere, getrennte Abnahme.

## Praxisbefund: Auch Verlustzähler können falsche Sicherheit vermitteln

Ein realer Quellbefund aus dem archivierten Avalonia-Diagnoseprojekt **Metriclonia**: Im Monitor werden UDP-Datagramme in einen begrenzten Channel mit 4.096 Einträgen und `DropWrite` gelegt. Der Zähler für verworfene Pakete steigt nur, wenn `TryWrite` den Wert `false` zurückgibt. [Konfiguration](https://github.com/wieslawsoltes/Metriclonia/blob/45216c000c3dd425d92e10a1ebf8e683f3962fee/Metriclonia.Monitor/Metrics/UdpMetricsListener.cs#L45-L51) · [Zählung und Abschlussmeldung](https://github.com/wieslawsoltes/Metriclonia/blob/45216c000c3dd425d92e10a1ebf8e683f3962fee/Metriclonia.Monitor/Metrics/UdpMetricsListener.cs#L99-L113).

Das Monitorprojekt zielt auf .NET 9. In [System.Threading.Channels 9.0.0](https://github.com/dotnet/runtime/blob/9d5a6a9aa463d6d10b0b0ba6d5982cc82f363dc3/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L415-L445) liefert `TryWrite` bei vollem Puffer in `DropWrite` dennoch `true`. Beim beendeten Schreibende liefert es dagegen [`false`](https://github.com/dotnet/runtime/blob/9d5a6a9aa463d6d10b0b0ba6d5982cc82f363dc3/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L368-L372). Ohne den separaten Drop-Callback zählt dieser Code also die regulären Pufferverluste nicht. Das ist eine anhand des Quellcodes belegte Lücke in der Messmethode, keine Aussage über die im realen Betrieb verlorene Anzahl. Die Anwendung wurde nicht ausgeführt.

Für eine verlusttolerante Messwert-Warteschlange lässt sich die Zählung so trennen (C#-Skizze; in diesem Abschnitt nicht erneut kompiliert):

```csharp
long droppedByCapacity = 0;
long rejectedAfterClose = 0;
var channel = Channel.CreateBounded<string>(
    new BoundedChannelOptions(4096) {
        FullMode = BoundedChannelFullMode.DropWrite
    },
    itemDropped: _ => Interlocked.Increment(ref droppedByCapacity));

void Offer(string item)
{
    if (!channel.Writer.TryWrite(item))
        Interlocked.Increment(ref rejectedAfterClose);
}
```

Der [Callback ist eine eigene Option](https://github.com/dotnet/runtime/blob/9d5a6a9aa463d6d10b0b0ba6d5982cc82f363dc3/src/libraries/System.Threading.Channels/src/System/Threading/Channels/Channel.cs#L55-L72). Der oben verlinkte bereits ausgeführte C#-Versuch belegt die Drop-Modi. Der Callback zählt nur lokale Channel-Verwerfungen. Er erfasst weder Datagramme, die den Prozess nie erreichen, noch fehlerhaft dekodierte Daten, und schon gar nicht erfolgreich abgeschlossene Agentenaufträge.

**Python-Vergleich:** `asyncio.Queue.put_nowait` unterscheidet in CPython 3.13 ausdrücklich [`QueueFull` und `QueueShutDown`](https://github.com/python/cpython/blob/v3.13.5/Lib/asyncio/queues.py#L156-L173). Der [vollständige Python-Test](../../beispiele/channel-auftragsvertrag/PythonQueueLoss.py) belegt diesen Unterschied:

```sh
python3.13 beispiele/channel-auftragsvertrag/PythonQueueLoss.py
```

Die beiden Tests liefen am 23.12.2026 mit CPython 3.13.5 zweimal erfolgreich. Bei Kapazität eins wurden aus A, B und anschließend C nach Shutdown genau ein Eintrag angenommen, einer wegen vollem Puffer und einer wegen geschlossenem Schreibende abgelehnt. Im zweiten Versuch wurden von drei simulierten Eingängen nur A angenommen und B/C als Kapazitätsablehnungen gezählt. Kein UDP-Test, keine .NET-9-Laufzeitmessung, keine Serverlastmessung. Für Agenten-Aufträge müssen Eingang, Annahme, Verwerfung, Abschluss und fachliche Wirkung ohnehin getrennt erfasst werden.

## Quellen

- Microsoft: [System.Threading.Channels und Verhalten bei vollem Channel](https://learn.microsoft.com/de-de/dotnet/core/extensions/channels#vollmodusverhalten), geprüft am 09.12.2026.
- [Technisches Handbuch, Kapitel 7.6: Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) zum getrennten Auftragszustand.
