---
title: "AvaloniaUI: Headless-Tests als Feedback für Coding-Agenten"
kind: guide
updated: 2026-12-25
tags: [avalonia, dotnet, xunit, testing]
---

# AvaloniaUI: Headless-Tests als Feedback für Coding-Agenten

## Fakten

`Avalonia.Headless.XUnit` stellt eine Avalonia-Umgebung ohne sichtbares natives Fenster bereit. `[AvaloniaFact]` richtet den passenden UI-Thread ein. Die offizielle Anleitung zeigt simulierte Texteingabe und eine Assertion auf ein Steuerelement.

## Einordnung

Ein ViewModel-Test prüft etwa, ob die Auswahl das korrekte Objekt liefert. Ein Headless-Test prüft zusätzlich, ob die gebundene Ansicht das Ergebnis anzeigt. Beides ersetzt keinen macOS-Smoke-Test für native Menüs, Fokus, Zwischenablage oder die tatsächliche Darstellung. Für einen Coding-Agenten ist der kurze Headless-Lauf ein wiederholbares Signal, kein visueller Qualitätsnachweis.

## Praxischeck

Drei synthetische Aufgaben mit unterschiedlichen Zuständen verwenden, die zweite auswählen und im Detailbereich auf Titel und Status prüfen. Den Modelldienst durch eine deterministische Implementierung ersetzen; den Test bei ausgeschaltetem LLM-Server starten. Einen absichtlich falschen Binding-Pfad einbauen und sicherstellen, dass der Test rot wird. Pakete zur verwendeten Avalonia-Version passend pinnen und Lizenz der konkreten Abhängigkeiten prüfen.


## Praxisprobe: Getter korrekt, Anzeige trotzdem falsch

**Ausgeführt am 06.12.2026:** identischer synthetischer C#-Testquelltext auf Linux x86_64 mit .NET SDK 10.0.404. Zwei gepinnte Profile: [Avalonia.Headless.XUnit 11.3.9](https://www.nuget.org/packages/Avalonia.Headless.XUnit/11.3.9) mit xUnit 2.9.3 und [Avalonia.Headless.XUnit 12.2.1](https://www.nuget.org/packages/Avalonia.Headless.XUnit/12.2.1) mit xUnit v3 3.2.2. Jeweils passende FluentTheme-Version. Ein sprachneutraler Zustand berechnet „1 Treffer“ bzw. „1 result“; nur der UI-Test liest einen tatsächlich gebundenen `TextBlock.Text` nach DE → EN → DE und Dispatcher-Verarbeitung.

| Versuch | 11.3.9 / xUnit v2 | 12.2.1 / xUnit v3 |
| --- | --- | --- |
| Getter und gebundene Anzeige, mit Benachrichtigung | 2/2 bestanden | 2/2 bestanden |
| Nur `PropertyChanged` für den Anzeigenwert unterdrückt | Getter grün, Anzeige blieb deutsch | Getter grün, Anzeige blieb deutsch |
| Benachrichtigung wieder aktiv | 2/2 bestanden | 2/2 bestanden |

Der erste Versuch, nur die Avalonia-Pakete auf 12.2.1 zu ändern und xUnit v2 beizubehalten, scheiterte beim Build mit **CS0433**: `FactAttribute` war in v2- und v3-Assemblies vorhanden. Das Manifest von 12.2.1 verlangt `xunit.v3.extensibility.core` 3.2.2. Das getestete neue Profil ersetzt v2 durch `xunit.v3` und setzt `OutputType=Exe`; das alte bleibt unverändert. Kein Beleg, dass jede Avalonia-12-Version oder jedes bestehende Testprojekt genau denselben Paketfehler hat. [xUnit-Migrationshinweise](https://xunit.net/docs/getting-started/v3/migration).

**Anwendung:** Den Getter separat testen, aber bei Binding- oder Lokalisierungsfehlern auch die sichtbare Property am Control prüfen. Für die Negativprobe die Benachrichtigung unterdrücken, nicht den erwarteten Text ändern. Das konkretisiert die Negativprobe aus [Handbuch Kap. 9.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md). Kein Modell, keine native GUI, keine visuellen, Fokus- oder Accessibility-Prüfungen; auch kein Migrationsnachweis für eine vollständige Anwendung.

[Fixture und Lockfiles](../../beispiele/avalonia-statusbindung/StatusBindingTests.cs). Die Verzeichnisse `old` und `new` verwenden dieselbe Quelldatei:

~~~sh
cd beispiele/avalonia-statusbindung
dotnet restore old/Probe.csproj --locked-mode
dotnet test old/Probe.csproj -c Release --no-restore
dotnet restore new/Probe.csproj --locked-mode
dotnet test new/Probe.csproj -c Release --no-restore
# Absichtlich rot: genau ein Test scheitert, der Getter bleibt grün.
DROP_STATUS_NOTIFICATION=1 dotnet test new/Probe.csproj -c Release --no-build
~~~

## Praxisprobe: Idle ist noch keine Command-Bereitschaft

**Übertragbarer Befund aus dem [öffentlichen B-Studio-Experiment](https://github.com/MaikHo/MaiksB-Studio/blob/60a96c6d93c3948da3f71a77ed98b13a67e7d34d/docs/offline-explorer-nachpruefung-v1.md#linux-headless-warum-kann-canexecute-noch-false-sein), 07.12.2026.** Linux x64, SDK 10.0.404, Avalonia 11.3.9 und ReactiveUI 20.1.1. Keine neue Testausführung für diese Notiz. Das Experiment reproduzierte einen kontrollierten Zwischenzustand, nicht zwangsläufig das exakte Scheduling eines früheren sporadischen Fehlers.

[ReactiveUI 20.1.1](https://github.com/reactiveui/ReactiveUI/blob/20.1.1/src/ReactiveUI/ReactiveCommand/ReactiveCommand.cs#L725-L762) kombiniert die fachliche Zulässigkeit des Commands mit seinem eigenen `!IsExecuting`. Die [Ende-Meldung an seinen Scheduler](https://github.com/reactiveui/ReactiveUI/blob/20.1.1/src/ReactiveUI/ReactiveCommand/ReactiveCommand.cs#L820-L845) ist getrennt von dem Ergebnis, das die Testmethode mit `ToTask` beobachtet. Ein `await` wartet hier also nicht auf alle UI-Beobachter. Auf Avalonia 11.3.9 kann der [UI-Scheduler](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.ReactiveUI/AvaloniaScheduler.cs#L36-L72) an `Background` zustellen; [`RunJobs(Loaded)`](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Base/Threading/Dispatcher.Queue.cs#L48-L69) garantiert nicht, diese niedrigere Priorität zu verarbeiten.

| Synchronisationspunkt | Beobachteter Zustand |
| --- | --- |
| Erste Operation beendet, Ausgabe-Scheduler kontrolliert angehalten | Host ist idle, der zweite Kandidat ist im ViewModel und als Buttonparameter gesetzt. `IsExecuting == true`, `CanExecute(second) == false`. |
| Nur die ausstehende Scheduler-Zustellung freigegeben | `IsExecuting == false`, `CanExecute(second) == true`. Der zweite Inhalt lässt sich öffnen und erscheint in der sichtbaren Vorschau. |
| Negative Kontrolle bei angehaltener Zustellung | Eine sofortige positive `CanExecute`-Assertion schlägt am vorgesehenen Punkt fehl. Nach Rücknahme ist der fokussierte Test grün. |

**Für eigene Tests:** Erst prüfen, dass die erwartete Auswahl und der Parameter tatsächlich gebunden sind. Dann auf das nächste erwartete `CanExecute` im passenden Ausführungskontext mit begrenzter Wartezeit synchronisieren, die Aktion auslösen und ihr konkretes Ergebnis am Control prüfen. Ein pauschaler Sleep oder großzügigeres Dispatcher-Draining überprüft den Vertrag nicht. Ebenso reicht ein beliebiges `true` nicht, wenn es noch zum vorherigen Kandidaten gehören könnte. Fachliche Zulässigkeit, Command-Ausführbarkeit und sichtbares Ergebnis bleiben verschiedene Assertions.

[Reproduktionsquelltext und red/green-Prüfung](https://github.com/MaikHo/MaiksB-Studio/pull/74#issuecomment-7475519475). Die Negativkontrolle setzt den Prüfgedanken aus [Handbuch Kap. 9.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md) auf eine echte UI-Zustandsgrenze um. Kein Nachweis zu anderen ReactiveUI-Versionen, nativer Bedienbarkeit oder Zugriffsberechtigungen.

## Praxisprobe: Ein grüner Layouttest belegt noch keine Pixel

**Ausgeführt:** Synthetisches 48×32-Fenster auf Linux x86_64, .NET SDK 10.0.404, Avalonia 11.3.9 (Headless.XUnit, FluentTheme und Skia), SkiaSharp 2.88.9. Derselbe Testaufbau hat zwei Modi: Headless-Standard mit Zeichenstub und Headless mit dem echten Skia-Zeichenbackend (`.UseSkia()` und `UseHeadlessDrawing = false`).

| Probe | Layout-Assertion | Pixel-Assertion bzw. Backend-Nachweis |
| --- | --- | --- |
| Standard-Headless | 48×32 bestätigt | `GetLastRenderedFrame()` wirft wie erwartet `NotSupportedException`; kein Pixeltest |
| Skia-Headless | 48×32 bestätigt | `CaptureRenderedFrame()` liefert 48×32 Pixel; Mitte ist rot |
| Skia, nur Hintergrundfarbe auf Blau geändert | weiter grün | rot erwartet, blau gelesen; genau ein Test scheitert |
| Ohne Mutation wiederholt | grün | grün |

[Reproduzierbares Beispiel mit Lockfile](../../beispiele/avalonia-headless-render/README.md). Der Test liest den Mittelpunkt direkt aus dem Framebuffer. Er hängt damit für diese Frage weder von Schriftarten noch von einem Vollbild-Snapshot ab. Für ein Render-Review würde ich ein kleines, stabiles Pixel- oder Geometrie-Orakel ergänzen, aber nicht pauschal jede UI-Aktion in einen Screenshot-Test verwandeln. Native Fensterdekoration, Accessibility, GPU-Effekte und plattformspezifische Darstellung bleiben eigene Prüfungen.

**Versionsgrenze (Quellprüfung, nicht ausgeführt):** [11.3.9](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Headless/Avalonia.Headless/HeadlessWindowExtensions.cs#L17-L42) verarbeitet Dispatcher-Aufträge, stößt einen Render-Tick an und ruft anschließend den öffentlichen Getter auf, der den Zeichenstub abweist. [12.2.1](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/src/Headless/Avalonia.Headless/HeadlessWindowExtensions.cs#L19-L44) nutzt beim Capture [eine begrenzte Dispatcher-/Render-Schleife](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/src/Headless/Avalonia.Headless/HeadlessWindowExtensions.cs#L171-L196) und den internen Getter; der öffentliche Getter weist den Stub weiterhin ab. Daraus folgt nicht, dass die Rückgabe des Capture-Helpers im Fehlpfad beider Versionen identisch ist oder dass eine beliebige asynchrone Arbeit schon fertig ist. [Handbuch Kap. 9.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md) fordert unabhängige Prüfkriterien; hier sind das getrennte Assertions für Layout und tatsächliche Ausgabe.


**Bildzeitpunkt (12.2.1, am 13.12.2026 im Quellcode geprüft):** Der Aufruf [liest den Frame in der Mitte des Ablaufs](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/src/Headless/Avalonia.Headless/HeadlessWindowExtensions.cs#L19-L28): UI-Jobs und Render-Ticks verarbeiten, den Frame auswählen, danach nochmals Jobs und Render-Ticks verarbeiten. Diese zweite Phase wählt keinen neuen Frame für den Rückgabewert aus ([Ablauf im Quellcode](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/src/Headless/Avalonia.Headless/HeadlessWindowExtensions.cs#L171-L196)). Ein Screenshot kann daher einen anderen Zustand zeigen als eine erst nach dem Aufruf gelesene Control-Property. Für eine Prüfung nach einem asynchronen Ladevorgang erst auf den erwarteten UI-Zustand synchronisieren und danach den Frame aufnehmen. Eine gezielte Gegenprobe hält den Ladevorgang bis nach dem ersten Capture an: Erst der zweite Capture nach der Freigabe darf die Zielfarbe zeigen. Diese Gegenprobe wurde hier nicht auf 12.2.1 ausgeführt; die obige rote Farbprobe bezieht sich auf 11.3.9.

[Dispatcher-Abbruch und veraltete Ergebnisse](dispatcher-abbruch-und-veraltete-ergebnisse.md) zeigt den getrennten Schutz der Veröffentlichungsgrenze in Avalonia und Python.

## Quellennotiz: Popup-Host und Screenshot gemeinsam prüfen

**Avalonia 12.2.1, Quellprüfung am 13.12.2026.** [Headless-Optionen](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/src/Headless/Avalonia.Headless/AvaloniaHeadlessPlatform.cs#L115-L129) setzen `OverlayPopups` standardmäßig auf `true`. [`CreatePopup()`](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/src/Headless/Avalonia.Headless/HeadlessWindowImpl.cs#L407-L416) liefert dafür kein eigenes Plattform-Popup; mit `false` wird eine separate Headless-Window-Implementierung erzeugt. [`CaptureRenderedFrame()`](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/src/Headless/Avalonia.Headless/HeadlessWindowExtensions.cs#L19-L44) liest den Frame des übergebenen Top-Level. Der Screenshot des Hauptfensters ist also kein Beleg dafür, dass ein getrennt gehostetes Popup fehlt oder leer ist.

**Vorgeschlagene C#-Abnahme, nicht ausgeführt:** Eine ComboBox mit eindeutig gefärbtem Popup-Inhalt öffnen. Zuerst fachlich prüfen, dass das Popup offen und der Inhalt an einem Top-Level angehängt ist. Im Test mit `OverlayPopups = false` für die Pixelprüfung den Top-Level des tatsächlichen Popup-Inhalts bestimmen, nicht blind das Hauptfenster erfassen. Im Overlay-Test kann der Ausschnitt im Hauptfenster genügen. Als Gegenprobe die erwartete Farbe nur im Popup ändern: Der Test muss unabhängig von unveränderten Pixeln im Hauptfenster anschlagen. Den Renderer wie im [Headless-Leitfaden](https://docs.avaloniaui.net/docs/testing/setting-up-the-headless-platform#visual-regression-testing) auf Skia einstellen. Das prüft nicht die native Fensterposition oder plattformspezifische Darstellung.

## Quellennotiz: Texteingabe ist kein Tastendruck

**Quellenstand 11.12.2026, Avalonia 12.2.1.** [HeadlessWindowExtensions](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/src/Headless/Avalonia.Headless/HeadlessWindowExtensions.cs#L46-L79) führt `KeyPressQwerty` mit einer QWERTY-Übersetzung der physischen Taste aus. `KeyTextInput` liefert separat das fertige Texteingabe-Ereignis. Im Headless-Test folgt aus dem simulierten Tastendruck deshalb nicht automatisch die passende Texteingabe. Umgekehrt beweist ein erfolgreich eingesetztes Unicode-Zeichen keine funktionierende native Tastaturbelegung.

**Praxis:** Für ein TextBox-Binding mit `KeyTextInput` prüfen, ob der Text und das ViewModel unter tatsächlichem Fokus aktualisiert werden. Für Pfeiltasten oder einen Shortcut die Key-Events benutzen und die erwartete Aktion separat prüfen. Das [Casebook am geprüften Stand](https://github.com/MaikHo/Maiks-UI-Casebook/blob/d172286a39ccdd3b8a3232fb0544a1b0649e8e19/tests/control-basics-headless/Program.cs) macht beides getrennt: Texteingabe für das Binding, Pfeiltasten für den Slider. Damit folgt jeweils ein zum Verhalten passendes Prüforakel, wie in [Handbuch Kap. 9.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md).

**Grenze:** Hier wurden Quelle und Beispielpfade geprüft, kein eigener neuer Lauf. Für Eingabemethoden, Layoutwechsel wie DE/QWERTZ oder Bedienung über einen Screenreader ist ein nativer Plattformtest weiterhin separat nötig.

### Negativkontrolle: Eine fokussierte TextBox kann Eingabe ablehnen

**Quellenvertiefung, Avalonia 12.2.1, 11.12.2026:** [HeadlessWindowImpl](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/src/Headless/Avalonia.Headless/HeadlessWindowImpl.cs#L302-L336) erzeugt für `KeyTextInput` ein eigenes Rohereignis. [KeyboardDevice](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/src/Avalonia.Base/Input/KeyboardDevice.cs#L243-L324) richtet es an das fokussierte Element oder, ohne Fokus, an den FocusRoot. Die Methode setzt also weder selbst den Fokus noch schreibt sie direkt in `TextBox.Text`. [TextBox](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/src/Avalonia.Controls/TextBox.cs#L1191-L1212) verarbeitet unverbrauchte Texteingaben, kehrt bei `IsReadOnly` aber vor der Änderung zurück. Dass das Ereignis behandelt wurde, genügt nicht als Nachweis eines geänderten Texts.

**Versuchsentwurf, nicht ausgeführt:** Zwei separat initialisierte TextBoxen mit demselben Two-Way-Binding, eine editierbar, eine schreibgeschützt. Für jeden Lauf den tatsächlichen Fokus und denselben Ausgangswert in TextBox und ViewModel prüfen. Bei gleicher Texteingabe müssen beide Werte in der editierbaren Variante wechseln und in der schreibgeschützten unverändert bleiben. Für den Shortcut einen eigenen Test mit beobachteter Aktion verwenden. Das trennt Ereigniszustellung, Änderung am Control und Änderung der gebundenen Daten. Es ist kein Test für native Tastatureingabe.

## Quellennotiz: Aufräumen ist ein eigenes Prüforakel

**Quellenstand 08.12.2026, nicht selbst ausgeführt.** Zwei Avalonia-Änderungen betreffen den Test-Harness, nicht die Fachlogik oder ReactiveUI-Command-Bereitschaft:

| Version mit Fix | Beobachtung im Upstream-Diff | Gegenprobe im Upstream |
| --- | --- | --- |
| [12.1.1](https://github.com/AvaloniaUI/Avalonia/releases/tag/12.1.1), [PR #21781](https://github.com/AvaloniaUI/Avalonia/pull/21781/files) | Wirft ein Dispatcher-Auftrag beim Aufräumen, darf die Ausnahme nicht aus der Verarbeitungsschleife entweichen, bevor der wartende Aufrufer ein Ergebnis erhält. Die Änderung meldet sie dem wartenden Aufrufer und stellt den Synchronisationskontext auch auf dem Fehlerpfad wieder her. | Ein Aufräumauftrag wirft absichtlich. Der erste Dispatch muss die konkrete Ausnahme melden (nicht nur irgendwann abbrechen); der nächste Dispatch derselben Sitzung muss 42 liefern. |
| [12.1.3](https://github.com/AvaloniaUI/Avalonia/releases/tag/12.1.3), [PR #22222](https://github.com/AvaloniaUI/Avalonia/pull/22222/files) | Das Task-Objekt wird vor dem Start zugewiesen. Beim Beenden wartet der Harness nach der Cancellation auf den Dispatcher, bevor er die Warteschlange zum Hinzufügen schließt. | Der Quelltest erzeugt und entsorgt je 10.000 Sitzungen unmittelbar, einmal synchron und einmal asynchron. Das ist eine Stressprobe, kein Beweis für alle Thread-Reihenfolgen. |

**Einordnung:** Ein Timeout, ein Fehler in der Collection-Cleanup-Phase und eine rote UI-Assertion sind verschiedene Befunde. Werte in CI den Rückgabecode des gesamten Testprozesses sowie Fixture-/Cleanup-Fehler aus, nicht nur die Zahl grüner Testmethoden. Die Version allein diagnostiziert weder frühere Fehlläufe anderer Versionen noch Fehler in der Anwendung.

**Nächste Probe (Entwurf):** Je ein gesperrtes Profil 12.1.0 und 12.1.1 mit identischer synthetischer Dispatcher-Fixture. Den ursprünglich geposteten Fehler und den nachfolgenden Erfolg getrennt aufzeichnen. Jedes Profil in einem eigenen Prozess mit einer begrenzten Laufzeit ausführen; eine Zeitüberschreitung gilt nur als Abbruch, nicht als Beweis einer konkreten Ursache. Für Start/Dispose stattdessen 12.1.2 gegen 12.1.3 prüfen und Ergebnisse getrennt erfassen. Keine zusätzlichen Sleeps oder pauschalen Wiederholungen in Anwendungstests. Das ist eine Spezialanwendung der getrennten Prüfkriterien aus [Handbuch Kap. 9.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md).

## Quellennotiz: BitmapCache mit einem zweiten Frame prüfen

**Quellstand 09.12.2026:** [Avalonia 12.2.1](https://github.com/AvaloniaUI/Avalonia/releases/tag/12.2.1) enthält [PR #22942](https://github.com/AvaloniaUI/Avalonia/pull/22942/files). Die [Avalonia-Dokumentation](https://docs.avaloniaui.net/docs/app-development/performance#bitmap-cache) empfiehlt den Cache für aufwendig gezeichnete, selten veränderte Visuals. Die Korrektur zeigt, warum ein korrekter erster Frame dafür kein ausreichender Regressionstest ist.

**Mechanismus:** Der Compositor kann Änderungen des äußeren Frames erkennen, ohne damit die zwischengespeicherte Schicht neu zu zeichnen. In der geprüften Version markiert [die Berechnung am Cache-Root](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/src/Avalonia.Base/Rendering/Composition/Server/ServerCompositionVisual/ServerCompositionVisual.ComputedProperties.cs#L103-L144) eigene Inhalts- oder Bounds-Änderungen für eine vollständige Invalidierung der Cache-Schicht. Auch zusätzliche Dirty-Rects, etwa nach Entfernung eines direkten Kinds, dürfen bei zugleich dirty markiertem Root nicht im äußeren Layer verloren gehen. [Der Update-Walk](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/src/Avalonia.Base/Rendering/Composition/Server/ServerCompositionVisual/ServerCompositionVisual.Update.cs#L66-L91) invalidiert die Schicht auf diesem Pfad ausdrücklich. Eine reine Root-Transformation, ein Clip oder Opacity allein sind kein Anlass, die unveränderten Cache-Pixel neu zu rasterisieren; das ist nicht dasselbe wie Opacity **und** Kindentfernung im selben Frame.

| Konkretes Prüforakel | Was es zusätzlich zu einem Layouttest zeigt |
| --- | --- |
| Gezeichnete Farbe ändern, `InvalidateVisual` auslösen, einen Frame verarbeiten, denselben Innenpixel prüfen. | Der Cache liefert nach der Änderung neue statt alter Pixel. |
| Gezeichnete Fläche verkleinern; ein zweites Element hält die Größe der Cache-Schicht stabil. Verbleibende, weggefallene und unveränderte Pixel separat prüfen. | Erfolg stammt nicht nur von einer neu allokierten Cache-Schicht. Restpixel werden tatsächlich entfernt. |
| Ein direktes Kind entfernen und den Root im **selben** Frame für Render markieren. Ein zweites Kind hält die Layergrenzen. | Alte Kindpixel verschwinden, ohne dass unbeteiligte Inhalte verloren gehen. |

Die [Upstream-Fälle](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/tests/Avalonia.RenderTests/Composition/BitmapCacheCompositionTests.cs#L49-L189) benutzen eine [Skia-Framebuffer-Fixture](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/tests/Avalonia.RenderTests/Composition/FramebufferCompositionFixture.cs#L47-L92), die den vorherigen Frame behalten kann und Layout, Dispatcher und Render-Tick getrennt auslöst. Für eine eigene Rot/Grün-Probe den Frame **nicht** zwischen Änderung und Assertion komplett löschen. Zusätzlich denselben Endzustand in einer frischen Szene ohne BitmapCache zeichnen und die drei Vergleichspixel prüfen. Ein sauberer Referenzframe allein würde den Cache-Fehler verdecken. Der vorhandene Headless-Erstframe-Test bleibt ein sinnvoller Backend-Check, beantwortet diese Frage aber nicht.

**Grenze:** Quellprüfung, keine eigene Ausführung der Avalonia-Tests und kein Beleg für native GPU- oder DPI-Eigenschaften. Erst bei einem konkreten eigenen Cache-Einsatz den Test auf der gesperrten Projektversion wiederholen; kein allgemeiner Grund für ein Framework-Upgrade. Die Testintegrität folgt [Handbuch Kap. 9.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md): den vom Fehler veränderten Zustand und eine frühe Negativkontrolle prüfen.

## Vertiefung

[Die Avalonia-One-Shot-Galerie als GUI-Fallstudie](../agentic/avalonia-one-shots-ui-abnahme.md) trennt einen sichtbaren WebAssembly-Prototyp von Headless-Nachweisen und plattformspezifischer Abnahme.

## Quellen

- [Avalonia: Headless Testing with xUnit](https://docs.avaloniaui.net/docs/testing/headless-xunit)
- [Avalonia-Lizenz](https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md)

## Dispatcher leer heißt nicht: Hintergrundarbeit beendet

[`Dispatcher.RunJobs` in Avalonia 12.2.1](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/src/Avalonia.Base/Threading/Dispatcher.Queue.cs#L45-L73) verarbeitet verfügbare Dispatcher-Operationen bis zur gewählten Prioritätsgrenze. Wenn keine passende Operation ansteht, kehrt die Methode zurück. Ein Datei-Watcher oder dessen Hintergrundtask kann zu diesem Zeitpunkt noch arbeiten. Den Dispatcher zu leeren, das Fenster zu schließen und einen Ressourcen-Owner vollständig abzubauen sind also drei verschiedene Nachweise.

Konkreter Fall: In [B-Studio PR #164](https://github.com/MaikHo/MaiksB-Studio/pull/164#issuecomment-7682354812) wartete der betroffene Headless-Test nach dem Schließen des Fensters zusätzlich auf den Watcher-Abbau, bevor die temporären Testverzeichnisse entsorgt wurden. Das verändert nur die Bereinigung im Test. Am exakten neuen Commit war die PR-CI grün; die Ursache des ursprünglichen sporadischen Fehlers ist damit nicht abschließend bewiesen. B-Studio nutzt in diesem Fall eine andere Avalonia-Version als das oben verlinkte 12.2.1-Quellbeispiel. Die Empfehlung ist versionsunabhängig formuliert: Auf den dokumentierten Abschluss des Ressourcen-Owners warten, nicht auf eine feste Pause oder einen weiteren Dispatcher-Aufruf. Quellenprüfung 14.12.2026, kein neuer Lauf in diesem Artikelreview.

### Wenn ein späterer Test in PushFrame scheitert

**Quellenprüfung: Avalonia 11.3.9.** Die [Headless-Testsitzung](https://github.com/AvaloniaUI/Avalonia/blob/4e302560fc9f84de1fe64360e29165574cf2ea65/src/Headless/Avalonia.Headless/HeadlessUnitTestSession.cs#L98-L130) kann für einen Test-Task, der nicht erfolgreich abgeschlossen ist, einen Dispatcher-Frame starten. Dazu gehören auch bereits abgeschlossene, fehlerhafte oder abgebrochene Tasks. `PushFrame` prüft zuerst den Threadzugriff und wirft danach `PlatformNotSupportedException`, wenn kein steuerbares Dispatcher-Backend vorhanden ist. Der Stacktrace belegt damit zunächst den gemeldeten Pumpfehler; er schließt eine zuvor aufgetretene fachliche Assertion im Test-Task nicht aus. [Gepinnter Dispatcher-Code](https://github.com/AvaloniaUI/Avalonia/blob/4e302560fc9f84de1fe64360e29165574cf2ea65/src/Avalonia.Base/Threading/Dispatcher.MainLoop.cs#L35-L46).

**Öffentlicher Praxisfall:** Im [roten B-Studio-Gruppenlauf](https://github.com/MaikHo/MaiksB-Studio/actions/runs/50655236153/job/156305576955) brach der Test zum Speichern und Wiederöffnen eines Experiments in `PushFrame` ab. Der isolierte Test war laut [PR #204](https://github.com/MaikHo/MaiksB-Studio/pull/204) grün. Korrigiert wurde ein anderer Test: Er wartete nun auf das Ende seines zuvor blockierten Refresh-Commands und prüfte den aktualisierten Text, bevor er sein Fenster schloss. Im [nachfolgenden Main-Lauf](https://github.com/MaikHo/MaiksB-Studio/actions/runs/50662672070) war Headless wieder grün. Der genaue frühere Threadablauf ist damit nicht bewiesen.

**Für die eigene Fehlersuche:** Den roten Test erst einzeln und dann in derselben Gruppe ausführen. Im Gruppenlauf auch Tests prüfen, die Hintergrundarbeit freigeben, ohne deren Abschluss abzuwarten. Den Übergang mit einem kontrollierten Signal und begrenzter Wartezeit prüfen, statt Sleep, Testreihenfolge oder globale Isolation als Reparatur zu verwenden. Dieser Abschnitt wertet öffentliche Quellen und vorhandene Läufe aus; kein zusätzlich ausgeführter Test und keine native GUI-Abnahme.


### Fehler im Test-Task vom Dispatcher-Fehler unterscheiden

**Quellenprüfung am 23.12.2026, Avalonia 11.3.9 und 12.2.1, kein neuer Avalonia-Lauf.** Der [Vertrag von Task.IsCompleted (.NET 10)](https://learn.microsoft.com/de-de/dotnet/api/system.threading.tasks.task.iscompleted?view=net-10.0) unterscheidet erfolgreich beendete, fehlerhaft beendete und abgebrochene Tasks von noch laufenden Tasks. Die beiden Avalonia-Versionen entscheiden an dieser Stelle aber nicht anhand von `IsCompleted`, sondern anhand von `TaskStatus.RanToCompletion`. Der Übergang in den Dispatcher-Frame liegt in [11.3.9 vor der Ergebnisauswertung](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Headless/Avalonia.Headless/HeadlessUnitTestSession.cs#L101-L128); [12.2.1 behält diese Entscheidung bei](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/src/Headless/Avalonia.Headless/HeadlessUnitTestSession.cs#L115-L162), behandelt die anschließende Bereinigung aber anders.

| Zustand des Test-Tasks am Entscheidungspunkt | IsCompleted | Möglicher Weg |
| --- | --- | --- |
| RanToCompletion | true | Ergebnis direkt auswerten, kein Frame für diesen Task. |
| Faulted | true | Continuation und Frame-Pfad möglich, obwohl bereits eine Ausnahme vorliegt. |
| Canceled | true | Continuation und Frame-Pfad möglich, sofern die separate Cancellation-Prüfung nicht vorher abbricht. |
| Noch in Arbeit oder wartend | false | Continuation und Frame für die weitere Arbeit, sofern nicht abgebrochen. |

Im [Dispatcher von 11.3.9](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Base/Threading/Dispatcher.MainLoop.cs#L35-L53) und [12.2.1](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/src/Avalonia.Base/Threading/Dispatcher.MainLoop.cs#L35-L53) fehlt die Unterstützung für Run Loops, wenn der steuerbare Dispatcher nicht vorhanden ist. In beiden Versionen ist dieser Zustand über die öffentliche Eigenschaft `SupportsRunLoops` beobachtbar ([11.3.9](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Base/Threading/Dispatcher.cs#L52-L56), [12.2.1](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/src/Avalonia.Base/Threading/Dispatcher.cs#L56-L61)). Wird beim Frame-Aufruf die Plattformausnahme geworfen, kann die ursprüngliche Task-Ausnahme bei der üblichen Ergebnisauswertung ungelesen bleiben. Ein solcher Fehlerstack belegt weder, dass der Test-Task weiterlief, noch dass dessen fachliche Assertion bestanden hat. Die Quellen zeigen außerdem: In 12.2.1 kann eine zusätzlich geworfene Cleanup-Ausnahme den zuvor erfassten Fehler ersetzen. Das ist eine weitere, getrennte Beobachtung zum Fehlerbericht, nicht der Nachweis eines konkreten Cleanup-Fehlers.

**Gezielter Diagnoseplan in einer separaten Test-Fixture:** Erfasse unmittelbar vor dem tatsächlichen Frame-Aufruf mit einer versionsgebundenen, nicht produktiv ausgelieferten Instrumentierung den Task-Status, `SupportsRunLoops` und, nur bei `Faulted`, den Typ der Task-Ausnahme. Erfasse Initialisierung, Testbody und Cleanup als eigene, zeitlich geordnete Ereignisse. Prüfe getrennt eine absichtlich sofort fehlerhafte Task, eine abgebrochene Task sowie eine mittels `TaskCompletionSource` kontrolliert noch offene Task. Erzeuge keine künstlichen Wartezeiten, ändere keine privaten Dispatcher-Felder und unterdrücke keine Ausnahme. Das Ziel ist die Unterscheidung zwischen dem ersten Testfehler und dem danach gemeldeten Infrastrukturfehler; eine grüne Einzelwiederholung ist kein Ursachennachweis. Ohne diese Probe ist nicht belegt, welcher Pfad im konkreten CI-Lauf gewählt wurde. Die offizielle [xUnit-Anleitung](https://docs.avaloniaui.net/docs/testing/headless-xunit) bleibt die Grundlage für die App-Registrierung. Keine Upgrade-Empfehlung allein aus dem Stacktrace.

### Testanwendung und Isolation bewusst registrieren

**Quellenprüfung am 23.12.2026, Avalonia 11.3.9.** Die [offizielle xUnit-Anleitung](https://docs.avaloniaui.net/docs/testing/headless-xunit#initialize-xunit-tests) sieht eine Registrierung der gewünschten Testanwendung auf Assembly-Ebene vor. Der [geprüfte Quellcode](https://github.com/AvaloniaUI/Avalonia/blob/4e302560fc9f84de1fe64360e29165574cf2ea65/src/Headless/Avalonia.Headless/HeadlessUnitTestSession.cs#L266-L294) zeigt die Konsequenz einer fehlenden Registrierung: Der Harness verwendet dann die allgemeine Klasse `Application` statt der eigenen App. Ohne weitere Einrichtung fehlen damit möglicherweise projektspezifische Styles, Ressourcen oder Dienste. Das Attribut `AvaloniaFact` allein ist kein Nachweis dafür, dass die echte Anwendung gestartet wurde.

Die Standardisolation in dieser Version ist `PerTest`. [EnsureIsolatedApplication](https://github.com/AvaloniaUI/Avalonia/blob/4e302560fc9f84de1fe64360e29165574cf2ea65/src/Headless/Avalonia.Headless/HeadlessUnitTestSession.cs#L153-L176) richtet den AppBuilder für jeden Dispatch in einem eigenen Locator-Scope ein und setzt den Dispatcher zurück. Ein statisches boolesches Feld, das nach einem einmaligen manuellen Setup im ersten Test auf `true` bleibt, ist folglich kein geeigneter Nachweis der Initialisierung des nächsten Tests. Der alternative `PerAssembly`-Modus teilt die Anwendung und verlangt eine eigene Bereinigung gemeinsam genutzter Zustände; er ist keine pauschale Reparatur für unklare Gruppenfehler.

**Prüfplan für C# (nicht ausgeführt):** Einen Test-AppBuilder mit derjenigen Anwendung definieren, deren Styles und Dienste das Prüforakel tatsächlich benötigt. Die Assembly einmal über `AvaloniaTestApplication` registrieren und dem Harness die Einrichtung überlassen. Bei einer produktiven App, die beim Start externe Dienste öffnet, stattdessen eine bewusst kontrollierte Test-App mit denselben relevanten Styles und synthetischen Diensten verwenden.

| Prüfung | Erwartung |
| --- | --- |
| Zwei getrennte `AvaloniaFact`-Tests mit Standardisolation starten | Beide sehen den vorgesehenen Anwendungstyp und die erwartete Ressource. |
| In jedem Test eine gebundene ListBox mit eindeutigem Testobjekt sichtbar machen und Layout verarbeiten | Der tatsächlich erzeugte Item-Container enthält das erwartete Objekt; der ViewModel-Getter allein genügt nicht. |
| Registrierung in separater Negativprobe weglassen; keine manuelle Nachinitialisierung | Der Test muss an der fehlenden App oder Ressource scheitern, nicht nur an einem späteren beliebigen UI-Fehler. |
| Alte einmalige Setup-Hilfe absichtlich verwenden, beide Tests ohne anderweitige Änderungen ausführen | Ermitteln, ob die zweite Testanwendung korrekt eingerichtet ist; bei Abweichung die Setup-Hilfe korrigieren, nicht die fachliche Assertion lockern. |

Das präzisiert die unabhängigen Prüfkriterien aus [Handbuch Kap. 9.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md). **Grenze:** Hier wurden ausschließlich öffentliche Quellen geprüft. Kein neuer .NET-Test, keine native GUI-Abnahme und kein Beweis, dass eine fehlende App-Registrierung einen konkreten `PushFrame`-Fehler verursacht. Initialisierungstreue, Dispatcher-Lebenszyklus und fachliche Assertions bleiben getrennte Fragen.

### Gegenprobe: Der richtige Anwendungstyp muss in beiden Tests erhalten bleiben

**Ausgeführt am 24.12.2026:** [Synthetische C#-Fixture mit Lockfile](../../beispiele/avalonia-headless-testapp/README.md), .NET SDK 10.0.404, Avalonia.Headless.XUnit 11.3.9 und xUnit 2.9.3 auf Linux x64. Zwei getrennte `AvaloniaFact`-Tests verwenden bewusst dieselbe Setup-Definition, aber je eine neue App-Instanz. Beide prüfen den tatsächlichen Anwendungstyp, eine Ressource, `SupportsRunLoops` und einen durch das reale ListBox-Layout erzeugten ersten Container mit eigenem Datenwert. Die Ressource wird im jeweiligen Test verändert; der andere Test muss sie im ursprünglichen Zustand vorfinden. Ein Referenzvergleich stellt sicher, dass nicht dieselbe App wiederverwendet wird.

| Kontrollierter Aufbau | Ergebnis |
| --- | --- |
| Registrierung mit `AvaloniaTestApplication`, Standardisolation | 2/2 grün, zwei unterschiedliche App-Instanzen und ursprünglich gesetzte Ressource, gebundener Container mit erwartetem Inhalt. |
| Nur Assembly-Registrierung beim Build weglassen (`-p:OmitTestApp=true`) | 0/2: beide Tests scheitern gezielt am Typ; erwartet `ProbeApp`, tatsächlich `Avalonia.Application`. |
| Registrierung wieder aktivieren, unveränderte Assertions | 2/2 grün. |

Die Negativkontrolle zeigt eine **andere Fehlerursache** als ein sporadischer `PushFrame`-Abbruch: Der falsche Anwendungstyp ist unmittelbar reproduzierbar. Ein fehlender grafischer Desktop ist für diese Headless-Tests kein Hindernis. Ein korrekter Anwendungstyp und ein grüner Einzeltest belegen dagegen nicht, dass die Test-Suite bei allen Ressourcen- und Dispatcher-Übergängen stabil ist. Das Ergebnis gilt für den gepinnten Testaufbau; keine native GUI-, Accessibility- oder Produktabnahme und keine Ursache für natürliche intermittierende Fehler nachgewiesen.

Der [Quellcode der App-Auswahl](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Headless/Avalonia.Headless/HeadlessUnitTestSession.cs#L266-L294) und [der isolierte Setup-/Cleanup-Pfad](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Headless/Avalonia.Headless/HeadlessUnitTestSession.cs#L153-L176) erklären, warum die Test-App-Registrierung und ihr tatsächlicher Zustand als eigene Assertions sinnvoll sind.

### Gegenprobe: Ein früher Dispatcherzugriff kann die Pump-Fähigkeit verlieren

**Ausgeführt am 24.12.2026:** [eigenständige reproduzierbare C#-Probe](../../beispiele/avalonia-dispatcher-initialisierung/README.md) mit Avalonia.Headless 11.3.9, .NET SDK 10.0.404 und Locked Restore unter Linux x64. Wir verwenden `HeadlessUnitTestSession` und einen AppBuilder mit kontrollierter Initialisierungsreihenfolge, ohne Reflection, ohne private Dispatcher-Felder zu verändern und ohne eine native GUI zu starten.

Die Quellen erklären den untersuchten Mechanismus:

- [`HeadlessUnitTestSession.EnsureIsolatedApplication`](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Headless/Avalonia.Headless/HeadlessUnitTestSession.cs) setzt bei `PerTest` den Dispatcher zurück und initialisiert den AppBuilder neu.
- [`AppBuilder.SetupUnsafe`](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Controls/AppBuilder.cs) führt Runtime- und Rendering-Initialisierung vor der Windowing-Initialisierung aus.
- [`Dispatcher.UIThread`](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Base/Threading/Dispatcher.cs) erzeugt und speichert bei der ersten Verwendung einen Dispatcher. Ist kein passender Plattformdienst verfügbar, wird ein Fallback gewählt. `SupportsRunLoops` zeigt an, ob eine kontrollierte Dispatcher-Implementierung verfügbar ist. [`PushFrame`](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Base/Threading/Dispatcher.MainLoop.cs) wirft ohne sie `PlatformNotSupportedException`.

| Kontrollierter Aufbau | Ergebnis, jeweils zweimal |
| --- | --- |
| Normale Headless-Initialisierung, danach asynchrone Testaktion | `SupportsRunLoops=True`, Testaktion liefert 42. |
| Vor Windowing-Initialisierung absichtlich aus einer Hintergrundtask auf `Dispatcher.UIThread` zugreifen | Vor und nach der Plattforminitialisierung `SupportsRunLoops=False`; beim Pumpen der asynchronen Testaktion `PlatformNotSupportedException` aus `Dispatcher.PushFrame` und `HeadlessUnitTestSession.DispatchCore`. |

Die erzwungene Reihenfolge ist eine reproduzierbare Gegenprobe für einen möglichen Mechanismus, **kein Nachweis der natürlichen Ursache eines sporadischen CI-Ausfalls**. Eine spät laufende Hintergrundoperation im echten Test könnte einen vorzeitigen Zugriff auslösen; ob das tatsächlich geschieht, ist separat am betroffenen Test-Lifecycle nachzuweisen. Das bloße Vorhandensein einer nativen GUI ist keine Erklärung für diese Probe. Der absichtlich defekte synthetische Probeprozess endet gesondert nach dem beobachteten Fehler; normale Tests dürfen deshalb nicht durch ähnliche Prozessabkürzungen oder gelockerte Assertions ersetzt werden.

Auch Diagnosebudgets müssen zum beobachteten Umfang passen: Ein auf die ersten N First-Chance-Exceptions begrenzter Ring kann sich lange vor dem untersuchten Fehler erschöpfen. Fehlende Ausgabe ist dann kein Beweis, dass kein Vorfehler aufgetreten ist. Ein getrennter, typ- und stackgefilterter, begrenzter Signalkanal kann eine spätere Pump-Exception noch erfassen; ein eingefrorener alter Ring darf dabei nicht als unmittelbar vorausgehende Ereigniskette ausgegeben werden. Vor Produktänderungen sind tatsächliche Lifecycle-Übergänge und die Erschöpfung der Diagnosebudgets nachvollziehbar zu prüfen. Keine unbeschränkten Stacklogs, keine Exception-Nachrichten oder privaten Pfade in öffentlichen CI-Logs. Die Probe belegt weder eine Reparatur eines konkreten Testprojekts noch eine native App-Abnahme.

### Folgeprobe: Auch der ReactiveUI-Scheduler kann den Dispatcher zu früh initialisieren

**Ausgeführt am 24.12.2026:** Die [vorhandene Dispatcher-Fixture](../../beispiele/avalonia-dispatcher-initialisierung/README.md) wurde um zwei kontrollierte Pfade mit Avalonia.ReactiveUI 11.3.9 ergänzt. Der [Scheduler-Quellcode](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.ReactiveUI/AvaloniaScheduler.cs#L36-L72) benutzt den globalen Dispatcher bei der direkten Zustellung beziehungsweise beim Posten. Anwendungscode muss folglich nicht selbst `Dispatcher.UIThread` aufrufen, um dessen Initialisierung auszulösen.

| Kontrollierter Aufruf aus einer Hintergrundtask | Beobachtung |
| --- | --- |
| Scheduler erst nach Plattforminitialisierung | `SupportsRunLoops=True`; der Callback liefert 42. |
| Scheduler vor Windowing-Initialisierung, ohne eigenen Dispatcherzugriff an dieser Stelle | Der Schedule-Aufruf kehrt zurück; erst nach der Initialisierung wird der Dispatcher beobachtet: `SupportsRunLoops=False`. Die asynchrone Testaktion endet mit `PlatformNotSupportedException` am Dispatcher-Frame. |

Beide neuen Pfade und die beiden bisherigen Kontrollen wurden auf Linux x64 mit SDK 10.0.404 und Locked Restore je zweimal in getrennten Prozessen ausgeführt: acht erwartete Resultate. Der bewusst vorgezogene Scheduler-Aufruf ist kein Beweis, dass eine bestimmte natürliche Testsuite genau diesen Fehlerpfad nimmt.

**Prüfregel:** Bei asynchronen ReactiveUI-Commands den fachlichen Zustand und die ausstehende Command-Zustellung getrennt prüfen. Wenn eine UI-Aktion automatisch weitere Commands startet, deren Abschluss für den Test relevant ist, vor dem erwarteten Start den Übergang von `IsExecuting=true` nach `false` beobachten und die tatsächliche fachliche Arbeit mit ihrem Abschlussvertrag abgleichen. Ein bereits sichtbarer Eintrag oder eine als beendet gemeldete Geschäftsoperation beweist nicht automatisch, dass die ReactiveUI-Ausgabe und der gesamte Test-Lifecycle beendet sind. [ReactiveCommand-Ausgabeweg 20.1.1](https://github.com/reactiveui/ReactiveUI/blob/20.1.1/src/ReactiveUI/ReactiveCommand/ReactiveCommand.cs#L820-L845). Keine pauschale Wartezeit, kein Unterdrücken von Exceptions und kein Wechsel des Isolationsmodus allein zur Herstellung eines grünen Tests.

### Folgeprobe: Der globale Dispatcher kann nach einem Scope-Wechsel ein anderer sein

**Ausgeführt am 25.12.2026**, [reproduzierbare Probe `scope-owner`](../../beispiele/avalonia-dispatcher-initialisierung/README.md), Avalonia.Headless 11.3.9, .NET SDK 10.0.404 unter Linux x64. Zwei aufeinanderfolgende isolierte Dispatches derselben Headless-Testsitzung erhalten unterschiedliche Dispatcher-Instanzen. Im zweiten Dispatch simuliert die Probe zwei verspätete Callbacks, die zum ersten Scope gehören. Ein dritter Callback des aktuellen Scopes ist die Positivkontrolle.

| Zustellweg | Beobachtung nach `RunJobs()` im zweiten Scope |
| --- | --- |
| Erst bei Zustellung `Dispatcher.UIThread` auflösen und `Post` aufrufen | Der verspätete Callback läuft im neuen Scope. |
| Den ursprünglich erfassten Dispatcher für `Post` verwenden | Der verspätete Callback läuft nicht im neuen Scope. |
| Aktuelles Dispatcherobjekt für einen legitimen neuen Callback verwenden | Der Callback läuft im neuen Scope. |

Zwei getrennte Probeprozesse lieferten alle vier erwarteten booleschen Werte einschließlich des Identitätsvergleichs; Locked Restore und Release-Build waren erfolgreich. **Erklärung aus dem Quellcode:** [`EnsureIsolatedApplication`](https://github.com/AvaloniaUI/Avalonia/blob/4e302560fc9f84de1fe64360e29165574cf2ea65/src/Headless/Avalonia.Headless/HeadlessUnitTestSession.cs#L153-L176) ersetzt den App-/Dispatcher-Scope; [`ResetBeforeUnitTests` und `ResetForUnitTests`](https://github.com/AvaloniaUI/Avalonia/blob/4e302560fc9f84de1fe64360e29165574cf2ea65/src/Avalonia.Base/Threading/Dispatcher.Queue.cs#L102-L130) setzen die statische Dispatcher-Referenz zurück. [`UIThread`](https://github.com/AvaloniaUI/Avalonia/blob/4e302560fc9f84de1fe64360e29165574cf2ea65/src/Avalonia.Base/Threading/Dispatcher.cs#L47-L59) löst sie erneut auf; [`Post`](https://github.com/AvaloniaUI/Avalonia/blob/4e302560fc9f84de1fe64360e29165574cf2ea65/src/Avalonia.Base/Threading/Dispatcher.Invoke.cs#L545-L549) erzeugt eine Operation auf der konkreten Instanz.

**Prüfregel:** Einen UI-Dispatcher dort erfassen, wo der UI-Owner tatsächlich entsteht. Späte Zustellung zusätzlich mit Owner-/Aktivierungsidentität, Cancellation und Ressourcenabbau begrenzen. Ein gespeicherter Dispatcher ist *keine* Erlaubnis, nach seinem Ende weiterzuarbeiten. In der Probe wird nur `Post` beobachtet; keine Aussage über spätere Verarbeitung des alten Callbacks, synchrones `Invoke`, native GUI oder die natürliche Ursache eines sporadischen `PushFrame`-Fehlers. Nicht jeden Testfehler pauschal auf den Dispatcher zurückführen.
