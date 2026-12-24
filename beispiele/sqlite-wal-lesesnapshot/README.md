# SQLite-WAL-Labor: Lesesnapshot und Checkpoint

In diesem Ordner mit Python 3.12 und .NET 10:

```sh
python3 probe.py
dotnet restore --locked-mode
dotnet run -c Release --no-restore
```

Der erste Restore kann NuGet-Zugriff benötigen. Die Ausführung startet keine Netzwerkdienste. Erwartet: partieller PASSIVE-Checkpoint bei gehaltenem Snapshot, Busy für TRUNCATE, erfolgreicher TRUNCATE nach Freigabe. Die ausgegebene native SQLite-Version kann sich je Plattform und Python-Build unterscheiden.

## Ergänzende Busy-Timeout-Probe

```sh
python3 busy_timeout_probe.py
dotnet restore --locked-mode
dotnet run -c Release --no-restore -- --busy-timeout
```

Beide Programme halten eine synthetische Schreibsperre, vergleichen `busy_timeout=0` und `1800` ms, lesen das konfigurierte Budget zurück und messen nur den konkurrierenden UPDATE-Call. .NET verwendet zusätzlich einen einsekündigen CommandTimeout. Erwartet: `SQLITE_BUSY` in beiden Fällen, unveränderte Daten während der Sperre und erfolgreicher Schreibzugriff nach dem Rollback. Die Zeitwerte werden ausgegeben, nicht als universeller Echtzeit-Grenzwert erzwungen. Keine Netzwerk- oder Modellzugriffe bei der Ausführung; nur eigene temporäre Dateien. Die Paketversion bleibt unverändert. Drei Läufe pro Sprache am 24.12.2026, siehe [Artikel](../../wissen/dotnet/sqlite-wal-checkpoint-und-lesesnapshot.md#folgeprobe-zwei-sperrwartebudgets-sind-keine-gemeinsame-frist).
