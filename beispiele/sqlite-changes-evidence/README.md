# SQLite-Zeilenzähler als Diagnose, nicht als Abschlussbeleg

Diese Probe verwendet sechs separate temporäre SQLite-Dateien mit jeweils zwei
unabhängigen Verbindungen. A enthält einen synthetischen Task mit Zustandswert
pending, eine Audit-Tabelle und einen AFTER-UPDATE-Trigger. Eine einfache View
mit INSTEAD-OF-UPDATE-Trigger führt Änderungen an die Task-Tabelle weiter.
B liest jeweils den für sie sichtbaren Zustand und die Anzahl persistierter
Audit-Einträge. C# deaktiviert Pooling; Python verwendet explicit autocommit
(isolation_level=None) und öffnet die Rollback-Transaktion ausdrücklich.
Keine parallelen Threads, keine externen Effekte, kein Modell.

## Ausführung

Mit Python 3.12 und .NET 10 aus diesem Verzeichnis:

```sh
python3 probe.py > python.txt
dotnet restore csharp --locked-mode
dotnet build csharp --no-restore -c Release -warnaserror
dotnet run --project csharp --no-build --no-restore -c Release > csharp.txt
diff -u expected.txt python.txt
diff -u expected.txt csharp.txt
```

Die native SQLite-Version steht separat auf stderr. Die gemeinsame Sollausgabe
bezieht sich auf die tatsächlichen Python- und C#-Assertions. A/B zeigen
Zustand/Audit-Zeilen, affected den nativen Adapterrückgabewert und total-delta
den Zuwachs seit unmittelbar vor dem Statement. Der Rollback wird separat
geprüft, nicht als neuer DML-Befehl gezählt. Der Wiederholungsfall prüft die
zweite bedingte Änderung nach einem ersten erfolgreichen Claim.

Geprüft unter Linux x64 am 02.01.2027: Python 3.12.16/SQLite 3.55.0,
Microsoft.Data.Sqlite 10.0.15/SQLitePCLRaw 2.1.13/SQLite 3.53.3,
.NET SDK 10.0.404/Runtime 10.0.15. Die Probe belegt weder physische
Schreibzugriffe oder fsync noch Multi-Host-, Trigger-Sicherheits-,
Autorisierungs-, externe Wirkungs- oder Exactly-once-Garantien.

[Ergebnisse, Geltungsbereich und Quellen](../../wissen/agentic/sqlite-claim-erst-nach-commit.md#praxisprobe-ein-zeilenzähler-ist-kein-zustandsnachweis).
