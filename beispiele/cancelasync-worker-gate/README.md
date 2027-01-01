# CancelAsync und das tatsächliche Ende eines Workers

Mit .NET 10 aus dem Repository-Hauptverzeichnis (keine weiteren Pakete):

```sh
dotnet restore beispiele/cancelasync-worker-gate/Probe.csproj --locked-mode
dotnet run --project beispiele/cancelasync-worker-gate/Probe.csproj --no-restore -c Release
```

Die Ausgabe muss `expected.txt` entsprechen. Drei Profile: blockierter registrierter Callback und wiederholtes CancelAsync (inklusive später Registrierung), ein werfender und ein normaler Callback, kein registrierter Callback. Der synthetische Worker wartet auf ein eigenes Gate und beobachtet erst danach das abgebrochene Token. Der Test gibt Gates auch beim Fehler frei. Zehn Sekunden sind nur eine Diagnose-Watchdog-Grenze, keine gemessene Latenz und kein rückwirkender Abbruch des Workers. Kein externer Prozess, kein Modell, keine Ressourcenmessung, keine Race-/Dispose-/allgemeine Nebenläufigkeitsgarantie. Python besitzt keinen identischen CancellationTokenSource-Vertrag; der bisherige separate Vergleich in `../timeout-worker-lebenszyklus` bleibt erhalten.
