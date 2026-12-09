# Dispatcher-Publikationsgrenze

[Begründung und Befunde](../../wissen/dotnet/dispatcher-abbruch-und-veraltete-ergebnisse.md). Die drei Fälle haben keine künstlichen Wartezeiten und öffnen kein Fenster. C# benötigt .NET 10 und Avalonia 11.3.9; Python benötigt 3.12 und keine externen Bibliotheken.

```sh
export DOTNET_CLI_TELEMETRY_OPTOUT=1 AVALONIA_TELEMETRY_OPTOUT=1
dotnet restore DispatcherProbe.csproj
dotnet build DispatcherProbe.csproj --no-restore -c Release
dotnet bin/Release/net10.0/DispatcherProbe.dll > avalonia.txt
python3 probe.py > python.txt
cmp avalonia.txt python.txt
```

Der dokumentierte Lauf verwendete eine leere lokale Paketquelle mit bereits vorhandenem Paketcache; Neu-Restore braucht eine erlaubte Quelle. Negativkontrolle in Kopien: den ersten Generationsvergleich in C# und den Vergleich in der Python-Publikationsfunktion entfernen, dann muss `publish-generation-gate` fehlschlagen. Änderungen danach zurücknehmen.
