# .NET Agent Framework: erneute Tool-Auswahl gegen fachlichen Widerruf

Dieses isolierte Konsolenbeispiel verwendet das tatsächlich veröffentlichte Paket `Microsoft.Agents.AI` 1.29.0 mit einem synthetischen `IChatClient`. Es braucht keinen Modellserver und keine Zugangsdaten. Die fünf Fälle unterscheiden die aktuelle automatische Freigabeeinstufung der Tools vom tatsächlichen fachlichen Recht im Adapter. Das Programm führt keine externe Aktion aus; In-Memory-Zähler stehen für die ausgeführte Zielwirkung.

Voraussetzung: .NET SDK 10 (geprüft 10.0.404). NuGet-Restore benötigt Zugriff auf den offiziellen Paketfeed; der Lauf selbst verwendet nur die künstliche Antwort. Aus diesem Ordner starten:

```bash
dotnet restore --locked-mode
dotnet run --no-restore -c Release
```

Erwartete letzte Ausgabe: `5/5 cases passed`. Der Fall `SameNameReplacement` bestätigt absichtlich eine Wirkung des Ersatztools mit gleicher, weiterhin automatisch freigegebener Registrierung. `HostRevoked` bestätigt, dass der eigene Funktionsadapter einen Widerruf fachlich abfangen kann, ohne die Tool-Liste zu ändern. Der explizit abgelehnte zweite Aufruf hat in allen fünf Fällen keine Wirkung.

Ausgeführter Nachweis vom 24.12.2026: 5/5 Fälle dreimal (zweimal nach Locked Restore). Keine Streaming-, Modell-, persistierte Session- oder Produktionsprüfung. Der Versuch behauptet keine atomare Transaktion zwischen Policy-Abfrage und späterer externer Wirkung. `packages.lock.json` fixiert die tatsächlichen NuGet-Abhängigkeiten; keine Aussage über eine fremde Produktinstallation oder vollständige Auslieferungslizenz, da keine Binärdateien mitgeliefert werden.

[Artikel mit Quellen und Ergebnissen](../../wissen/dotnet/agent-framework-tool-aufrufe-und-freigaben.md)
