---
title: "Avalonia und asyncio: Abbruch ist kein Schutz vor veralteten Ergebnissen"
kind: guide
updated: 2026-12-09
tags: [avalonia, dotnet, python, asyncio, cancellation, testing]
---

# Avalonia und asyncio: Abbruch ist kein Schutz vor veralteten Ergebnissen

Ein Hintergrundjob für Workspace A liefert sein Ergebnis, nachdem A bereits durch B ersetzt wurde. Selbst wenn die Berechnung korrekt war und ihr Abbruch angefordert wurde, kann ein bereits geplanter UI-Callback noch laufen. **Die fachliche Prüfung gehört unmittelbar vor die Veröffentlichung, nicht nur an den Start des Jobs.**

## Zwei verschiedene Zusagen

| Frage | Vertrag |
| --- | --- |
| Kann die Warteschlange einen noch nicht gestarteten Callback entfernen? | Avalonia [`InvokeAsync` mit CancellationToken](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/src/Avalonia.Base/Threading/Dispatcher.Invoke.cs#L290-L321) erlaubt Abbruch vor dem Start; der [Quellcode](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/src/Avalonia.Base/Threading/Dispatcher.Invoke.cs#L399-L448) bindet die Token-Registrierung an `DispatcherOperation.Abort`. Analog kann Python [einen noch anstehenden `asyncio.Handle` stornieren](https://docs.python.org/3/library/asyncio-eventloop.html#asyncio.Handle.cancel). |
| Stoppt eine Stornierung bereits laufenden Code? | Nein, nicht als Präemption. Ein gestarteter Callback muss selbst kooperieren. Das ist getrennt von der Frage, ob das Ergebnis noch zum aktuellen Workspace, Suchauftrag oder Diktat gehört. |

**Anwendungsmuster:** Epoch bzw. Request-ID beim Start im zuständigen Besitzer erfassen. Im serialisierten UI-Callback unmittelbar vor der Mutation mit der aktuellen Generation vergleichen. Bei Wechsel zuerst die Generation weiterstellen und dann die alte Arbeit bestmöglich abbrechen. Genauso alte Fehler-, Status- und Fortschrittsmeldungen abweisen. Falls die eigentliche Mutation nach einem `await` liegt, am neuen Veröffentlichungspunkt erneut prüfen; keinen gültigen Zustand vor dem `await` als Freigabe mitnehmen. Ein UI-Gate schützt nur die Anzeige, nicht eine bereits ausgeführte Datenbankmutation oder einen externen Effekt.

## Ausgeführte Probe in C# und Python

[Beispiel mit Reproduktion](../../beispiele/dispatcher-publikationsgrenze/README.md): gleicher Prüfplan, aber bewusst **kein** behaupteter Qt-/Avalonia-Port. C# verwendet den wirklichen Avalonia-Dispatcher (`11.3.9`) ohne Desktopfenster, Python den Standard-`asyncio`-Loop. `RunJobs()` bzw. ein nachgeschaltetes Event setzen die Beobachtungsgrenze. Keine zufällige Wartezeit und keine native GUI.

| Fall | Beobachtet |
| --- | --- |
| Abbruch vor Ausführung | Der vorgemerkte Callback schreibt nichts. |
| Abbruch im eigenen laufenden Callback | Nach Anforderung läuft derselbe Callback weiter. |
| Altes und neues Ergebnis schon im UI-Pfad | Nur die aktuelle Generation wird publiziert. Ohne Generationsprüfung schlägt der Test in beiden Varianten gezielt fehl. |

**Nachweise:** Linux x86_64, .NET SDK 10.0.404, Avalonia 11.3.9 und Python 3.12.16; je 3/3, identische erwartete Ausgaben, Release-Build 0 Warnungen/0 Fehler. In beiden negativen Kontrollen traten alte Veröffentlichungen auf und genau das Veröffentlichungsgate wurde rot. In 11.3.9 ist `DispatcherOperation.GetTask()` öffentlich; der erste Entwurf mit `.Task` schlug beim Kompilieren fehl. [11.3.9-Code](https://github.com/AvaloniaUI/Avalonia/blob/4e302560fc9f84de1fe64360e29165574cf2ea65/src/Avalonia.Base/Threading/DispatcherOperation.cs#L236-L256), [11.3.9-Tokenregistrierung](https://github.com/AvaloniaUI/Avalonia/blob/4e302560fc9f84de1fe64360e29165574cf2ea65/src/Avalonia.Base/Threading/Dispatcher.Invoke.cs#L399-L447). Das auch anhand von [Avalonia 12.2.1](https://github.com/AvaloniaUI/Avalonia/releases/tag/12.2.1) gelesene Verhalten wurde **nicht** auf 12.x ausgeführt. [Lizenzdatei](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/licence.md). Kein Nachweis über native Fenster, ReactiveUI-Subscriptions, echte Threadrennen, laufende I/O oder laufende Modellaufträge.

**Nächster Integrationstest:** Zwei unterschiedlich identifizierte Workspaces, erster Worker ignoriert Cancellation und liefert verspätet einen Erfolg und einen Fehler. Prüfung unmittelbar an Datenbindung/Status und, falls der Worker schreibt, zusätzlich am tatsächlichen Store. [Avalonia-Headless-Abnahmen](avalonia-headless.md) und [Handbuch 9.5 zu Tests](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md) ergänzen die Testebenen.

**Weiter:** [Timeout ist kein Worker-Stopp](timeout-ist-kein-worker-stopp.md): getrennte Warte- und Ausführungsgrenzen in .NET und asyncio.
