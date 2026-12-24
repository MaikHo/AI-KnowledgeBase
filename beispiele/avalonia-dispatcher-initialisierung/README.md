# Avalonia Headless: Dispatcher vor der Plattforminitialisierung

Diese isolierte .NET-10-Konsolenprobe nutzt Avalonia.Headless und Avalonia.ReactiveUI 11.3.9 und einen absichtlich erzwungenen Zugriff auf `Dispatcher.UIThread` vor der Headless-Plattforminitialisierung. Sie reproduziert einen konkreten Fehlerpfad, **nicht** die natürliche Ursache eines sporadischen CI-Fehlers in einer Anwendung.

## Voraussetzungen und Ausführung

.NET SDK 10.0.404; auf Linux x64 am 24.12.2026 ausgeführt. Die Paketversionen sind im Lockfile festgehalten. Kein nativer Desktop, kein Modell und keine Anwendungsdaten erforderlich.

```bash
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet run -c Release --no-build -- baseline
dotnet run -c Release --no-build -- early
dotnet run -c Release --no-build -- ready-scheduler
dotnet run -c Release --no-build -- early-scheduler
```

`baseline`: `action_supports_run_loops=True`, `result=42`. `early`: `background_early_supports_run_loops=False`, `action_supports_run_loops=False`, `exception=System.PlatformNotSupportedException` mit `Dispatcher.PushFrame` und `HeadlessUnitTestSession.DispatchCore` im Stack. Alle vier erwarteten Resultate liefern Exitcode 0; die Probe selbst behandelt den erwarteten Fehler ausdrücklich. Die absichtlich fehlerhaft initialisierte isolierte Session wird durch Beenden **dieses dedizierten Probeprozesses** verworfen. Das ist keine Vorgehensweise zum Unterdrücken von Tests in einer Anwendung. Die Kontrollsessions enden regulär.

- `ready-scheduler`: Nach der Initialisierung plant eine Hintergrundtask einen Callback über `AvaloniaScheduler.Instance.Schedule`. Der Callback liefert 42; die Dispatcher-Pumpe ist verfügbar.
- `early-scheduler`: Derselbe öffentliche Scheduler wird vor der Windowing-Initialisierung verwendet. Der Schedule-Aufruf kehrt zurück; die Probe liest den Dispatcher erst **nach** der Initialisierung. Ergebnis: `action_supports_run_loops=False` und derselbe Pump-Fehler.

Jedes der vier Profile wurde im eigenen Prozess zweimal ausgeführt (8/8 erwartete Resultate). Das belegt, dass ein indirekter Zugriff über den Scheduler den frühen Dispatcherzugriff auslösen kann. Nicht belegt sind die natürliche Häufigkeit, der konkrete Auslöser in einem fremden Testprojekt oder eine native Desktopfunktion.

Die originalen Avalonia-Klassen werden verwendet, keine Reflection und kein Zugriff auf private Dispatcher-Felder. `ProbeEntry` interponiert bewusst vor Windowing-Initialisierung. Andere Ursachen sowie das tatsächliche Timing in einer eigenen Testsuite bleiben offen.

Quellen: [Dispatcher.cs](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Base/Threading/Dispatcher.cs), [Dispatcher.MainLoop.cs](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Base/Threading/Dispatcher.MainLoop.cs), [HeadlessUnitTestSession](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Headless/Avalonia.Headless/HeadlessUnitTestSession.cs), [AppBuilder](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Controls/AppBuilder.cs).

Zusätzliche Primärquelle: [AvaloniaScheduler 11.3.9](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.ReactiveUI/AvaloniaScheduler.cs#L36-L72).

Die NuGet-Manifeste der neu hinzukommenden, im Lockfile aufgelösten Pakete Avalonia.ReactiveUI 11.3.9, ReactiveUI 20.1.1, DynamicData 8.4.1, Splat 15.1.1, System.Reactive 6.0.1 und System.ComponentModel.Annotations 5.0.0 deklarieren jeweils MIT. Das betrifft die Paketlizenzen des Labors, nicht eine allgemeine Freigabe fremder Anwendungen.
