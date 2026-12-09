# SQLite-WAL-Labor: Lesesnapshot und Checkpoint

In diesem Ordner mit Python 3.12 und .NET 10:

```sh
python3 probe.py
dotnet restore --locked-mode
dotnet run -c Release --no-restore
```

Der erste Restore kann NuGet-Zugriff benötigen. Die Ausführung startet keine Netzwerkdienste. Erwartet: partieller PASSIVE-Checkpoint bei gehaltenem Snapshot, Busy für TRUNCATE, erfolgreicher TRUNCATE nach Freigabe. Die ausgegebene native SQLite-Version kann sich je Plattform und Python-Build unterscheiden.
