---
title: "Avalonia und asyncio: Abbruch ist kein Schutz vor veralteten Ergebnissen"
kind: guide
updated: 2026-12-24
tags: [avalonia, dotnet, python, asyncio, cancellation, testing]
---

# Avalonia und asyncio: Abbruch ist kein Schutz vor veralteten Ergebnissen

Ein Hintergrundjob für Workspace A liefert sein Ergebnis, nachdem A bereits durch B ersetzt wurde. Selbst wenn die Berechnung korrekt war und ihr Abbruch angefordert wurde, kann ein bereits geplanter UI-Callback noch laufen. **Die fachliche Prüfung gehört unmittelbar vor die Veröffentlichung, nicht nur an den Start des Jobs.**

## Direkt ausprobieren: Workspace B ist offen, A liefert noch

Mit Git und Python 3.12. Kein Fenster, kein Modellserver und keine Zusatzpakete:

```sh
git clone https://github.com/MaikHo/AI-KnowledgeBase.git
cd AI-KnowledgeBase
python3 beispiele/dispatcher-publikationsgrenze/probe.py
```

Der Test plant zwei Ausgaben: `stale` gehört zur alten Generation (Workspace A), `fresh` zur neuen (Workspace B). Er erhöht die Generation, **bevor** die geplanten Ausgaben an die Reihe kommen. Beim Veröffentlichen vergleicht jeder Callback seine Generation mit der aktuellen. Nur `fresh` darf in der Liste der veröffentlichten Ergebnisse landen. Zwei weitere Prüfungen zeigen, dass sich ein vorgemerkter Callback abbrechen lässt, ein bereits gestarteter aber dadurch nicht sofort stoppt.

**Gegenprobe:** Entferne in einer Kopie die Bedingung `if source_epoch == epoch:` in `publish` und rücke `seen.append(value)` um eine Ebene zurück. Jetzt landet auch `stale` in der Liste; `publish-generation-gate` muss fehlschlagen. [Denselben Prüfplan im echten Avalonia-Dispatcher ausführen](../../beispiele/dispatcher-publikationsgrenze/README.md).

**Für deine Oberfläche:** Starte eine Suche in A, halte ihre Antwort zurück, wechsle nach B und lass erst dann A antworten. Prüfe getrennt, dass A weder Treffer noch Fehlertext oder Fortschritt in B überschreibt. Wenn der Worker auch Daten schreibt, brauchst du dafür eine zusätzliche Prüfung am Datenspeicher. Die Übung oben prüft nur die Veröffentlichung im Event Loop.

## Zwei verschiedene Zusagen

| Frage | Vertrag |
| --- | --- |
| Kann die Warteschlange einen noch nicht gestarteten Callback entfernen? | Avalonia [`InvokeAsync` mit CancellationToken](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/src/Avalonia.Base/Threading/Dispatcher.Invoke.cs#L290-L321) erlaubt Abbruch vor dem Start; der [Quellcode](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/src/Avalonia.Base/Threading/Dispatcher.Invoke.cs#L399-L448) bindet die Token-Registrierung an `DispatcherOperation.Abort`. Analog kann Python [einen noch anstehenden `asyncio.Handle` stornieren](https://docs.python.org/3/library/asyncio-eventloop.html#asyncio.Handle.cancel). |
| Stoppt eine Stornierung bereits laufenden Code? | Nein, nicht als Präemption. Ein gestarteter Callback muss selbst kooperieren. Das ist getrennt von der Frage, ob das Ergebnis noch zum aktuellen Workspace, Suchauftrag oder Diktat gehört. |

**Anwendungsmuster:** Epoch bzw. Request-ID beim Start im zuständigen Besitzer erfassen. Im serialisierten UI-Callback unmittelbar vor der Mutation mit der aktuellen Generation vergleichen. Bei Wechsel zuerst die Generation weiterstellen und dann die alte Arbeit bestmöglich abbrechen. Genauso alte Fehler-, Status- und Fortschrittsmeldungen abweisen. Falls die eigentliche Mutation nach einem `await` liegt, am neuen Veröffentlichungspunkt erneut prüfen; keinen gültigen Zustand vor dem `await` als Freigabe mitnehmen. Ein UI-Gate schützt nur die Anzeige, nicht eine bereits ausgeführte Datenbankmutation oder einen externen Effekt.

### Bei async-Callbacks gibt es zwei Wartephasen

**Nachprüfung am 13.12.2026, Avalonia 12.2.1, nur Quellcode:** Die [`Func<Task>`-Überladung](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/src/Avalonia.Base/Threading/Dispatcher.Invoke.cs#L554-L609) hängt die Wartezeit des inneren Tasks an das Ergebnis des Dispatchers an (`Unwrap`); diese Komfortüberladung nimmt keinen CancellationToken an. Die [Tokenregistrierung](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/src/Avalonia.Base/Threading/Dispatcher.Invoke.cs#L399-L448) gehört zur eingeplanten Dispatcher-Operation. Bei einer Callback-Funktion, die einen Task zurückgibt, ist „Callback wurde aufgerufen und hat seinen Task geliefert“ noch nicht „dieser Task ist fertig“. Auch ein an eine passende generische Dispatcher-Überladung übergebener Token steuert nicht automatisch den inneren Vorgang.

**Prüfidee, nicht ausgeführt:** Callback A erreicht ein blockiertes `await`, der Benutzer wechselt zu B, dann läuft A weiter. Der innere Vorgang kann kooperativ denselben Token beachten. Unabhängig davon muss der Veröffentlichungs-Callback die Generation **nach** dem Warten prüfen. Für einfache UI-Mutationen die I/O vorher ausführen und nur die kurze Prüfung und Zuweisung dispatchen.

## Ausgeführte Probe in C# und Python

[Beispiel mit Reproduktion](../../beispiele/dispatcher-publikationsgrenze/README.md): gleicher Prüfplan, aber bewusst **kein** behaupteter Qt-/Avalonia-Port. C# verwendet den wirklichen Avalonia-Dispatcher (`11.3.9`) ohne Desktopfenster, Python den Standard-`asyncio`-Loop. `RunJobs()` bzw. ein nachgeschaltetes Event setzen die Beobachtungsgrenze. Keine zufällige Wartezeit und keine native GUI.

| Fall | Beobachtet |
| --- | --- |
| Abbruch vor Ausführung | Der vorgemerkte Callback schreibt nichts. |
| Abbruch im eigenen laufenden Callback | Nach Anforderung läuft derselbe Callback weiter. |
| Altes und neues Ergebnis schon im UI-Pfad | Nur die aktuelle Generation wird publiziert. Ohne Generationsprüfung schlägt der Test in beiden Varianten gezielt fehl. |

**Nachweise:** Linux x86_64, .NET SDK 10.0.404, Avalonia 11.3.9 und Python 3.12.16; je 3/3, identische erwartete Ausgaben, Release-Build 0 Warnungen/0 Fehler. In beiden negativen Kontrollen traten alte Veröffentlichungen auf und genau das Veröffentlichungsgate wurde rot. In 11.3.9 ist `DispatcherOperation.GetTask()` öffentlich; der erste Entwurf mit `.Task` schlug beim Kompilieren fehl. [11.3.9-Code](https://github.com/AvaloniaUI/Avalonia/blob/4e302560fc9f84de1fe64360e29165574cf2ea65/src/Avalonia.Base/Threading/DispatcherOperation.cs#L236-L256), [11.3.9-Tokenregistrierung](https://github.com/AvaloniaUI/Avalonia/blob/4e302560fc9f84de1fe64360e29165574cf2ea65/src/Avalonia.Base/Threading/Dispatcher.Invoke.cs#L399-L447). Das auch anhand von [Avalonia 12.2.1](https://github.com/AvaloniaUI/Avalonia/releases/tag/12.2.1) gelesene Verhalten wurde **nicht** auf 12.x ausgeführt. [Lizenzdatei](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/licence.md). Kein Nachweis über native Fenster, ReactiveUI-Subscriptions, echte Threadrennen, laufende I/O oder laufende Modellaufträge.

**Nächster Integrationstest:** Zwei unterschiedlich identifizierte Workspaces, erster Worker ignoriert Cancellation und liefert verspätet einen Erfolg und einen Fehler. Prüfung unmittelbar an Datenbindung/Status und, falls der Worker schreibt, zusätzlich am tatsächlichen Store. [Avalonia-Headless-Abnahmen](avalonia-headless.md) und [Handbuch 9.5 zu Tests](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md) ergänzen die Testebenen.

## Gegenprobe: Der richtige Endzustand kann eine falsche Zwischenanzeige verdecken

**Quellen und synthetischer Test am 24.12.2026:** Die [Microsoft-Dokumentation zu Task Cancellation](https://learn.microsoft.com/dotnet/standard/parallel-programming/task-cancellation) trennt die Abbruchanforderung von der Reaktion des Tasks. Endet der Worker regulär, kann sein Status trotz Abbruchanforderung `RanToCompletion` sein. Auch in [Python asyncio](https://docs.python.org/3.12/library/asyncio-task.html#asyncio.Task.cancel) kann eine Coroutine eine Cancellation abfangen und normal enden. Python rät von vollständiger Unterdrückung ab und weist bei absichtlicher Unterdrückung auf `uncancel()` hin; hier dient sie ausschließlich als absichtlich nicht kooperativer Testfall, nicht als Produktionsmuster.

Die [C#-Probe](../../beispiele/dispatcher-publikationsgrenze/zwischenzustand/Program.cs) verwendet eine `ObservableCollection` und beobachtet **jede** Addition. Die [Python-Variante](../../beispiele/dispatcher-publikationsgrenze/zwischenzustand/probe.py) führt ein entsprechendes Publikationsprotokoll. Ein zurückgehaltener alter Worker liefert nach dem Wechsel der Generation und dem Abbruchsignal noch einen Wert. Anschließend ersetzt die neue Ausgabe die gesamte Anzeige. Das Experiment prüft beide Varianten, mit und ohne Generationsvergleich:

| Variante | Endzustand | Beobachtete Veröffentlichungen |
| --- | --- | --- |
| Mit Generationsprüfung | new | new |
| Ohne Generationsprüfung | new | old, new |

**Ausgeführt:** Linux, .NET SDK 10.0.404 und Python 3.12.16 (Standardbibliothek); beide Fälle je zweimal in beiden Sprachen bestanden. Die Variante ohne Gate ist die kontrollierte Gegenprobe: Eine Prüfung allein auf den Endzustand übersieht den Fehler. Die kleine lokale Probe verwendet weder einen Avalonia-Dispatcher noch echte I/O, und sie behauptet keine zeitliche Garantie für parallele Publisher. In einer UI-Integration zusätzlich alle CollectionChanged-/Statusereignisse nach dem Wechsel beobachten, den alten und neuen Rücklauf über getrennte Gates steuern und prüfen, dass der neue Request tatsächlich sein eigenes Ergebnis erhalten hat. Generation und Mutation im selben autoritativen, serialisierten Veröffentlichungsschritt prüfen.

Ausführen im Repo: `dotnet run --project beispiele/dispatcher-publikationsgrenze/zwischenzustand/Probe.csproj -c Release` bzw. `python3 beispiele/dispatcher-publikationsgrenze/zwischenzustand/probe.py`.

**Weiter:** [Timeout ist kein Worker-Stopp](timeout-ist-kein-worker-stopp.md): getrennte Warte- und Ausführungsgrenzen in .NET und asyncio.
