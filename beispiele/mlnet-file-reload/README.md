# ML.NET: echter Datei-Reload nach einem Ladefehler

Zwei isolierte .NET-10-Projekte verwenden denselben eigenen Test mit Microsoft.Extensions.ML 5.0.0 bzw. 6.0.0. Der Test erzeugt drei unterscheidbare synthetische ML.NET-Modelle mit CopyColumns, speichert sie als ZIP und verwendet den echten FileModelLoader/PredictionEnginePool über DI. Keine trainierten Gewichte, kein ONNX, keine produktiven Daten.

Vom Verzeichnis dieses Beispiels:

```sh
dotnet restore v5/Probe.csproj --locked-mode
dotnet run --project v5/Probe.csproj --no-restore -c Release -- 5
dotnet restore v6/Probe.csproj --locked-mode
dotnet run --project v6/Probe.csproj --no-restore -c Release -- 6
```

Der Argumentwert benennt das Paketprofil. Der Test wartet auf neue FileModelLoader-Logereignisse (103 = Fehler, 101 auf Debug-Level = abgeschlossen; der Informationslog verwendet ebenfalls 101 und zählt nicht als Abschluss). Die Ruheprüfung von 300 ms reduziert Überlappungen von Dateiereignissen, garantiert aber keine vollständige Ereignisabdeckung. Bei ausbleibendem erwarteten Ereignis scheitert der Versuch nach begrenztem Warten. Nach jedem Ereignis bewertet er die geladene Transformation über GetModel().Transform und zwei gleichzeitig ausgeliehene, unterschiedliche PredictionEngine-Objekte getrennt. Das neue DI-Objekt am Ende ist ein isolierter Kontrollpool, kein produktiver Live-Wechsel.

Erwartete Ausgaben: [5.0.0](expected-v5.txt) und [6.0.0](expected-v6.txt). Beide Locked-Release-Profile unter Linux x64 mit SDK 10.0.404 je zweimal bytegleich. Ohne Fehler stimmen Loader und Pool überein. Nach nicht ladbaren Bytes übernimmt der Loader zwei gültige Modelle, während der alte Pool weiterhin M1 liefert. Ein neuer Provider mit gespeicherter M3-Datei liefert M3. Keine automatische Wiederherstellung, keine parallele echte Predict-Ausführung, keine Lastmessung, keine atomare Dateiumbenennung und kein Windows-/macOS-Test. Alle Dateien entstehen ausschließlich in einem temporären Verzeichnis und werden am Ende entfernt.

[Fachartikel](../../wissen/dotnet/mlnet-onnx-serving-schema.md#praxisprobe-nach-dateiladefehler-kann-der-pool-alt-bleiben)

## Dateiersatz per Rename

Zusätzlicher Modus mit unveränderten Locked-Paketprofilen:

```sh
dotnet run --project v5/Probe.csproj --no-restore -c Release -- 5 rename
dotnet run --project v6/Probe.csproj --no-restore -c Release -- 6 rename
```

Das vollständige M2-ZIP entsteht vor Start des Loaders und eines separaten `FileSystemWatcher`. Der Watcher hat denselben Dateinamenfilter und bestätigt den Rename innerhalb des temporären Verzeichnisses. Nach dem beobachteten Rename läuft eine begrenzte Beobachtung von einer Sekunde; der Test erwartet kein Changed/Created und keine neuen Abschluss-/Fehlerlogs. Er prüft das M2-ZIP bytegenau und liest es zusätzlich unabhängig über `MLContext.Model.Load`. Loader und zwei getrennte Engine-Objekte liefern währenddessen M1. Die Positivkontrolle schreibt M3 in-place, wartet auf einen neuen Abschlusslog und erwartet anschließend M3 auf allen drei Pfaden. Bei anderem Verhalten scheitert der Versuch; es wird nicht als allgemeines Betriebssystemversprechen behandelt.

Referenzausgaben: [5.0.0 Rename](expected-v5-rename.txt), [6.0.0 Rename](expected-v6-rename.txt). .NET SDK 10.0.404 / Runtime 10.0.15, Linux x64; je zwei identische lokale Läufe am endgültigen Code, Release 0 Fehler/0 Warnungen; die bisherigen beiden Fehlerprofile stimmen weiterhin mit ihren Referenzen überein. Kein Test nativer Windows-/macOS-Watcher, kein Dateisystem-Crash oder Live-Umschalten eines laufenden Dienstes.

[Vertiefung im Fachartikel](../../wissen/dotnet/mlnet-onnx-serving-schema.md#praxisprobe-dateiersatz-ist-kein-bestätigter-modellreload).
