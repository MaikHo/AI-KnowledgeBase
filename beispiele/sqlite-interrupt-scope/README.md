# SQLite: Verbindung unterbrechen und Transaktionsstatus abgleichen

Dieses Labor verwendet ausschließlich synthetische In-Memory-Datenbanken. Es zeigt, dass ein Interrupt keine für genau einen fachlichen Auftrag begrenzte Cancellation ist. Ein Leser bleibt bewusst nach der ersten Zeile offen; der DML-Fall nutzt eine deterministische SQL-Funktion, die beim zweiten Aufruf einen separaten Thread nur zum Unterbrechen der noch offenen Verbindung verwendet. Die Verbindung wird weder gleichzeitig geschlossen noch für andere konkurrierende Datenbankoperationen verwendet. Keine reale Anwendung, Last- oder Latenzmessung.

## Python

Python 3.12.16 mit SQLite 3.55.0, ohne zusätzliche Pakete. Aus diesem Verzeichnis:

```sh
python3 probe.py > python.txt
cmp expected.txt python.txt
```

Nicht mit `-O` starten, damit die Assertions aktiv bleiben. Versionsausgabe über stderr.

## C#

.NET SDK 10.0.404, Runtime 10.0.15, Linux x64; `Microsoft.Data.Sqlite` 10.0.15 und `SQLitePCLRaw` 2.1.13 aus dem Lockfile mit SQLite 3.53.3. Kein Connection Pooling, Transaktionssteuerung über explizites SQL, nativer Transaktionsstatus via `sqlite3_get_autocommit`. Das Labor zeigt nicht den Lebenszyklus eines .NET-`SqliteTransaction`-Objekts.

```sh
dotnet restore csharp/Probe.csproj --locked-mode
dotnet run --project csharp/Probe.csproj --no-restore -c Release > dotnet.txt
cmp expected.txt dotnet.txt
```

Zusätzlich zur Version erscheint auf stderr die nur für diesen Provider geprüfte Kontrolle `command-cancel: next=2`. `SqliteCommand.Cancel()` und expliziter nativer Interrupt sind hier nicht dasselbe.

## Erwartung und Grenze

- Idle-Interrupt: die nächste Abfrage liefert 100.
- Aktiver Cursor: getrennte Verbindung liefert 42; die neue und alte Anweisung derselben Verbindung erhalten Fehlercode 9; nach Beenden des Cursors ist die nächste Abfrage wieder möglich.
- SELECT-Interrupt: explizite Transaktion im geprüften Fall weiter aktiv; vorheriger Wert 7 kann nach explizitem COMMIT gelesen werden.
- DML-Interrupt: vorheriger uncommitteter Wert 8 und aktueller INSERT fehlen nach automatischem Rollback der Transaktion; bereits bestätigter Wert 7 bleibt.

Die gemeinsamen vier Standardausgaben wurden am 02.01.2027 in drei Durchläufen je Sprache byteidentisch bestätigt (SHA-256 `e5d9dad25e21f34b6a170e87b1e4d2be33bab0fc4f4e5748d71b8f5db047b43f`). Bei produktivem Einsatz muss der Host die Lebensdauer von Statement, Verbindung und Besitzer sichern und Rollback-/Ergebnisstatus nach tatsächlichem Abschluss prüfen. Es gibt keine Garantie für sofortigen Abbruch, keine Pooling-, Parallelitäts-, Crash- oder persistente Dateidatenbankprüfung. Kein Modellserver.
