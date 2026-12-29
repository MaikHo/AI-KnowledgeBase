# Dateisperre und Pfadbindung unter Linux

Zwei isolierte Diagnosen, keine Sperr- oder Speicherbibliothek. Die Programme
erzeugen eigene synthetische Dateien mit den Texten ORIGINAL und EXTERNAL und
räumen nur ihre eigenen Lauf-Fixtures auf. Keine echten Projektdateien verwenden.
Linux x64, ext4, Kernel 6.18.64, .NET SDK 10.0.404 / Runtime 10.0.15 und
Python 3.12.16; auf anderen Dateisystemen oder OS keine gleichen Ergebnisse
voraussetzen. Für die .NET-Probe muss die normale optionale .NET-Dateisperre
aktiv sein. Keine privilegierten Aktionen, Modelle, Pakete oder Netzwerkzugriffe.

## Ausführen

Aus diesem Verzeichnis auf einem normalen beschreibbaren Dateisystem:

```sh
python3 probe.py
export DOTNET_SYSTEM_IO_DISABLEFILELOCKING=0
dotnet build csharp --configuration Release
dotnet run --project csharp --configuration Release --no-build -- "$PWD"
```

Der Python-Test braucht einen Kernel und ein Dateisystem, die reguläre
F_SETLEASE-Write-Leases erlauben; eine abgewiesene Lease ist kein positiver
Nachweis. Die C#-Probe nutzt Python nur für die bewusst nicht kooperierenden
Kindoperationen und startet für den kooperierenden Fall einen zweiten
.NET-Prozess über den von dotnet run erstellten Apphost. Es werden beide
Ausgabestreams gelesen; es handelt sich ausschließlich um kleine kontrollierte
Diagnoseausgaben, nicht um einen allgemeinen Prozessrunner.

Die erwarteten Ergebnisse dieser gemessenen Umgebung stehen in
[result-python.json](result-python.json) und [result-csharp.json](result-csharp.json).
Ein anderes Ergebnis oder ein Fehler wird nicht als Erfolg gewertet.
Die JSON-Ausgabe enthält keine Pfade, Nutzer- oder System-IDs.
Für die Python-Probe keine optimierte Python-Ausführung verwenden, da die
Prüforakel mittels assert ausgedrückt sind.

C#: zweite kooperierende .NET-Öffnung IOException, rohes Open liest ORIGINAL;
Hardlink, Rename und Replace funktionieren trotz FileShare.None.
Python: nichtblockierendes rohes Open EAGAIN mit Break-Zielwert F_RDLCK;
Hardlink, Rename, Replace funktionieren jeweils mit weiter bestehender
F_WRLCK-Anzeige. Die Lease wird vor einer erneuten Pfadlesung gelöst.

Weder Probe beweist sichere exklusive Originaldatei-Mutation, einen
atomaren Compare-and-swap oder Stromausfallsicherheit. Keine
Übertragung der Beobachtung auf macOS, Windows, Netzwerkdateisysteme,
andere Runtimeversionen oder Live-Anwendungen.
