# Avalonia Headless: Dispatcher vor der Plattforminitialisierung

Diese isolierte .NET-10-Konsolenprobe nutzt Avalonia.Headless 11.3.9 und einen absichtlich erzwungenen Zugriff auf `Dispatcher.UIThread` vor der Headless-Plattforminitialisierung. Sie reproduziert einen konkreten Fehlerpfad, **nicht** die natürliche Ursache eines sporadischen CI-Fehlers in einer Anwendung.

## Voraussetzungen und Ausführung

.NET SDK 10.0.404; auf Linux x64 am 24.12.2026 ausgeführt. Die Paketversionen sind im Lockfile festgehalten. Kein nativer Desktop, kein Modell und keine Anwendungsdaten erforderlich.

```bash
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet run -c Release --no-build -- baseline
dotnet run -c Release --no-build -- early
```

`baseline`: `action_supports_run_loops=True`, `result=42`. `early`: `background_early_supports_run_loops=False`, `action_supports_run_loops=False`, `exception=System.PlatformNotSupportedException` mit `Dispatcher.PushFrame` und `HeadlessUnitTestSession.DispatchCore` im Stack. Beide erwarteten Resultate liefern Exitcode 0; die Probe selbst behandelt den erwarteten Fehler ausdrücklich. Die absichtlich fehlerhaft initialisierte isolierte Session wird durch Beenden **dieses dedizierten Probeprozesses** verworfen. Das ist keine Vorgehensweise zum Unterdrücken von Tests in einer Anwendung. Die Kontrollsession endet regulär.

Die originalen Avalonia-Klassen werden verwendet, keine Reflection und kein Zugriff auf private Dispatcher-Felder. `ProbeEntry` interponiert bewusst vor Windowing-Initialisierung. Andere Ursachen sowie das tatsächliche Timing in einer eigenen Testsuite bleiben offen.

Quellen: [Dispatcher.cs](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Base/Threading/Dispatcher.cs), [Dispatcher.MainLoop.cs](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Base/Threading/Dispatcher.MainLoop.cs), [HeadlessUnitTestSession](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Headless/Avalonia.Headless/HeadlessUnitTestSession.cs), [AppBuilder](https://github.com/AvaloniaUI/Avalonia/blob/11.3.9/src/Avalonia.Controls/AppBuilder.cs).
