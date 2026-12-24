# Testanwendung unter Avalonia Headless prüfen

Synthetische C#-Probe zu Avalonia 11.3.9, xUnit 2.9.3 und .NET 10. Das bereits gesperrte Paketprofil des benachbarten Render-Beispiels wird wiederverwendet; ein Skia-Pixellauf ist hier nicht Teil der Prüfung.

Die beiden Tests arbeiten mit getrennten App-Instanzen. Jeder prüft den Anwendungstyp, eine Ressource im ursprünglichen Zustand, einen funktionsfähigen Run Loop und den tatsächlich generierten ersten ListBox-Container. Anschließend verändert er die Ressource. Der zweite Test darf weder dieselbe App-Instanz noch die veränderte Ressource erhalten.

```sh
dotnet restore --locked-mode
dotnet test -c Release --no-restore
# Negativkontrolle: beide Tests müssen am Anwendungstyp scheitern.
dotnet test -c Release --no-restore -p:OmitTestApp=true
# Registrierung wieder einschalten:
dotnet test -c Release --no-restore
```

Am 24.12.2026 unter Linux x64 mit SDK 10.0.404 ausgeführt: 2/2, 0/2 (erwartet: ProbeApp, tatsächlich: Avalonia.Application), wieder 2/2. Das Beispiel prüft weder native Bedienung noch die Ursache eines sporadischen Dispatcher-Fehlers. Es weist die Wirkung der Test-App-Registrierung und die Isolation in diesem konkreten Testpaket nach.
