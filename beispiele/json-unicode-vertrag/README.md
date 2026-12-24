# JSON-Vertrag: Unicode-Textwerte
Reproduzierbare Gegenprobe mit synthetischen Zeichenketten, ohne Provider, Netz oder Datenbank.

## Ausführung
Im Beispielverzeichnis:

```sh
dotnet run -c Release
python unicode_probe.py
```

.NET SDK 10.0.404 und CPython 3.12.16 wurden auf Linux verwendet. Keine zusätzlichen Pakete. Beide Programme sollen 5/5 ausgeben und mit Exitcode 0 enden. Der .NET-Serializer verwendet Strict-Optionen; der DOM-Parser lehnt auch doppelte Namen ab. Beide Prüfungen prüfen danach strikt den dekodierten Feldwert. Ein isoliertes Surrogat wird vom .NET-Writer ersetzt und von Python mit ASCII-Escapes erhalten. Die explizite Feldprüfung lehnt es in beiden Fällen ab. U+FFFD selbst und gültige Unicode-Zeichen bleiben erlaubt. Das ist keine Modellmessung oder Berechtigungsprüfung.
