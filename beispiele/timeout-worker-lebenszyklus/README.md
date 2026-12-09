# Labor: Wartefrist vs. tatsächliches Worker-Ende

Aus diesem Ordner, .NET 10 SDK und Python 3.12. Keine externen Abhängigkeiten:

```sh
mkdir -p empty
dotnet restore --source "$PWD/empty"
dotnet build -c Release --no-restore
dotnet bin/Release/net10.0/DeadlineProbe.dll > csharp.txt
python3 probe.py > python.txt
diff -u csharp.txt python.txt
```

Drei Ausgaben erwartet: Deadline und Cancellation des Wartenden lassen den Worker zunächst offen; nach Freigabe des Gates erzielt er je genau einen In-Memory-Effekt. Cancellation des Owners beendet den kooperativen Worker ohne Effekt. Eine echte externe Wirkung und ihr Abgleich werden nicht simuliert.
