# JSON-Vertrag: Strict-Optionen und eigene Konverter

Ein eigenständig ausführbares .NET-10-Beispiel, keine Modell- oder Netzwerkverbindung.

```sh
dotnet run --project beispiele/json-parsevalue-vertrag/Probe.csproj -c Release
```

Acht synthetische Eingaben werden mit vier Parse-Pfaden geprüft: vollständiges JsonDocument mit expliziter Duplikatablehnung, Strict-Deserialisierung als JsonElement, eigene Strict-Deserialisierung mit permissivem Converter sowie ParseValue direkt. Vier mehrdeutige Eingaben (Root, Escape-Alias, verschachteltes Objekt und Arrayelement) werden von den ersten beiden abgelehnt, in den letzten beiden akzeptiert. Gleichnamige Felder in getrennten Objekten, case-sensitive unterschiedliche Namen und eindeutige Erweiterungen werden akzeptiert. Das Beispiel prüft weder ein vollständiges Tool-Schema noch die Bedeutung, Berechtigung oder Eindeutigkeit fachlicher Identitäten. Der absichtlich permissive Converter ist eine Negativkontrolle und keine empfohlene Implementierung.

Geprüft am 25.12.2026 unter Linux x64, .NET SDK 10.0.404 / Runtime 10.0.15; 8/8 Sollfälle in zwei getrennten Ausführungen mit byteidentischen Ausgaben.

Primärquelle: [System.Text.Json, JsonDocument.ParseValue, .NET 10.0.15](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/System.Text.Json/src/System/Text/Json/Document/JsonDocument.Parse.cs#L434-L451). Die öffentliche Überladung setzt die Duplikatoption intern auf true. Der geprüfte strengere Pfad muss vor der Konvertierung des vollständigen, größenbegrenzten JSON-Dokuments angewandt werden.
