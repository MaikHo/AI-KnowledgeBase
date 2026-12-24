# Parallel.ForEachAsync: Abschluss und abgekoppelte Arbeit

Voraussetzung: .NET 10 SDK. Keine externen Pakete oder Dienste.

```bash
dotnet restore Probe.csproj
dotnet build Probe.csproj -c Release --no-restore
dotnet run --project Probe.csproj -c Release --no-build --no-restore
```

Erwartete Ausgabe: zwei `PASS:`-Zeilen. Die erste Probe synchronisiert zwei Iterationen: Eine wirft eine Exception, die andere beobachtet Cancellation, bleibt aber bewusst bis zur Freigabe im Schleifenrumpf. Die zweite Probe ist absichtlicher API-Fehlgebrauch: Vier Kindaufgaben werden gestartet, ohne dass der Schleifenrumpf auf sie wartet. Der Aufrufer wartet anschließend explizit auf alle vier. Kein Prozess wird künstlich abgebrochen, kein Server wird angesprochen. Die Prüfungen verwenden Signale und einen Watchdog, keine zeitgetriebene Arbeitsplanung.
