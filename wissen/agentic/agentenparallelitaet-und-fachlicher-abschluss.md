---
title: "Agentenparallelität: Warteschlange, Abbruch und fachlicher Abschluss"
kind: guide
updated: 2026-12-29
tags: [agentic-ai, orchestration, context-engineering, budgets, python, dotnet, testing]
description: "Warum ein freier Slot, Queue-Abschluss oder Task-Fehler noch keinen erledigten Auftrag beweist."
---

# Agentenparallelität: Warteschlange, Abbruch und fachlicher Abschluss

Ein Agent verteilt eine Recherche an drei Worker. Einer meldet einen Fehler, ein anderer rechnet weiter, und der dritte wartet noch auf einen Modellslot. Wenn der Host nun den Auftrag als abgeschlossen markiert, kann er sowohl Ergebnisse verlieren als auch dieselbe Arbeit doppelt starten.

Dafür sind getrennte Zustände nötig: Aufnahme, Warten, Ausführung, Abbruchanforderung, tatsächliches Ende der Ausführung und fachlich bestätigter Abschluss. Diese Vertiefung setzt die [Kontext- und Run-Budgets](kontext-und-run-budgets.md) sowie die [Auftragsannahme mit .NET Channels](channel-trywrite-auftragsannahme.md) voraus, betrifft aber eine andere Frage: **Wann darf der Host die Arbeit wirklich abschließen oder Kapazität neu vergeben?**

## 1. Ein Semaphor begrenzt aktive Slots, nicht die Zulassung

Ein `asyncio.BoundedSemaphore(1)` begrenzt bei korrekter Benutzung den gleichzeitig zugelassenen Abschnitt auf einen Slot. Es verhindert jedoch nicht, dass die Anwendung für jede eingehende Anfrage sofort einen wartenden Task anlegt. Die Schranke prüft zudem den Zähler und nicht die Identität des Besitzers eines Permits.

**Eigene Versuche (CPython 3.13.5, Linux, 22.12.2026):** Drei synthetische Fälle jeweils zweimal erfolgreich:

| Fall | Beobachtung |
| --- | --- |
| Ein Permit belegt, 32 weitere Tasks gestartet | Alle 32 warten; das Semaphor lehnt sie nicht wegen der Zahl der Wartenden ab. |
| Task A wird geweckt, aber vor der Rückkehr aus acquire abgebrochen | Der reservierte Slot geht an den nächsten wartenden Task B. |
| Ein fremder Aufrufer gibt einen Slot frei, den er nicht erworben hat | Trotz Schranke eins können zwei Aufgaben gleichzeitig im kritischen Abschnitt sein; erst eine spätere überzählige Freigabe wirft ValueError. |

Der letzte Fall ist absichtlicher API-Fehlgebrauch, keine Sicherheitslücke in Python. Ein Host sollte deshalb Zulassung und erlaubte Warteschlangenlänge separat begrenzen und nur eine tatsächlich erworbene Freigabe im zugehörigen Ablauf zurückgeben. Eine Freigabe nach Cancellation ist kein Beweis, dass ein über HTTP gestarteter Modellauftrag bereits aufgehört hat. Die [ausgeführte Thread-Folgeprobe](../dotnet/timeout-ist-kein-worker-stopp.md#python-ein-abgebrochenes-await-stoppt-keine-laufende-thread-funktion) zeigt, dass selbst bei korrekter Semaphor-Verwendung der nächste Worker zugelassen werden kann, obwohl der vorherige Thread noch läuft.

Quellen: [CPython 3.13.5: Semaphore-Implementierung](https://github.com/python/cpython/blob/v3.13.5/Lib/asyncio/locks.py#L352-L464), [asyncio-Synchronisationsprimitive](https://docs.python.org/3.13/library/asyncio-sync.html#asyncio.Semaphore).

## 2. Queue-Ende und erledigte Geschäftsaufträge unterscheiden

Python `asyncio.Queue` verwaltet zusätzlich zur Puffergröße einen Zähler noch nicht quittierter Elemente. Mit der seit Python 3.13 vorhandenen Shutdown-Funktion gelten beim sofortigen Shutdown andere Regeln als beim geordneten Leeren.

**Eigene Versuche:** Drei synthetische CPython-3.13.5-Tests jeweils zweimal erfolgreich.

| Fall | Beobachtung |
| --- | --- |
| A und B liegen im Puffer, sofortiger Shutdown | Der Puffer wird verworfen; join kehrt ohne irgendeinen fachlichen Effekt zurück. |
| Worker hat A entnommen, B liegt noch im Puffer; sofortiger Shutdown | B wird verworfen, join wartet noch auf die Quittung von A. Erst danach endet join. |
| Geordneter Shutdown | Neue Aufnahmen werden abgelehnt; A und B können abgearbeitet und quittiert werden. |

Eine manuelle `task_done()`-Quittung zählt die interne Arbeitseinheit herunter. Sie bestätigt nicht automatisch, dass beispielsweise eine Datei geprüft und atomar veröffentlicht wurde.

**.NET-Gegenstück, Quellenprüfung:** Der [BoundedChannel in .NET 10.0.0](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L237-L253) schließt das Schreiben; die Reader-Completion kann sich beim Entnehmen des letzten gepufferten Elements vervollständigen. Sie besitzt keinen fachlichen Quittungszähler wie eine individuell verwendete Python-Queue. [Entnahmepfad und Completion](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs#L305-L360) · [ChannelReader.ReadAllAsync](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.Channels/src/System/Threading/Channels/ChannelReader.cs#L98-L111).

Für einen C#-Worker können deshalb zwei Aufgaben längst aus der Queue entnommen sein, während die Verarbeitung einer davon noch blockiert. Ein `await channel.Reader.Completion` darf nicht die einzige Finish-Bedingung sein. Die [C#-Gegenprobe vom 24.12.2026](#c-gegenprobe-wartende-tasks-und-fachlicher-abschluss) bestätigt dies mit einem angehaltenen Worker. Siehe auch [Workflow-Checkpoints](workflow-checkpoints.md) für dauerhaft nachweisbare Zustandsübergänge.

## 3. Fehler eines parallelen Zweigs: Wer wartet auf wen?

**Eigene Versuche:** Zwei weitere synthetische CPython-3.13.5-Tests jeweils zweimal erfolgreich. Die Tests synchronisierten Ereignisse mit Events statt mit geratenen Schlafzeiten.

- Bei Standard-`asyncio.gather` kommt der erste Fehler beim wartenden Aufrufer an. Ein Geschwistertask kann dabei noch aktiv sein. Ein nachträgliches Cancel des bereits beendeten Gather-Future stoppt ihn nicht.
- `asyncio.TaskGroup` fordert beim Fehler eines Zweigs den Abbruch der übrigen an und wartet auf deren Aufräumarbeit. Die ExceptionGroup erreicht den Aufrufer im Test erst, nachdem ein bewusst angehaltener finally-Abschnitt fortgesetzt wurde.

[CPython 3.13.5: gather](https://github.com/python/cpython/blob/v3.13.5/Lib/asyncio/tasks.py#L784-L871) · [TaskGroup](https://github.com/python/cpython/blob/v3.13.5/Lib/asyncio/taskgroups.py#L109-L173).

**.NET-Gegenstück, Quellenprüfung:** [Task.WhenAll im Runtime-Quellstand 10.0.0](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Private.CoreLib/src/System/Threading/Tasks/Task.cs#L6082-L6210) sammelt die Abschlüsse der übergebenen Tasks. Es fordert bei einem Fehler nicht selbst automatisch die Cancellation der Geschwister an. Ein Host muss eine solche Policy mit einem gemeinsamen CancellationToken und eigenem Abschlussvertrag umsetzen. Die [C#-Gegenprobe](#c-gegenprobe-wartende-tasks-und-fachlicher-abschluss) bestätigt dieses Verhalten in .NET 10.

### .NET: Parallel.ForEachAsync wartet nur auf die ihm zugeordnete Arbeit

Wer ein begrenztes Arbeitspaket in C# verarbeitet, kann `Parallel.ForEachAsync` statt einer selbst gebauten Task-Liste verwenden. Im gepinnten .NET-10.0.0-Quellstand holen Worker die nächste Eingabe ab, beachten die interne Cancellation und warten jeweils mit `await` auf den Schleifenrumpf. Ein Fehler im Rumpf wird gespeichert und löst Cancellation der Worker aus. Der letzte Worker schließt den übergeordneten Task ab. Anders als bei `Task.WhenAll` wird hier intern ein Abbruch der anderen Worker angefordert; das ist dennoch kein zwangsweiser Stopp.

**Eigene Praxisprobe (Linux, .NET SDK 10.0.404, 24.12.2026):** Zwei synthetische Fälle jeweils zweimal erfolgreich, Release-Build ohne Warnungen oder Fehler. Die Ereignisse werden über `TaskCompletionSource` synchronisiert, nicht über angenommene Schlafzeiten.

| Fall | Beobachtung |
| --- | --- |
| Vier Elemente, `MaxDegreeOfParallelism = 2`: erste Iteration wirft, zweite ignoriert das empfangene Cancellation-Signal bis zur kontrollierten Freigabe | Nur Elemente 0 und 1 gestartet. Schleifentask bleibt bis zur Rückkehr des zweiten Rumpfs offen; der zweite synthetische Effekt tritt noch ein, dann erhält der Aufrufer die ursprüngliche Exception. |
| DOP 2, vier Rümpfe starten je eine Kindaufgabe, geben aber unmittelbar `ValueTask.CompletedTask` zurück | Schleifentask erfolgreich, obwohl alle vier Kindaufgaben noch aktiv sind. Bewusster Fehlgebrauch; erst das zusätzliche `Task.WhenAll` wartet auf die abgekoppelte Arbeit. |

**Konsequenz:** DOP begrenzt die gleichzeitig verarbeiteten Schleifenrümpfe (bei korrekt erwarteter Arbeit), weder alle abgekoppelten Aufgaben noch die Zahl der insgesamt gestarteten Modellanfragen oder die Tokenkosten. Warte im Rumpf auf die tatsächlich zugehörige lokale Arbeit; Remote-Abbrüche brauchen einen eigenen Zielnachweis. Ein erfolgreich beendeter Schleifentask ist zudem keine dauerhafte fachliche Bestätigung. Für Auftrags-, Zeit- und Tokenbudgets muss der Host weiter eigene Reservierungs- und Abnahmegrenzen setzen.

[Reproduzierbare Probe](../../beispiele/agentenparallelitaet/parallel-foreach/README.md) · [C#-Quellcode](../../beispiele/agentenparallelitaet/parallel-foreach/Program.cs) · [.NET 10.0.0: Worker-Schleife (Zeilen 268–328)](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.Tasks.Parallel/src/System/Threading/Tasks/Parallel.ForEachAsync.cs#L268-L328) · [Fehlerspeicherung und Abschluss (Zeilen 612–665)](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Threading.Tasks.Parallel/src/System/Threading/Tasks/Parallel.ForEachAsync.cs#L612-L665). Die Python-TaskGroup-Gegenprobe steht oben; kein zweites Python-Beispiel für diese .NET-spezifische API und kein realer Modell-/Lastlauf.

### Erstes fertiges Ergebnis ist nicht erstes abgenommenes Ergebnis

`Task.WhenAny` in .NET und `asyncio.wait(..., return_when=FIRST_COMPLETED)` in Python melden die Fertigstellung mindestens eines Kandidaten, nicht dessen fachliche Eignung. Bei .NET kann der äußere Task erfolgreich sein, obwohl der zurückgegebene Kindtask fehlgeschlagen oder abgebrochen ist. Python liefert Mengen abgeschlossener und noch laufender Tasks; das Ergebnis bzw. die Exception ist separat abzurufen. Beide APIs beenden die übrigen Kandidaten nicht automatisch.

**Eigene Praxisprobe (Linux, .NET SDK 10.0.404 und CPython 3.12.16, 24.12.2026):** Je zwei synthetische Szenarien in beiden Sprachen zweimal erfolgreich, .NET-Release-Build ohne Warnungen und Fehler. Eine vorab definierte Qualitätsgrenze von 80 (nur eine Testzahl, kein Modellscore) unterscheidet fachlich geeignete Antworten von bloß erfolgreichen Tasks. Die Ereignisse werden kontrolliert freigegeben, ohne Zeitannahmen.

| Szenario | Beobachtung |
| --- | --- |
| Fehler, dann Ergebnis 20, dann Ergebnis 90 | Der erste Fehler ist sichtbar; das erste erfolgreiche Ergebnis wird fachlich abgelehnt; erst 90 erfüllt die Grenze. Ein weiterer Kandidat bleibt danach aktiv und erzeugt nach seiner Freigabe noch einen synthetischen Effekt. |
| Der erste Kandidat wird abgebrochen | Der andere Kandidat bleibt aktiv und liefert später ein Ergebnis. |

**Konsequenz:** Für die Evaluation von Agentenparallelität muss die Zeit bis zur *ersten fachlich abgenommenen* Antwort von der Zeit bis zum vollständigen Abschluss und dem gesamten verbrauchten Budget getrennt werden. Der Host prüft Fehler, Qualität und Herkunft, fordert bei Bedarf den Abbruch weiterer Kandidaten an und beobachtet deren tatsächlichen Abschluss. Ein Abbruchsignal allein beweist weder das Ende eines Remote-Auftrags noch das Ausbleiben späterer Wirkungen. Die Probe belegt keine Modellqualität, Chatlatenz oder gemessenen Geschwindigkeitsvorteile.

[Reproduzierbare Probe](../../beispiele/agentenparallelitaet/first-verified-result/README.md) · [C#-Quellcode](../../beispiele/agentenparallelitaet/first-verified-result/Program.cs) · [Python-Quellcode](../../beispiele/agentenparallelitaet/first-verified-result/probe.py) · [.NET 10.0.0: Task.WhenAny](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Private.CoreLib/src/System/Threading/Tasks/Task.cs#L6516-L6556) · [CPython 3.12.16: wait](https://github.com/python/cpython/blob/v3.12.16/Lib/asyncio/tasks.py#L435-L466) · [CPython: interne Wartefunktion](https://github.com/python/cpython/blob/v3.12.16/Lib/asyncio/tasks.py#L522-L563).

## 4. Agenten-SDKs: Verbrauch zählen ist etwas anderes als Zulassung

Zwei versionierte Quellenbeispiele zeigen, weshalb eine lokale Agentenlimitierung beim Delegieren nicht unbedingt ein globales Auftragsbudget darstellt.

- **OpenAI Agents SDK Python v0.29.0:** Der Runner erhöht seinen eigenen Turn-Zähler; ein Handoff bleibt im selben Lauf. Ein Agent als Tool startet dagegen einen eigenen Runner mit eigenem Turn-Limit. Zwar kann ein Tool-Kontext das Usage-Objekt teilen, daraus entsteht jedoch kein gemeinsames Zulassungsbudget. Im Streaming kann Usage bis zum letzten Chunk unvollständig sein. [Runner](https://github.com/openai/openai-agents-python/blob/853434bcd78ca542363ead8504d20cd56a49d011/src/agents/run.py#L854-L889) · [Agent.as_tool](https://github.com/openai/openai-agents-python/blob/853434bcd78ca542363ead8504d20cd56a49d011/src/agents/agent.py#L999-L1026) · [Usage-Kontext](https://github.com/openai/openai-agents-python/blob/853434bcd78ca542363ead8504d20cd56a49d011/src/agents/run_context.py#L214-L228).
- **Pydantic AI v2.83.0:** Request-Limits und Request-Zählung sind an den Run-/Usage-Vertrag gebunden; ein gezählter Modell-Response ist nicht automatisch jeder HTTP-Versuch. Die Implementierung enthält eine Reservierung für gleichzeitig laufende Agenten, die dasselbe Usage-Objekt teilen. Eine lokale Objektzuordnung ist keine dauerhafte, verteilte Reservierung. [UsageLimits](https://github.com/pydantic/pydantic-ai/blob/673c8b24bda051be5b0c27bf9dbbdcfb6d20b6c7/pydantic_ai_slim/pydantic_ai/usage.py#L552-L624) · [Reservierungslogik](https://github.com/pydantic/pydantic-ai/blob/673c8b24bda051be5b0c27bf9dbbdcfb6d20b6c7/pydantic_ai_slim/pydantic_ai/_usage_reservations.py#L51-L73) · [Gegenproben im Upstream-Testcode](https://github.com/pydantic/pydantic-ai/blob/673c8b24bda051be5b0c27bf9dbbdcfb6d20b6c7/tests/test_usage_limits.py#L2395-L2463).

Die SDK-Quellen und die verlinkten Upstream-Tests wurden gelesen, nicht selbst ausgeführt. Es handelt sich nicht um ein Benchmark-Ergebnis und nicht um einen allgemeinen Vergleich der SDKs.

### Praxisprobe: Dasselbe Usage-Objekt ist noch kein gemeinsames Budget

Pydantic AI verwaltet die noch nicht abgeschlossenen Reservierungen in einer lokalen Tabelle, die nach der Identität des `RunUsage`-Objekts unterscheidet. `request_limit` begrenzt die in die Historie übernommenen Modellantworten, nicht jeden einzelnen Transportversuch. Eine laufende Anfrage wird nur dann reserviert, wenn für diesen Lauf ein Request-Limit gesetzt ist. Die Reservierung ist kein dauerhaft gespeicherter Zähler.

**Eigene Versuche vom 23.12.2026:** CPython 3.12.16, installiertes `pydantic-ai-slim==2.83.0`, ausschließlich lokale FunctionModels. Vier Fälle, jeweils zweimal am unveränderten Testskript grün. Die Modellaufrufe werden über Events beziehungsweise eine Queue synchronisiert, nicht über willkürliche Schlafzeiten.

| Fall | Beobachtung |
| --- | --- |
| A und B verwenden dasselbe Usage-Objekt, beide Request-Limit 1 | Während A im Modell wartet, bleibt der Zähler bei 0. B wird trotzdem vor seinem Modellaufruf abgewiesen. Nach A: Requests = 1. |
| A und B verwenden zwei getrennte, anfänglich wertgleiche Usage-Objekte, jeweils Limit 1 | Beide Modellfunktionen laufen gleichzeitig. Beide Zähler ergeben anschließend jeweils 1. Es gibt kein gemeinsames Limit. |
| A verwendet dasselbe Usage-Objekt wie B, jedoch ohne Request-Limit; B hat Limit 1 | Beide Modellfunktionen werden zugelassen. Nach Abschluss steht der gemeinsame Zähler auf 2. B ist nicht durch eine globale Schranke geschützt, wenn A nicht daran teilnimmt. |
| Modellfunktion A wirft einen Fehler; B verwendet danach dasselbe Usage-Objekt und Limit 1 | A wurde tatsächlich aufgerufen, wird aber nicht als abgeschlossene Antwort gezählt. B darf anschließend laufen, Requests = 1 bei zwei beobachteten Modellfunktionsversuchen. |

Die dritte Probe ist keine Sicherheitslücke; sie zeigt eine bewusst uneinheitliche Host-Konfiguration. Der vierte Fall behauptet nicht, dass die fehlgeschlagene Provider-Anfrage keine Kosten verursachen würde. Genau dafür muss ein Host **Versuche, tatsächliche aktive Arbeit, akzeptierte Antworten und Token-/Kostenverbrauch separat** erfassen.

**Ausführen:** In einer isolierten Python-3.12-Umgebung die [festgehaltenen Paketversionen](../../beispiele/agentenparallelitaet/pydantic-requirements.txt) installieren (`python -m pip install -r pydantic-requirements.txt`) und die [vollständige Probe](../../beispiele/agentenparallelitaet/pydantic_reservation_probe.py) mit `python pydantic_reservation_probe.py` ausführen. Die Probe deaktiviert reale Modellrequests, Versionscheck und Banner und benötigt keine Zugangsdaten. Die Installation benötigt Paketquellen; es wurde keine Netzwerkisolationsprüfung durchgeführt. Kein lokaler LLM-Server, keine tatsächlichen Modell-/Token- oder Durchsatzmessungen.

**Übertragung auf .NET:** Eine pro Worker neu erzeugte Instanz eines Limiters begrenzt ebenfalls nur ihren eigenen Geltungsbereich. Eine gemeinsame Instanz löst nur die entsprechende lokale Admission-Grenze; etwa `SemaphoreSlim(1)` begrenzt aktive Slots, nicht die Gesamtzahl der Modellversuche. Für ein globales Auftragsbudget muss der Host vor dem Start dieselbe Auftrags-ID, dieselbe Policy und eine atomare Reservierung für alle teilnehmenden Worker durchsetzen. Getrennte Prozessgrenzen erfordern einen gemeinsamen autoritativen Zustand. Die [C#-Gegenprobe](#c-gegenprobe-wartende-tasks-und-fachlicher-abschluss) belegt die Semaphore-Eigenschaften; ein globales Auftragsbudget ist weiterhin ein eigener Entwurf.

Quellen: [Pydantic AI v2.83.0: UsageLimits-Vertrag](https://github.com/pydantic/pydantic-ai/blob/673c8b24bda051be5b0c27bf9dbbdcfb6d20b6c7/pydantic_ai_slim/pydantic_ai/usage.py#L552-L624), [Identität und Reservierungstabelle](https://github.com/pydantic/pydantic-ai/blob/673c8b24bda051be5b0c27bf9dbbdcfb6d20b6c7/pydantic_ai_slim/pydantic_ai/_usage_reservations.py#L51-L73), [Prüfung und Freigabe](https://github.com/pydantic/pydantic-ai/blob/673c8b24bda051be5b0c27bf9dbbdcfb6d20b6c7/pydantic_ai_slim/pydantic_ai/_usage_reservations.py#L207-L241), [Upstream-Test zur Freigabe bei Fehlern](https://github.com/pydantic/pydantic-ai/blob/673c8b24bda051be5b0c27bf9dbbdcfb6d20b6c7/tests/test_usage_limits.py#L2475-L2500). Ergänzt die Architekturfrage in [Handbuch Kap. 12.3](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/03_Agent-Orchestrator.md), das die Begrenzung paralleler Modellrequests dem Scheduler zuordnet.

**Konkreter OpenCode-Gegenbefund:** [Subagent-Join in 2.6.7](opencode-autonomer-langlauf.md#opencode-267-subagent-join-ist-keine-fachliche-abnahme) wartet auf zugeordnete Hintergrundarbeit, aber ein quittierter Abbruch kann den Join freigeben, ohne den benötigten Test erfolgreich abzuschließen. Die dortige synthetische Probe trennt das technische Ende vom fachlichen Votum.

## 5. Ein kleiner Host-Vertrag

Die Anwendung in C# oder Python sollte jeden Auftrag eindeutig identifizieren und mindestens die folgenden Fragen getrennt beantworten:

| Zustand/Nachweis | Was muss belegbar sein? |
| --- | --- |
| Angenommen | Budget und Queue-Zulassung reserviert, eindeutige Auftrags-ID gespeichert. |
| Wartend | Noch kein aktiver Modellslot; Wartefrist bleibt begrenzt. |
| Aktiv | Tatsächlich gestarteter Worker, reserviertes Auftragsbudget und gewähltes Modell. |
| Abbruch angefordert | Keine neuen Schritte zulassen; Zielaktivität kann noch laufen. |
| Ausführung beendet | Worker und zugehörige lokale Ausgaben beendet; bei Remote-Aufrufen getrennte Bestätigung der Zielseite erforderlich. |
| Fachlich abgeschlossen | Ergebnis anhand des Auftrags verifiziert und als dauerhafter Status gespeichert. |
| Verworfen/eingestellt | Keine fachliche Erfolgsquittung; Wiederaufnahme und verspätete Ergebnisse explizit behandeln. |

Vergib ein gemeinsames Gesamtbudget beim Host vor dem Start eines Kindes; gib nicht verbrauchte Reservierungen nur nach dem dafür definierten Ende zurück. Separat erfassen: Modellaufrufe bzw. tatsächliche Transportversuche, verbrauchte Tokens, wartende Producer, aktive Worker, Fehler, mögliche späte Zielwirkungen. Eine lokale Summe oder das Ende einer Task-Gruppe ist nicht gleich der dauerhaften, atomaren Ergebnisintegration.

## 6. Reproduzierbare Python-Gegenproben

Voraussetzung ist CPython 3.13.5 oder eine kompatible 3.13-Version; die drei Dateien benötigen nur die Standardbibliothek und keine Netzverbindung. Speichere jeden folgenden Codeblock separat als `semaphore_probe.py`, `queue_probe.py` und `group_probe.py`. Starte sie mit `python3.13 dateiname.py`. Der erste Block meldet drei bestandene Szenarien; die beiden Unittest-Blöcke melden drei bzw. zwei Tests. In der eigenen Probe vom 22.12.2026 wurden alle acht Szenarien jeweils zweimal ausgeführt. Die Testdaten sind künstlich; keine Aussage über RAM, reale Modelle oder produktiven Durchsatz.

### Semaphore

```python
import asyncio
import contextlib

async def waiting_not_bounded():
    s = asyncio.BoundedSemaphore(1)
    started = asyncio.Queue()
    await s.acquire()
    async def waiter(i):
        started.put_nowait(i)
        async with s:
            raise AssertionError('no waiter should get a slot yet')
    tasks = [asyncio.create_task(waiter(i)) for i in range(32)]
    assert {await started.get() for _ in tasks} == set(range(32))
    assert all(not t.done() for t in tasks) and s.locked()
    for t in tasks:
        t.cancel()
    assert all(isinstance(x, asyncio.CancelledError) for x in await asyncio.gather(*tasks, return_exceptions=True))
    s.release()
    assert not s.locked()
    print('1: cap=1, 32 waiting coroutines accepted; cancellation and release restored capacity')

async def cancelled_grant_restored():
    s = asyncio.BoundedSemaphore(1)
    await s.acquire()
    started=asyncio.Queue(); acquired=asyncio.Queue()
    async def worker(i):
        started.put_nowait(i)
        async with s:
            acquired.put_nowait(i)
    a=asyncio.create_task(worker('A'))
    assert await started.get()=='A'
    b=asyncio.create_task(worker('B'))
    assert await started.get()=='B'
    # No await between handoff and cancel: A's waiter is signaled, its task cannot yet resume.
    s.release(); a.cancel()
    with contextlib.suppress(asyncio.CancelledError): await a
    assert a.cancelled()
    await b
    assert acquired.get_nowait()=='B' and acquired.empty() and not s.locked()
    print('2: cancellation between wake-up and acquire return transferred permit to B')

async def bounded_does_not_verify_owner():
    s=asyncio.BoundedSemaphore(1)
    entered=asyncio.Queue(); release_a=asyncio.Event(); release_b=asyncio.Event()
    async def worker(name,release):
        await s.acquire()
        entered.put_nowait(name)
        await release.wait()
        try: s.release(); return 'released'
        except ValueError: return 'too many releases'
    a=asyncio.create_task(worker('A',release_a))
    assert await entered.get()=='A' and s.locked()
    # Parent has no acquired permit. BoundedSemaphore checks only the counter.
    s.release()
    b=asyncio.create_task(worker('B',release_b))
    assert await entered.get()=='B' and not a.done() and not b.done()
    release_a.set(); assert await a=='released'
    release_b.set(); assert await b=='too many releases'
    print('3: both A and B entered with bound 1 after foreign release; over-release only caught later')

async def main():
    async with asyncio.timeout(5):
        await waiting_not_bounded()
        await cancelled_grant_restored()
        await bounded_does_not_verify_owner()

asyncio.run(main())

```

### Queue-Shutdown

```python
import asyncio
import unittest

class QueueShutdownTests(unittest.IsolatedAsyncioTestCase):
    async def test_immediate_discards_without_success(self):
        q = asyncio.Queue()
        effects = []
        q.put_nowait('a')
        q.put_nowait('b')
        q.shutdown(immediate=True)
        await asyncio.wait_for(q.join(), 1)
        self.assertEqual(q.qsize(), 0)
        self.assertEqual(effects, [])
        with self.assertRaises(asyncio.QueueShutDown):
            q.get_nowait()
        with self.assertRaises(asyncio.QueueShutDown):
            q.put_nowait('c')

    async def test_immediate_does_not_finish_inflight(self):
        q = asyncio.Queue()
        got = asyncio.Event()
        finish = asyncio.Event()
        joining = asyncio.Event()
        effects = []
        q.put_nowait('a')
        q.put_nowait('b')
        async def worker():
            item = await q.get()
            got.set()
            await finish.wait()
            effects.append(item)
            q.task_done()
        async def joiner():
            joining.set()
            await q.join()
        work = asyncio.create_task(worker())
        waiter = None
        try:
            await asyncio.wait_for(got.wait(), 1)
            q.shutdown(immediate=True)
            self.assertEqual(q.qsize(), 0)
            waiter = asyncio.create_task(joiner())
            await asyncio.wait_for(joining.wait(), 1)
            self.assertFalse(waiter.done())
            self.assertFalse(work.done())
            self.assertEqual(effects, [])
            finish.set()
            await asyncio.wait_for(work, 1)
            await asyncio.wait_for(waiter, 1)
            self.assertEqual(effects, ['a'])
        finally:
            finish.set()
            tasks = [work] + ([waiter] if waiter is not None else [])
            for task in tasks:
                if not task.done():
                    task.cancel()
            await asyncio.gather(*tasks, return_exceptions=True)

    async def test_graceful_drains_and_rejects_new_put(self):
        q = asyncio.Queue()
        effects = []
        q.put_nowait('a')
        q.put_nowait('b')
        q.shutdown()
        with self.assertRaises(asyncio.QueueShutDown):
            q.put_nowait('c')
        for _ in range(2):
            effects.append(await q.get())
            q.task_done()
        await asyncio.wait_for(q.join(), 1)
        self.assertEqual(effects, ['a', 'b'])
        with self.assertRaises(asyncio.QueueShutDown):
            await q.get()

if __name__ == '__main__':
    unittest.main(verbosity=2)

```

### Fehler in parallelen Tasks

```python
import asyncio
import unittest

class GroupProbe(unittest.IsolatedAsyncioTestCase):
    async def test_gather_error_leaves_worker_active(self):
        started = asyncio.Event()
        release = asyncio.Event()
        effects = []
        async def worker():
            started.set()
            await release.wait()
            effects.append("worker finished")
        async def fail():
            await started.wait()
            raise ValueError("synthetic")
        sibling = asyncio.create_task(worker())
        group = asyncio.gather(fail(), sibling)
        try:
            with self.assertRaises(ValueError):
                await asyncio.wait_for(group, 2)
            self.assertTrue(group.done())
            self.assertFalse(sibling.done())
            self.assertFalse(group.cancel())
            release.set()
            await asyncio.wait_for(sibling, 2)
            self.assertEqual(effects, ["worker finished"])
        finally:
            release.set()
            await asyncio.gather(sibling, return_exceptions=True)

    async def test_taskgroup_waits_for_cancellation_cleanup(self):
        started = asyncio.Event()
        cleaning = asyncio.Event()
        release = asyncio.Event()
        effects = []
        async def worker():
            started.set()
            try:
                await asyncio.Future()
            finally:
                cleaning.set()
                await release.wait()
                effects.append("cleanup finished")
        async def fail():
            await started.wait()
            raise ValueError("synthetic")
        async def run():
            async with asyncio.TaskGroup() as group:
                group.create_task(worker())
                group.create_task(fail())
        outer = asyncio.create_task(run())
        try:
            await asyncio.wait_for(cleaning.wait(), 2)
            self.assertFalse(outer.done())
            self.assertEqual(effects, [])
            release.set()
            with self.assertRaises(ExceptionGroup) as result:
                await asyncio.wait_for(outer, 2)
            self.assertIsInstance(result.exception.exceptions[0], ValueError)
            self.assertEqual(effects, ["cleanup finished"])
        finally:
            release.set()
            await asyncio.gather(outer, return_exceptions=True)

if __name__ == "__main__":
    unittest.main(verbosity=2)

```

### C#-Gegenprobe: Wartende Tasks und fachlicher Abschluss

**Eigene Versuche vom 24.12.2026:** .NET SDK 10.0.404, Linux, keine zusätzlichen NuGet-Pakete. Zwei Läufe mit jeweils **4/4 bestandenen Szenarien** nach Release-Build (0 Warnungen, 0 Fehler). Die Gates sind `TaskCompletionSource` mit asynchronen Continuations; die Timeouts sind nur Hängeschutz, keine Laufzeitmessungen.

| Fall | Beobachtung |
| --- | --- |
| Bounded Channel (Wait, Kapazität 2) mit A/B, Writer geschlossen | A und B entnommen; Reader.Completion erfolgreich, aber Worker und synthetischer Effekt noch nicht abgeschlossen. Neue Aufnahme C abgelehnt. |
| Task.WhenAll mit bereits fehlgeschlagenem Task und angehaltenem Geschwistertask | Gruppe bleibt offen, CancellationToken nicht ausgelöst. Nach Freigabe beendet das Geschwister seine Wirkung erfolgreich; die Gruppe liefert dennoch den Fehler. |
| SemaphoreSlim(1,1) mit belegtem Permit und 32 WaitAsync-Aufrufen | Alle 32 warten. Nach Cancellation aller Wartenden und korrekter Freigabe wieder genau ein Permit verfügbar. |
| SemaphoreSlim(1,1), Freigabe durch Aufrufer ohne Erwerb | Zwei logische Besitzer sind gleichzeitig aktiv. Erst die spätere überzählige Freigabe wirft SemaphoreFullException. Bewusster API-Fehlgebrauch, keine Sicherheitslücke. |

Die Unterschiede zwischen den Python- und C#-APIs sind wichtig: `Task.WhenAll` wartet auf die übrigen Tasks, fordert aber im Gegensatz zu `asyncio.TaskGroup` bei einem Fehler nicht selbst ihren Abbruch an. Ein geschlossenes Channel-Write-Ende und eine erfolgreiche Reader-Completion belegen keine Fachquittung. Ein Host braucht getrennte Grenzen für Zulassung, tatsächlich aktive Vorgänge und bestätigte fachliche Ergebnisse; bei einem Modellserver zusätzlich einen Nachweis, wann die Arbeit am Ziel beendet ist.

**Ausführen:** Die vollständigen, eigenständig ausführbaren Dateien liegen in [Probe.csproj](../../beispiele/agentenparallelitaet/dotnet/Probe.csproj) und [Program.cs](../../beispiele/agentenparallelitaet/dotnet/Program.cs). Im Verzeichnis `beispiele/agentenparallelitaet/dotnet`:

```bash
dotnet restore Probe.csproj
dotnet build Probe.csproj -c Release --no-restore
dotnet run --project Probe.csproj -c Release --no-build --no-restore
```

Der [README](../../beispiele/agentenparallelitaet/dotnet/README.md) nennt die erwartete Ausgabe und den Umfang. Als zusätzliche Primärquelle: [SemaphoreSlim.WaitAsync, Runtime 10.0.0](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Private.CoreLib/src/System/Threading/SemaphoreSlim.cs#L657-L714) und [Release](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Private.CoreLib/src/System/Threading/SemaphoreSlim.cs#L842-L913). Channel- und Task-Quellen siehe oben. Kein externer Dienst, kein tatsächlicher Modellaufruf, kein dauerhafter Publikations- oder Durchsatznachweis. Dieser damalige Versuch enthält keine Modellmessung. Der später ausgeführte begrenzte Realmodellvergleich zu [#99](https://github.com/MaikHo/AI-KnowledgeBase/issues/99) folgt unten.

### C#-Gegenprobe zum Weiterführen (Entwurf, nicht ausgeführt)

Historischer Verweis auf den früheren Entwurf. Die beschriebene Gegenprobe wurde am 24.12.2026 ausgeführt; die aktuellen Ergebnisse und der vollständige Quellcode stehen im unmittelbar vorangehenden Abschnitt.


## Reale Modellprobe: dieselbe Qualitätsgrenze, unterschiedliche Wartezeit

**Eigener begrenzter Versuch vom 26.12.2026:** Auf einem isolierten Linux-x64-Rechner (9 logische CPUs, 9,7 GiB RAM, kein Swap, 100 % CPU) lief Ollama **0.40.25** mit Qwen2.5 14B Instruct `Q3_K_M`, Modell-ID `4d8dbee0507f…`, 7.339.204.448 Byte Gewichte. Zwei tatsächlich bestätigte Runner-Slots mit jeweils 1024 Tokens Kontext, vier Threads, Temperatur 0, Seed 42 und maximal 64 Ausgabetokens pro Aufruf. Der Server und der Runner waren an Loopback gebunden, Cloud deaktiviert, Runner mit `--offline`; keine nachgewiesene OS-weite Netzsperre. Keine echten Projekt- oder Nutzerdaten. Der [Release](https://github.com/ollama/ollama/releases/tag/v0.40.25), die [Modellvariante](https://ollama.com/library/qwen2.5:14b-instruct-q3_K_M) und der [API-Vertrag](https://docs.ollama.com/api/chat) sind Primärquellen; das tatsächliche Modellgewicht und Archiv wurden per SHA-256 geprüft. Gewichte mit Apache-2.0-Lizenzlayer, Beispielcode und synthetische Fixtures unter der Repo-Lizenz.

**Prüfdesign:** Zwei synthetische Register enthalten je zwei eindeutige Kennungen und Zuordnungen. Der Host akzeptiert eine Antwort nur, wenn der tatsächliche Stream mit `done=true`, `done_reason=stop` abschließt, das JSON keine doppelten Schlüssel enthält und das Ergebnis exakt dem erwarteten Ein-Feld-Objekt entspricht. Zeit bis zur Qualitätsgrenze endet erst, wenn beide Arbeitsantworten geprüft und gültig vorliegen. Bei unabhängigen Aufgaben darf die parallele Variante beide Anfragen gleichzeitig absenden, der serielle Host startet B erst nach A. Im abhängigen Fall wird B **in beiden Varianten** erst nach gültigem A aus dessen tatsächlicher Antwort gebildet. Eine künstliche parallele Ausführung des abhängigen B würde den Auftrag verändern. Der separate Kurzchat wird jeweils etwa 250 ms nach Versuchsbeginn eingereicht. Der Server hat durchgehend zwei Slots; nur die Zulassung der Arbeitsanfragen ändert sich. Ein Warm-up ist separat, die Reihenfolge der Varianten wurde beim zweiten Register umgekehrt. Der Cache wurde nicht geleert.

| Register / Modus | Arbeitsablauf | Zeit bis fachlich abgenommen (s) | Gesamtlauf inkl. Kurzchat (s) | Kurzchat: erstes nichtleeres Fragment (s ab seiner Anfrage) | Modell-Input / Output inkl. Chat | Abrufe / Retries |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 1 unabhängig | Seriell | 9,535 | 9,535 | 3,819 | 267 / 32 | 3 / 0 |
| 1 unabhängig | Parallel 2 | 6,469 | 7,514 | 6,217 | 267 / 32 | 3 / 0 |
| 2 unabhängig | Seriell | 5,961 | 5,961 | 0,576 | 263 / 30 | 3 / 0 |
| 2 unabhängig | Parallel 2 | 8,402 | 9,844 | 8,354 | 263 / 30 | 3 / 0 |
| 1 abhängig | Seriell | 6,426 | 6,426 | 0,590 | 276 / 31 | 3 / 0 |
| 1 abhängig | Parallel-Limit 2, B wartet | 5,803 | 5,803 | 0,865 | 276 / 31 | 3 / 0 |
| 2 abhängig | Seriell | 6,575 | 6,575 | 1,092 | 271 / 30 | 3 / 0 |
| 2 abhängig | Parallel-Limit 2, B wartet | 6,943 | 6,943 | 0,594 | 271 / 30 | 3 / 0 |

**Ergebnis:** 8/8 Versuche, 24/24 geprüfte Modellantworten, Warm-up zusätzlich gültig. Im ersten unabhängigen Paar war die Arbeit parallel schneller (6,469 statt 9,535 s), im zweiten langsamer (8,402 statt 5,961 s). Der gleichzeitig eingereichte Kurzchat wartete in **beiden** unabhängigen Parallelvarianten länger auf sein erstes Antwortfragment (6,217 statt 3,819 s; 8,354 statt 0,576 s). Für abhängige Schritte wurde B nicht vorgezogen; Zeitabweichungen zwischen den beiden ansonsten gleichen Abläufen sind keine nachgewiesene parallele Beschleunigung. Die vom Server gemeldeten `prompt_eval_count`/`eval_count` waren innerhalb jeder Paarung gleich; der Kurzchat trug jeweils 49/7 Tokens bei, die pro Anfrage getrennten Werte stehen in der Messdatei. Pro Versuch drei Modellabrufe, davon zwei Arbeitsschritte und ein Kurzchat, keine Retrieval-/Werkzeugaufrufe und keine Retries. Die serverseitigen Tokenzähler sind keine Abrechnung und keine Messung der tatsächlichen Cache-Arbeit. Das erste Textfragment kann bereits JSON-Syntax sein, noch keine fachlich fertige Antwort; es wurde am HTTP-Client gemessen, nicht in der UI. Die vollständige Chat-Latenz steht separat in den Rohdaten.

**Einordnung:** Ein gleiches Tokenbudget und eine gleiche Qualitätsgrenze garantieren weder Geschwindigkeitsgewinn noch kurze Chat-Wartezeit. Die zwei Paarungen demonstrieren einen konkreten möglichen Zielkonflikt, keine statistisch belastbare Beschleunigung oder Kapazitätsgrenze. Ein Produktionsvergleich sollte dieselben Aufgaben über mehr Wiederholungen und kontrollierte Cache-Zustände testen, kurze interaktive Anfragen separat zulassen und die tatsächlich erreichte Qualität, Fehlversuche, Retrieval und Tokens aufzeichnen. Auf getrennte Slots oder priorisierte Zulassung kann man sich erst verlassen, wenn der eigene Server dies messbar einhält. Abhängige Schritte bleiben auf dem kritischen Pfad. Keine Übertragung auf GPU, 64k, ein anderes Modell oder eine Belegschaft; keine Kostenmessung und kein allgemeiner Coding-Agent-Qualitätsnachweis.

**Wiederholen und prüfen:** [Anleitung und Voraussetzungen](../../beispiele/agentenparallelitaet/ollama-lab/README.md), [ausgeführte Python-Probe](../../beispiele/agentenparallelitaet/ollama-lab/probe.py), [vollständige synthetische Messdaten](../../beispiele/agentenparallelitaet/ollama-lab/report-2026-12-26.json), [Offline-Prüfer](../../beispiele/agentenparallelitaet/ollama-lab/verify_report.py). Die Offline-Prüfung kontrolliert die gespeicherten acht Versuche, alle 24 Antworten, Summen, Zeitgrenze und Abhängigkeitsreihenfolge, führt aber selbst kein Modell aus. Dieselbe Host-Grenze lässt sich in C# mit `HttpClient` (Streaming), einer begrenzten Zahl zugelassener Tasks und einem getrennten Ergebnisprüfer umsetzen; hierfür wurde in dieser Messung kein zusätzlicher C#-Modellclient ausgeführt. Die bisherigen .NET-Semaphor-/Abschluss-Gegenproben bleiben getrennt.
