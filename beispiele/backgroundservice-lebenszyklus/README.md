# .NET 10: BackgroundService-Start und Ende

Vier deterministische Lebenszyklus-Prüfungen mit dem echten .NET-Host und
`BackgroundService`, ohne Modellserver, zusätzliche NuGet-Pakete oder
Benutzerdaten. Voraussetzungen: .NET 10 SDK und dessen ASP.NET Core Shared
Framework (FrameworkReference). Vom Repository-Stamm:

```sh
dotnet restore beispiele/backgroundservice-lebenszyklus
dotnet build beispiele/backgroundservice-lebenszyklus --no-restore -c Release
dotnet run --project beispiele/backgroundservice-lebenszyklus --no-build -c Release
```

Erwartet werden vier Zeilen (Exitcode 0):

```text
1 host-started != worker-ready; cooperative stop observed
2 awaited StartAsync initialization gates host startup
3 canceled shutdown-wait returned; actual worker finished only after release
4 expired wait token did not preempt a synchronous cancellation callback
```

| Fall | Kontrollpunkt |
| --- | --- |
| 1: echter Generic Host | `ApplicationStarted` ist gesetzt, bevor ein synchroner Initialisierungsschritt in `ExecuteAsync` freigegeben wird. Nach Freigabe und kooperativem Stop endet auch die echte ExecuteTask. |
| 2: echter Generic Host | Ein bewusst vor `base.StartAsync` erwarteter Initialisierungsschritt hält StartTask und ApplicationStarted zurück; nach Freigabe startet der Host. |
| 3: BackgroundService direkt | StopAsync mit bereits abgebrochenem Wartetoken beendet seine Warteaufgabe; der Worker hat Cancellation gesehen, ist aber noch am Test-Gate blockiert. |
| 4: BackgroundService direkt | Ein absichtlich blockierter synchroner Cancellation-Callback muss zunächst zurückkehren, obwohl das Shutdown-Wartetoken schon abgebrochen ist. Erst das andere Gate beendet die eigentliche Worker-Task. |

Die absichtlich blockierenden Synchronaufrufe und unkooperativen Worker sind
Gegenfälle, keine Empfehlung für Produktivcode. Die 10 Sekunden sind ausschließlich
eine Schutzfrist des Tests; die Reihenfolge wird durch TaskCompletionSource-Gates
kontrolliert. Der bereits abgebrochene Token ersetzt hier die unzuverlässige
Messung eines verstrichenen realen Zeitbudgets. Kein Prozesskill, kein externer
Worker, kein Provider- oder Absturz-Nachweis. .NET 9 wurde nur im Quellcode
verglichen. Tatsächlich ausgeführt: Linux x64, SDK 10.0.404 / Shared Runtime
10.0.15, Release-Build 0 Warnungen / 0 Fehler, vier Fälle in drei Läufen.
