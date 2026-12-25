# JSON-Vertrag: Schlüssel und gebundene Eigenschaften

Sechs synthetische Eingaben, keine Providerverbindung und keine Fremdpakete.

```sh
dotnet run --project beispiele/json-namensbindung/Probe.csproj -c Release
python beispiele/json-namensbindung/probe.py
```

Der C#-Lauf vergleicht ein strikt geparstes DOM, Strict, Strict mit case-insensitiver Bindung, Web-Defaults und Web mit expliziter Duplikat- sowie Unmapped-Member-Ablehnung. Die Ausgabe trennt Syntax und tatsächliche Bindung an einen Record. Die Python-Variante vergleicht exakte Schlüsselduplikate vor der Dictionary-Bildung mit einem kleinen expliziten Feldvertrag (`Model`, String, keine zusätzlichen Schlüssel). Sie ist kein allgemeiner Schema-Validator.

Linux x64, SDK 10.0.404 / Runtime 10.0.15 und CPython 3.12.16: jeweils 6/6 in zwei Läufen mit byteidentischen Ausgaben. `Web` alleine akzeptiert die beiden Case-Alias-Fälle und übernimmt den letzten Wert. Die beiden strikten case-insensitiven DTO-Pfade lehnen beide Alias-Fälle ab; ein einzelner case-insensitiver Alias bleibt zulässig. Keine Aussage über andere Converter oder Serializer-Versionen.

Für echte Tool-Verträge vor dem Parsen Eingabegröße und Tiefe begrenzen, exakte beabsichtigte Namensbindung festlegen und Schema, Werte, Scope sowie Zielwirkung separat prüfen.

Originalquellen:
- [.NET 10.0.15: Defaults](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/System.Text.Json/src/System/Text/Json/Serialization/JsonSerializerOptions.cs#L174-L186)
- [.NET 10.0.15: Parameterbindung](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/System.Text.Json/src/System/Text/Json/Serialization/Converters/Object/ObjectWithParameterizedConstructorConverter.cs#L623-L635)
- [.NET 10.0.15: Eigenschaften als gelesen markieren](https://github.com/dotnet/runtime/blob/v10.0.15/src/libraries/System.Text.Json/src/System/Text/Json/Serialization/ReadStackFrame.cs#L131-L145)
- [RFC 8259 § 4](https://www.rfc-editor.org/rfc/rfc8259#section-4)
