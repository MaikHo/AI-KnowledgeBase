---
title: "Timeout ist kein Worker-Stopp: C# und asyncio im Vergleich"
kind: guide
updated: 2027-01-02
tags: [dotnet, python, timeout, cancellation, agent-host]
---

# Timeout ist kein Worker-Stopp: C# und asyncio im Vergleich

Ein Agent Host kann aufhören, auf eine Antwort zu warten, während der dazu gestartete Worker weiterläuft. Dann darf er weder den belegten Ausführungsslot als frei behandeln noch aus dem Timeout schließen, dass eine externe Aktion nicht stattgefunden hat.

## Direkt ausprobieren: Ist der Worker wirklich fertig?

Mit Git und Python 3.12. Kein Modellserver, keine zusätzlichen Python-Pakete:

```sh
git clone https://github.com/MaikHo/AI-KnowledgeBase.git
cd AI-KnowledgeBase/beispiele/timeout-worker-lebenszyklus
python3 probe.py
```

- **`deadline`:** Der Aufrufer wartet nicht mehr. Der Worker läuft zu diesem Zeitpunkt noch und verändert nach Freigabe den Testzähler.
- **`waiter_cancel`:** Auch der Abbruch des Wartenden ändert nichts daran, dass der Worker hier weiterläuft.
- **`owner_cancel`:** Der Worker selbst erhält die Cancellation. Der Test wartet auf sein Ende; der Zähler bleibt bei null.

**Gegenprobe:** Ändere in einer Kopie von `probe.py` nur im Block `if mode == "deadline":` die Zeile `await asyncio.shield(worker)` zu `await worker`. Jetzt erreicht der Abbruch durch die Wartefrist in diesem Aufbau auch den Worker. Die Prüfung `assert not worker.done() and effects == 0` schlägt deshalb wie erwartet fehl. Das ist der Nachweis, dass die beiden Varianten unterschiedlich wirken, kein Fehler der Originaldatei. Ohne `python -O` ausführen, damit die Prüfungen aktiv bleiben.

[Dieselben drei Fälle mit C# vergleichen](../../beispiele/timeout-worker-lebenszyklus/README.md). Für den eigenen Agenten ist die praktische Frage: **Wer darf den Lauf beenden und ab wann ist sein Platz wirklich wieder frei?** Ein Timeout allein beantwortet beides nicht.

## Drei getrennte Signale

| Fall | C# | Python asyncio | Beobachtung |
| --- | --- | --- | --- |
| Wartefrist läuft ab | `Task.WaitAsync(TimeSpan.Zero)` am noch laufenden Worker | abgelaufenes `asyncio.timeout_at` mit `asyncio.shield(worker)` | Wartender bekommt Timeout; Worker ist noch offen und erzielt nach Freigabe den synthetischen Effekt. |
| Wartender bricht ab | separater CancellationToken für `WaitAsync` | separate wartende Task abbrechen, Worker mit `shield` schützen | Abbruch beim Wartenden, kein Abbruch beim Worker. |
| Worker-Owner bricht kooperativ ab | Owner-Token wird innerhalb des Workers beobachtet | `worker.cancel()` und Ende abwarten | Worker hat seine Aufräumphase erreicht; im Prüffall kein Effekt. |

**Wichtig:** Das ist kein Vergleich aller Timeout-APIs. [`Task.WaitAsync`](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task.waitasync?view=net-10.0) liefert die Warteaufgabe; sein Token wird nicht automatisch in die laufende Arbeit injiziert. Python [`asyncio.wait_for`](https://docs.python.org/3.12/library/asyncio-task.html#asyncio.wait_for) unterscheidet sich ohne `shield`: Es beantragt beim Timeout die Cancellation des Awaitables und wartet auf die Cancellation. [`shield`](https://docs.python.org/3.12/library/asyncio-task.html#shielding-from-cancellation) schützt vor der Cancellation des wartenden Aufrufers, nicht vor einem direkten Abbruch des Workers. Auch der direkte Abbruch bleibt kooperativ.

## C#: CancelAsync ist nicht das Ende der Worker-Task

`CancellationTokenSource.CancelAsync()` markiert das Token als abgebrochen. Die erste Anforderung kann eine Task liefern, die auf die Ausführung der registrierten Cancellation-Callbacks wartet. Sie wartet **nicht** automatisch auf beliebige Worker-Tasks, die das Token nur beobachten. Im gepinnten .NET-10.0.15-Quellstand kann ein weiterer Aufruf auf derselben Quelle bereits abgeschlossen zurückkommen, während die Verarbeitung der ersten Anforderung noch läuft. Den Slot daher an der separat gespeicherten **Worker-Task** oder am bestätigten Ende des externen Runs freigeben, nicht an `CancelAsync()` allein. [Microsoft-API](https://learn.microsoft.com/de-de/dotnet/api/system.threading.cancellationtokensource.cancelasync?view=net-10.0) · [.NET 10.0.15, CancellationTokenSource.cs](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/System.Private.CoreLib/src/System/Threading/CancellationTokenSource.cs#L305-L354). Quellenprüfung am 10.12.2026; das ursprüngliche gemeinsame Timeout-Labor testet diese API nicht separat. Die nachfolgende .NET-spezifische Probe holt das nach.

## Praxisprobe: Wiederholtes CancelAsync ist keine Abschlussquittung

Die [Runtime-Implementierung v10.0.15](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/System.Private.CoreLib/src/System/Threading/CancellationTokenSource.cs#L305-L354) setzt beim ersten `CancelAsync()` synchron IsCancellationRequested. Sind registrierte Callbacks vorhanden, übernimmt ein Task deren Ausführung und sammelt Callback-Ausnahmen. Ist Cancellation bereits beantragt, liefert der nächste Aufruf dagegen direkt einen abgeschlossenen Task; er wartet nicht auf die erste Ausführung. Auch [Register nach Cancellation](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/System.Private.CoreLib/src/System/Threading/CancellationTokenSource.cs#L583-L689) kann den Callback unmittelbar im registrierenden Thread ausführen. Das ist relevant für Reentranz: Ein Codeabschnitt, der erst einen Callback registriert und dann seinen Zustand vorbereitet, darf nicht davon ausgehen, dass der Callback später läuft.

**Tatsächliche .NET-Probe (01.01.2027):** SDK 10.0.404, Runtime 10.0.15, Linux x64. Ein registrierter Callback wird an einem expliziten Gate aufgehalten; eine separat laufende Worker-Task beobachtet das Token erst nach Freigabe ihres eigenen Gates. Drei Profile mit sechs protokollierten Zuständen, keine künstliche Wartezeitmessung.

| Beobachtung | Tatsächliches Ergebnis |
| --- | --- |
| Erster CancelAsync, Callback bereits eingetreten | Token bereits abgebrochen, erster Task und Worker noch offen |
| Zweiter CancelAsync während des blockierten Callbacks | erfolgreich abgeschlossen, erster Task und Worker noch offen |
| Register nach bereits gesetztem Abbruchflag | Callback läuft auf dem registrierenden Thread vor Rückkehr; erster Task noch offen |
| Callback-Gate freigegeben | erster Task erfolgreich, Worker weiterhin offen |
| Worker-Gate freigegeben | Worker sieht beantragten Abbruch und endet |
| Separater werfender Callback | erster Task faulted mit AggregateException, anderer Callback lief, zweiter CancelAsync erfolgreich |
| Separater Lauf ohne registrierte Callbacks | erster CancelAsync bereits erfolgreich, Worker weiterhin offen |

[Prüfcode, Startbefehle und erwartete Ausgabe](../../beispiele/cancelasync-worker-gate/README.md). Zwei unabhängige Release-Läufe bytegleich, SHA-256 `9187f33563abe2ad8151cc735abbfe4f78e282191caae849b1c5ac950b8072f1`; Locked Restore, Build ohne Warnungen/Fehler. Zehn-Sekunden-Watchdog lediglich für Testfehler, keine Zeitmessung. Kein tatsächlicher Prozess-Kill, keine Provider-/GPU-Freigabe, keine Aussage über beliebige konkurrierende Register-/Dispose-Interleavings oder externe Fachwirkungen. Python hat keine gleichwertige CancellationTokenSource-API; der separate asyncio-Vergleich oben bleibt unverändert.

**Host-Entscheidung:** Bei einer Abbruchanforderung den laufenden Worker samt eigenem Zustands-/Beleg-Vertrag registriert lassen. Wenn der erste CancelAsync-Task für Callback-Fehler relevant ist, bewahre genau diesen Task auf und beobachte seinen Abschluss; der zweite Aufruf bestätigt ihn nicht. Den Ausführungsslot erst am tatsächlichen lokalen Task-Ende beziehungsweise am bestätigten externen Run-Ende freigeben und eine mögliche fachliche Wirkung separat abgleichen. Das [Handbuch 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) trennt externen Status und Checkpoint bereits konsistent davon; kein Handbuchänderungsbedarf.

## Was tatsächlich ausgeführt wurde

[Reproduzierbares Labor](../../beispiele/timeout-worker-lebenszyklus/README.md): Linux x64, .NET SDK 10.0.404 / Runtime 10.0.15 und Python 3.12.16; je **3/3 Prüfungen in jeweils drei Durchläufen**, alle sechs Konsolenausgaben bytegleich, C# Release-Build ohne Fehler oder Warnungen. Ereignisse und offene Gates setzen die Reihenfolge; die Timeout-Fälle nutzen eine sofort ablaufende Frist statt modellierter Netzlatenz. Der Marker ist ein Zähler im selben Prozess. Keine Messung realer IO, kein Prozess-Kill, keine GPU- oder Providerfreigabe nachgewiesen.

## Entwurfsfolge für Agent Hosts

1. **Warten, Ausführung und Wirkung getrennt erfassen.** Ein UI-Timeout kann zu einem weiter laufenden Versuch oder einem Abgleich führen. Er ist keine Abnahme und kein Beweis, dass eine Aktion nicht stattgefunden hat.
2. **Slots am tatsächlichen Owner-Ende freigeben.** Bei einem Modellserver gegebenenfalls erst dessen bestätigtes Run-Ende oder den definierten Abbruchvertrag auswerten. Kein zweiter Versuch allein deshalb, weil die erste Wartefrist abgelaufen ist.
3. **Späte Ergebnisse prüfen.** Ein alter Versuch darf einen neueren Workspace-Zustand nicht überschreiben. Für irreversible Fachwirkungen den Zielzustand oder einen belastbaren Idempotenzvertrag prüfen, nicht still erneut senden.

Das ergänzt die [Publikationsgrenze bei verspäteten UI-Ergebnissen](dispatcher-abbruch-und-veraltete-ergebnisse.md) und die [Wiederanlaufprobe für externe Effekte](../agentic/workflow-checkpoints.md). Als Grundlagenvergleich: [Technisches Handbuch, Kapitel 7.6 Checkpoints](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md).

## Quellen

- Microsoft: [Task.WaitAsync](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task.waitasync?view=net-10.0).
- Python 3.12: [Timeouts](https://docs.python.org/3.12/library/asyncio-task.html#timeouts), [Shielding](https://docs.python.org/3.12/library/asyncio-task.html#shielding-from-cancellation) und [Task Cancellation](https://docs.python.org/3.12/library/asyncio-task.html#task-cancellation).

## Praxisprobe: SQLite Interrupt gehört zur Verbindung

Für einen Agent Host mit einem lokalen SQLite-Task-Store ist ein Abbruch der wartenden Task nicht dasselbe wie ein Abbruch der SQL-Anweisung. Selbst der native `sqlite3_interrupt` hat einen anderen Geltungsbereich als die Task-ID: Er markiert die **Verbindung**, nicht ausschließlich ein Statement. Die [SQLite-API](https://www.sqlite.org/c3ref/interrupt.html) beschreibt auch, dass zwischen dem Signal und dem Ende der aktiven Statements neu gestartete Statements auf derselben Verbindung betroffen sein können. Ist ein Vorgang fast abgeschlossen, kann er noch erfolgreich enden. Bei einem Schreibstatement in einer expliziten Transaktion kann der Abbruch die gesamte Transaktion zurückrollen.

**Gepinnte Quellprüfung:** SQLite [3.53.3 main.c](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/src/main.c#L1908-L1921) und [3.55.0 main.c](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/src/main.c#L1933-L1946) setzen ein Flag am Datenbankhandle. In [3.53.3 vdbeapi.c](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/src/vdbeapi.c#L800-L806) und [3.55.0 vdbeapi.c](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/src/vdbeapi.c#L871-L877) erfolgt das Zurücksetzen beim Start ohne andere aktive Statements. Auch die Fehlerbehandlung unterscheidet den Transaktionszustand von einem Statement-Fehler ([3.53.3 vdbeaux.c](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/src/vdbeaux.c#L3321-L3395), [3.55.0 vdbeaux.c](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/src/vdbeaux.c#L3381-L3455)). Der versionsgebundene .NET-Provider `Microsoft.Data.Sqlite` 10.0.15 implementiert [SqliteCommand.Cancel()](https://github.com/dotnet/efcore/blob/v10.0.15/src/Microsoft.Data.Sqlite.Core/SqliteCommand.cs#L457-L462) dagegen als leere Methode; nicht mit dem C-API-Interrupt verwechseln.

**Eigener tatsächlicher Prüflauf 02.01.2027:** Python 3.12.16/SQLite 3.55.0 und .NET 10.0.15/Microsoft.Data.Sqlite 10.0.15/SQLitePCLRaw 2.1.13/SQLite 3.53.3 unter Linux x64. Zwei private In-Memory-Verbindungen, ohne Pooling. Die gemeinsame rekursive Abfrage liefert 1 bis 100. Beim DML-Fall löst eine benutzerdefinierte SQL-Funktion beim zweiten Aufruf das native Interrupt-Signal auf einem separaten Thread aus. Die Verbindung bleibt offen, der einzige fremde Zugriff ist das Abbruchsignal. Keine Schlafzeiten als Ablaufsteuerung.

| Kontrollfall | Tatsächlicher Befund in Python und C# |
| --- | --- |
| Interrupt ohne aktive Anweisung | Nächste Abfrage erfolgreich (100). |
| Offener Cursor A nach Zeile 1: Verbindung unterbrechen, danach B starten | B und A bei weiterer Ausführung Fehlercode 9 (`SQLITE_INTERRUPT`); andere Verbindung liefert 42. Nach Abschluss von A ist neue Abfrage 42 wieder möglich. |
| Explizite Transaktion: INSERT 7, anschließend SELECT unterbrechen | Fehlercode 9; Transaktion bleibt in diesem Profil aktiv. Nach explizitem COMMIT ist 7 vorhanden. |
| Explizite Transaktion: INSERT 8, danach INSERT aus rekursiver Abfrage unterbrechen | Fehlercode 9; zwei Funktionsaufrufe, native Transaktion beendet. 8 und der unterbrochene INSERT fehlen, bereits bestätigte 7 bleibt. |
| Nur C#-Provider-Kontrolle: SqliteCommand.Cancel() bei aktivem Leser | Kein nativer Interrupt; nächste Zeile 2 wird tatsächlich gelesen. |

Die vier gemeinsamen Standardausgaben wurden je Sprache dreimal byteidentisch ausgeführt (SHA-256 `e5d9dad25e21f34b6a170e87b1e4d2be33bab0fc4f4e5748d71b8f5db047b43f`); zusätzlich dreimal dieselbe Provider-Kontrolle. [Vollständiges reproduzierbares Labor mit Lockfile](../../beispiele/sqlite-interrupt-scope/README.md). Python liest `in_transaction`, C# direkt `sqlite3_get_autocommit`; laut [SQLite-API](https://www.sqlite.org/c3ref/get_autocommit.html) muss der tatsächliche Transaktionszustand nach dem Fehler ermittelt werden. Die Probe behauptet nicht, jeder unterbrochene SELECT lasse jede Transaktion bestehen; sie behauptet keine sofortige Beendigung, keine produktive Dateidatenbank-, Pooling-, konkurrierende SQL-, Crash- oder Modellprüfung.

**Konsequenz für den Host:** Verbindungen für unterbrechbare Aufträge eindeutig zuordnen. Das Signal darf weder auf einen bereits zurückgegebenen/geschlossenen Handle noch auf eine inzwischen einem anderen Auftrag gehörende Verbindung treffen. Warte auf das Ende der eigenen SQL-Anweisungen und schließe Leser/Statements, prüfe Transaktionsstatus und den fachlichen Datenzustand, bevor ein Slot freigegeben oder ein Retry geplant wird. Konditioniere die Abschlussquittung an die bestätigte Commit-Wirkung, nicht allein an den Abbruchcode. Das passt zum [Handbuch 7.6, transaktionale Zustandsübergänge](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) und erweitert dessen Beispiel um eine lokale Persistenzgrenze; kein Widerspruch und keine Handbuchänderung.

## Python: Eine abgelaufene Wartefrist über `asyncio.wait` erkennen

**Quellenprüfung vom 14.12.2026:** [`asyncio.wait` in Python 3.12](https://docs.python.org/3.12/library/asyncio-task.html#asyncio.wait) liefert zwei Mengen: `done` und `pending`. Beim Ablauf von `timeout` gibt es keine `TimeoutError`-Ausnahme und die wartenden Arbeiten werden nicht abgebrochen. Zum Aufruf `asyncio.wait({worker}, timeout=…)` eine bereits angelegte Task übergeben, keine nackte Coroutine. Die [Implementierung in CPython 3.12.12](https://github.com/python/cpython/blob/v3.12.12/Lib/asyncio/tasks.py#L435-L463) prüft diese Eingabe; [die Wartefunktion](https://github.com/python/cpython/blob/v3.12.12/Lib/asyncio/tasks.py#L522-L565) teilt danach die Tasks anhand ihres Zustands auf.

**Folge für den Host:** Ein Worker in `pending` bleibt unter Beobachtung. Auch `done` ist noch kein Erfolg: erst das Ergebnis, einen Fehler oder eine Cancellation auswerten. Als getrennte Gegenprobe einen Worker an einem Event blockieren und beim ersten kurzen Wait in `pending` erwarten; nach Freigabe den Ergebniswert lesen. Zweiter Fall: absichtlicher Workerfehler, der in `done` erscheint, aber als Fehler verbucht wird. Diese Ergänzung ist eine Quellenprüfung, kein zusätzlicher Lauf des obigen Labors.

## Python: Ein abgebrochenes Await stoppt keine laufende Thread-Funktion

**Quellenprüfung CPython 3.12.12, 14.12.2026:** [`asyncio.to_thread`](https://github.com/python/cpython/blob/v3.12.12/Lib/asyncio/threads.py#L12-L25) reicht die Funktion an `run_in_executor(None, …)` weiter. Der [Eventloop](https://github.com/python/cpython/blob/v3.12.12/Lib/asyncio/base_events.py#L852-L868) legt die Arbeit im Standard-Threadpool ab und verpackt deren Future. Laut [`concurrent.futures.Future.cancel`](https://docs.python.org/3.12/library/concurrent.futures.html#concurrent.futures.Future.cancel) lässt sich eine bereits laufende Funktion darüber nicht abbrechen. Wenn der wartende Teil einer Anwendung abbricht, kann die Funktion im Standard-Threadpool weiterlaufen und einen Effekt auslösen.

**Ausgeführte Folgeprobe (CPython 3.13.5, Linux, 23.12.2026):** Der Test nutzt einen `BoundedSemaphore(1)`, zwei lokale Thread-Funktionen und Events als feste Synchronisationspunkte. Das Semaphor wird nur im tatsächlich erworbenen asynchronen Abschnitt freigegeben. Trotzdem entsteht im ersten Fall ein fachlich falsches Signal.

| Fall | Beobachtet |
| --- | --- |
| A läuft in `asyncio.to_thread`; die wartende Coroutine wird abgebrochen | A läuft weiter, während das `async with` bereits verlassen wird. B erhält den freigegebenen Slot und seine Thread-Funktion beginnt, bevor A das Ende signalisiert. |
| A wird als separate Task gehalten; der Owner schützt die Warteverbindung mit `shield` und wartet nach einer einzelnen Cancellation auf diese Task | B wartet weiterhin auf den Slot. Erst nach Freigabe und Rückkehr von A erhält B den Slot. |

Beide Fälle wurden mit [dem vollständigen Testskript](../../beispiele/timeout-worker-lebenszyklus/thread_slot_probe.py) zweimal ausgeführt (je 2/2). Aus dem Projektordner: `python3.13 beispiele/timeout-worker-lebenszyklus/thread_slot_probe.py`. Keine zusätzlichen Pakete, keine IO- oder Modellserveranforderung. Die Fristen im Test sind nur Schutz vor Hängenbleiben; die Reihenfolge entsteht durch Events.

Das ist kein Fehler von `BoundedSemaphore`: Es zählt den asynchronen Besitzer, nicht die tatsächliche Lebensdauer des fremden Thread-Aufrufs. Die zweite Probe deckt **eine** Cancellation ab. Sie ist kein allgemeiner Produktionsvertrag für wiederholtes Cancel, Worker-Absturz, hängende native IO oder externe Server. Ein Agent Host sollte den tatsächlichen Worker unabhängig vom UI-Wartepfad registrieren; erst bestätigtes Ende oder ein expliziter Abbruchvertrag erlaubt die erneute Vergabe seines Ausführungsslots. Späte Ergebnisse bleiben separat zu prüfen.

**Quellen für die Folgeprobe:** [CPython 3.13.5 to_thread](https://github.com/python/cpython/blob/v3.13.5/Lib/asyncio/threads.py#L12-L25), [run_in_executor](https://github.com/python/cpython/blob/v3.13.5/Lib/asyncio/base_events.py#L887-L901), [Future-Verknüpfung](https://github.com/python/cpython/blob/v3.13.5/Lib/asyncio/futures.py#L362-L389), [Future.cancel](https://github.com/python/cpython/blob/v3.13.5/Lib/concurrent/futures/_base.py#L364-L382). In .NET entspricht die Trennung von Warteaufgabe und Worker-Aufgabe dem oben bereits dargestellten Vertrag: [Task.Run](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Private.CoreLib/src/System/Threading/Tasks/Task.cs#L5525-L5547) reiht die Action in den Threadpool ein; [Task.WaitAsync](https://github.com/dotnet/runtime/blob/60629d14374c56f1cb51819049ad1fa529307f8d/src/libraries/System.Private.CoreLib/src/System/Threading/Tasks/Task.cs#L2792-L2848) begrenzt das Warten. C#-Gegenprobe: eine gestartete Action hinter einem Gate halten, die Warteaufgabe abbrechen, Slot erst nach Abschluss der ursprünglichen Task freigeben. Kein zusätzlicher C#-Lauf. Das konkretisiert die Scheduler-Verantwortung aus [Handbuch Kap. 12.3](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/03_Agent-Orchestrator.md), ohne eine vollständige Host-Abnahme zu behaupten.

### Eine zweite Cancellation kann auch den Cleanup unterbrechen

**Erweiterte Praxisprobe (CPython 3.13.5, 23.12.2026):** Im bisherigen positiven Fall wurde der Owner nur einmal abgebrochen. Was passiert, wenn während des anschließenden `await work` eine zweite Cancellation eintrifft? Der [Quellcode von Task.cancel](https://github.com/python/cpython/blob/v3.13.5/Lib/asyncio/tasks.py#L198-L238) sieht die Weitergabe an die gerade erwartete Future vor. [shield](https://github.com/python/cpython/blob/v3.13.5/Lib/asyncio/tasks.py#L918-L978) schützt die innere Task nur vor dem Abbruch des jeweiligen äußeren Waiters.

| Fall | Beobachtet |
| --- | --- |
| Owner schützt den ersten Await mit shield, fängt den ersten Abbruch ab und wartet im Cleanup ungeschützt auf work; zweiter Abbruch während dieses Await | Der Owner endet mit CancelledError. Ein neues Permit lässt sich erwerben, obwohl die blockierende Thread-Funktion noch nicht beendet ist. |
| Der Host hält eine separate Owner-Task, die das Permit selbst besitzt. Ein Antwort-Waiter wartet zuerst und nach dem ersten Abbruch jeweils mit shield auf den Owner; es folgt der zweite Abbruch. | Der Antwort-Waiter endet; der Owner läuft weiter und ein Konkurrent wartet auf das Permit. Erst nach Rückkehr der Thread-Funktion wird der Konkurrent zugelassen. |

[Das erweiterte Testskript](../../beispiele/timeout-worker-lebenszyklus/thread_slot_probe.py) enthält beide neuen sowie die zwei ursprünglichen Fälle. Aufruf wie oben; **4/4 Tests in drei Durchläufen**. Das Experiment nutzt keine Schlafzeiten zur Ablaufsteuerung, sondern Events; die zweite Cancellation wird erst nach dem Eintritt in den jeweiligen Fehlerpfad angefordert.

**Konsequenz:** Nicht bloß den Cleanup eines HTTP- oder UI-Waiters verlängern. Der Host muss die wirkliche Ausführung und den Slot in einer eigenen, nachverfolgten Aufgabe besitzen; die Antwort wartet darauf, ohne Eigentümer zu werden. Die zweite Variante schützt hier vor zwei Abbrüchen des **Antwort-Waiters**, nicht vor direkter Cancellation des Owners, Prozessende oder einem hängenden Fremdsystem. Dafür braucht ein Produktionshost ein separates Shutdown- und Wiederanlaufkonzept. Kein Modellserver, keine reale Netzwerk-IO und kein zusätzlicher .NET-Lauf wurden ausgeführt.

## Python: Ein Queue-Shutdown bestätigt keine erledigte Arbeit

Bei einer `asyncio.Queue` in Python 3.14 schließt `shutdown()` den Eingang; bereits gepufferte Aufträge können normal abgeholt werden. `shutdown(immediate=True)` leert den Puffer dagegen sofort und zieht die verworfenen Einträge vom internen Zähler ab. Bereits abgeholte, noch nicht quittierte Einträge bleiben im Zähler. `join()` kann also zurückkehren, obwohl gepufferte Aufträge nie ausgeführt wurden. Es bestätigt weder fachlichen Erfolg noch beendet der Shutdown eine Worker-Task. [Python-3.14-Referenz](https://docs.python.org/3.14/library/asyncio-queue.html#asyncio.Queue.shutdown) · [CPython 3.14.0, Implementierung](https://github.com/python/cpython/blob/v3.14.0/Lib/asyncio/queues.py#L253-L281).

**Praxisprobe (CPython 3.14.0 unter Linux, 14.12.2026):** Drei synthetische Fälle bestanden. Der Ablauf nutzte eine lokale Queue, ein separates Ergebnisprotokoll und keine Datenbank.

| Fall | Beobachtet |
| --- | --- |
| A vom Consumer abgeholt, B noch im Puffer, sofortiger Shutdown | B wird verworfen; ein weiterer Abruf liefert `QueueShutDown`. `join()` bleibt offen, bis der Consumer A mit `task_done()` quittiert. |
| Nur B im Puffer, kein Consumer, sofortiger Shutdown | `join()` kehrt zurück, obwohl B keinen Verarbeitungseffekt erzeugt hat. |
| B im Puffer, regulärer Shutdown | Der Consumer konnte B weiterhin abholen und quittieren. Danach kehrte `join()` zurück. |

Für einen Agent Host heißt das: Die fachliche Erledigung eines dauerhaft angenommenen Auftrags separat speichern. Weder der Queue-Zähler noch das Ende des Wartens bestätigen, dass der Auftrag erfolgreich ausgeführt wurde. Die Probe belegt keine Persistenz, Prozesswiederaufnahme oder Produktionsleistung.

## Python: wait_for kann nach dem Timeout einen Wert liefern

`asyncio.wait_for` und .NETs `Task.WaitAsync` haben unterschiedliche Aufgaben. Der .NET-Aufruf begrenzt das Warten, ohne dem Worker automatisch ein Abbruchsignal zu geben. `asyncio.wait_for` fordert beim Timeout ohne `shield` einen Abbruch des Workers an. Fängt dessen Coroutine `CancelledError` ab und liefert stattdessen einen Wert, kann `wait_for` diesen Wert zurückgeben. Eine abgelaufene Frist garantiert also weder die sofortige Rückkehr noch eine `TimeoutError`-Ausnahme. [Python-Referenz](https://docs.python.org/3.12/library/asyncio-task.html#asyncio.wait_for) · [CPython 3.12.16: Quellcode für wait_for](https://github.com/python/cpython/blob/2c2462afc5d978d31f3d073001fc202d269917ff/Lib/asyncio/tasks.py#L472-L520).

**Praxisprobe (CPython 3.12.16, Linux x86_64, 20.12.2026):** Eine bereits gestartete Task wartet an einem Event. Der Aufrufer wartet mit `timeout=0`. Events steuern die Reihenfolge; keine Schlafzeiten und keine Messung der Laufzeit.

| Verhalten des Workers beim Abbruch | Beobachtung |
| --- | --- |
| Gibt `CancelledError` weiter. | Der Aufrufer erhält `TimeoutError`; die Task ist abgebrochen. |
| Fängt `CancelledError` ab, wartet auf eine Freigabe und liefert dann einen Wert. | Bis zur Freigabe sind Worker und Aufrufer noch nicht fertig. Danach erhält der Aufrufer den Wert `finished-after-cancel`, keine Ausnahme. |

**Selbst nachprüfen:** Speichere den folgenden Code als `wait_for_probe.py` und starte `python3 wait_for_probe.py`. Erwartete Ausgabe: `finished-after-cancel`.

```python
import asyncio

async def main():
    entered = asyncio.Event()
    cancellation = asyncio.Event()
    release = asyncio.Event()

    async def work():
        entered.set()
        try:
            await asyncio.Event().wait()
        except asyncio.CancelledError:
            cancellation.set()
            await release.wait()
            return "finished-after-cancel"

    worker = asyncio.create_task(work())
    await entered.wait()
    waiting = asyncio.create_task(asyncio.wait_for(worker, timeout=0))
    await cancellation.wait()
    assert not worker.done() and not waiting.done()
    release.set()
    result = await waiting
    assert result == "finished-after-cancel"
    print(result)

asyncio.run(main())
```

**Für den Agent Host:** Soll die Antwortfrist auch für einen nicht kooperativen Worker gelten, trenne den Wartepfad vom Ausführungspfad, zum Beispiel mit `asyncio.wait` und einer separat verwalteten Worker-Task. Halte den Ausführungsslot bis zum tatsächlichen Ende belegt. Prüfe bei einem späteren Wert, ob der Versuch für den Auftrag noch gültig ist. Dass ein Wert zurückkam, beweist weder, dass er rechtzeitig war, noch, ob ein externer Dienst etwas gespeichert hat. Nur Python wurde in dieser Ergänzung ausgeführt; das .NET-Verhalten ist der bereits oben belegte Vergleich.

## C#: Polly v8 kann nach der Frist ein Ergebnis durchreichen

**Quellenprüfung: Polly 8.6.5.** Anders als `Task.WaitAsync` gibt Polly `AddTimeout` dem Callback ein eigenes Abbruchsignal. Die Pipeline wartet trotzdem auf den Callback. Liefert er nach dem Signal einen Wert statt einer `OperationCanceledException`, kann die Pipeline diesen Wert zurückgeben. Eine `TimeoutRejectedException` erzeugt diese Version erst, wenn das Abbruchsignal der Strategie ausgelöst wurde, der Callback eine `OperationCanceledException` zurückliefert und der ursprüngliche Token nicht abgebrochen ist. [Gepinnter Quellcode](https://github.com/App-vNext/Polly/blob/74bf31fff0e0907034994be4df22424aa71818f1/src/Polly.Core/Timeout/TimeoutResilienceStrategy.cs#L40-L85) · [Polly-Dokumentation](https://www.pollydocs.org/strategies/timeout.html#ignoring-cancellation-token).

**Folge für den Agent Host:** Reiche den von Polly gelieferten Token bis zum eigentlichen IO-Aufruf durch, nicht bloß den äußeren Token. Bei einer festen Antwortfrist den Wartepfad separat begrenzen und den Ausführungsslot erst nach bestätigtem Ende freigeben. Ein regulärer Rückgabewert allein belegt nicht, dass die Frist eingehalten wurde. Der Vergleich mit `asyncio.wait_for` betrifft den oben gezeigten Fall, in dem der Worker den Abbruch abfängt und trotzdem einen Wert liefert. Hier wurde der Polly-Quellcode geprüft, aber keine Polly-Pipeline und kein HTTP- oder Modellserver ausgeführt.

## Praxisprobe: .NET 10 BackgroundService ist noch kein bereiter Worker

**Quellenvergleich vom 29.12.2026:** Im [.NET-9.0.0-Stand](https://github.com/dotnet/runtime/blob/v9.0.0/src/libraries/Microsoft.Extensions.Hosting.Abstractions/src/BackgroundService.cs#L40-L55) ruft die Basisklasse `ExecuteAsync` unmittelbar in `StartAsync` auf. Der synchrone Teil vor dem ersten nicht abgeschlossenen Await kann deshalb den Start aufhalten. Im [.NET-10.0.15-Stand](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/Microsoft.Extensions.Hosting.Abstractions/src/BackgroundService.cs#L40-L49) plant sie die gesamte Ausführung mit `Task.Run` ein, speichert die ExecuteTask und gibt eine bereits abgeschlossene StartTask zurück. Der [Generic Host](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/Microsoft.Extensions.Hosting/src/Internal/Host.cs#L110-L147) erwartet die registrierten Start-/Lifecycle-Aufgaben und meldet anschließend ApplicationStarted. Daraus folgt nicht, dass die in ExecuteAsync eingeplante Arbeit bereits ihren fachlichen Initialisierungspunkt erreicht hat.

Ein Beispiel: Ein Worker soll zunächst Schema, Aufgabenakte und lokale Provider-Konfiguration prüfen. Ein erfolgreicher Host-Start beantwortet nicht automatisch die Frage, ob schon Aufträge angenommen werden dürfen. Definiere die Initialisierungsgrenze: entweder einen tatsächlich erwarteten und abbrechbaren Startschritt oder einen separaten Readiness-Zustand, vor dem keine Arbeit angenommen wird. Nicht jeden Fehler pauschal als Startfehler verbuchen: [der Host beobachtet die gespeicherte BackgroundService-Task separat](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/Microsoft.Extensions.Hosting/src/Internal/Host.cs#L174-L203).

Auch beim Ende ist die Unterscheidung wichtig. [.NET 10.0.15 BackgroundService.StopAsync](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/Microsoft.Extensions.Hosting.Abstractions/src/BackgroundService.cs#L57-L83) signalisiert zuerst Cancellation über `Cancel()` und wartet danach mit `ExecuteTask.WaitAsync(cancellationToken)` und unterdrücktem Wurfergebnis auf Abschluss oder den Abbruch dieser Wartephase. Der Stop-Token beendet weder fremde Arbeit noch einen synchron blockierenden Cancellation-Callback. `Cancel()` führt registrierte Callbacks synchron aus; die spätere Wartefrist ist deshalb **keine harte obere Zeitgrenze für den gesamten Stop-Aufruf**. Das äußerste Shutdown-Budget setzt der [Host separat](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/Microsoft.Extensions.Hosting/src/Internal/Host.cs#L216-L260).

**Ausgeführt:** [vollständiges C#-Labor](../../beispiele/backgroundservice-lebenszyklus/README.md), Linux x64, SDK 10.0.404 / Runtime 10.0.15, Release-Build 0 Warnungen und 0 Fehler. Vier Prüfungen jeweils dreimal erfolgreich:

| Fall | Beobachtung |
| --- | --- |
| Generic Host, synchroner Initialisierungsschritt blockiert vor erstem Await | StartAsync des Hosts beendet, ApplicationStarted gesetzt, Worker noch nicht bereit. Nach Freigabe beendet kooperativer Stop die ExecuteTask. |
| Generic Host, bewusst erwartete Initialisierung in überschriebener StartAsync-Methode | StartTask und ApplicationStarted bleiben offen bis zur Freigabe; danach startet der Host. |
| BackgroundService direkt, StopAsync mit bereits abgebrochenem Wartetoken | StopAsync kehrt erfolgreich zurück und Cancellation wurde beobachtet; ExecuteTask bleibt bis zur getrennten Freigabe offen. |
| BackgroundService direkt mit blockiertem synchronen Cancellation-Callback | Trotz bereits abgebrochenem Wartetoken bleibt StopAsync am Callback hängen. Nach dessen Freigabe kann StopAsync zurückkehren, während die separate ExecuteTask weiter offen ist. |

Die Gates setzen die Reihenfolge; 10-Sekunden-Timeouts verhindern lediglich einen hängenden Labortest. Die beiden letzten Fälle prüfen die Basisklasse direkt, **nicht** den vollständigen Prozess-Shutdown. Der .NET-9-Stand wurde nur gelesen, nicht ausgeführt. Es handelt sich nicht um ein Modellserver-Experiment oder eine Messung harter Shutdown-Latenz.

Für einen Agent Host: Aufnahme neuer Aufgaben von fachlicher Bereitschaft abhängig machen, beim Shutdown neue Aufnahme beenden, Cancellation an die tatsächlichen Owner senden und den Abschluss erst aus bestätigten Worker-/Zielzuständen ableiten. Bleibt ein Run unbestätigt, muss dessen persistenter Zustand eine spätere Reconciliation erlauben. Keine neue Aufgabe allein deshalb freigeben, weil ein Stop-Wait beendet ist. Das konkretisiert den [Orchestrator-Entwurf des Handbuchs, Kapitel 12.3](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/03_Agent-Orchestrator.md), der die Arbeitseinheiten und ihre Leases ohnehin separat verwaltet; es ist keine pauschale Abnahme dieses Kapitels.
