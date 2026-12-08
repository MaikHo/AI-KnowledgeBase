# Avalonia Headless: Layout und gerenderte Pixel getrennt prüfen

Mit .NET SDK 10.0.404 auf Linux x86_64 ausgeführt. Avalonia 11.3.9 und xUnit v2.9.3 sind in Projekt bzw. Lockfile gepinnt. Keine native Sitzung und kein Modell erforderlich. Beim ursprünglichen Lauf kamen Pakete ausschließlich aus dem vorhandenen lokalen Cache; dessen Locked Restore war **kein** aktuelles NuGet-Sicherheitsaudit. Avalonia-Buildtelemetrie für die Probe explizit deaktiviert (keine Buildlizenz konfiguriert).

~~~sh
export AVALONIA_TELEMETRY_OPTOUT=1
dotnet restore --locked-mode
dotnet test -c Release --no-restore -warnaserror
FAKE_DRAWING=1 dotnet test -c Release --no-build
# Erwartet: Exitcode 1, genau der Pixeltest rot (Rot erwartet, Blau gelesen).
MUTATE_COLOR=1 dotnet test -c Release --no-build
dotnet test -c Release --no-build
~~~

Ergebnis in Reihenfolge: 2/2, 2/2, 1/2 mit erwarteter roter Kontrolle, 2/2 nach Rückkehr. Im Stub-Modus prüft der zweite Test ausdrücklich nur, dass der öffentliche Frame-Getter die Ausgabe nicht unterstützt. Der eigentliche Pixeltest vergleicht ein Pixel im Inneren, keine Schrift und keine Fensterdekoration.

[Lernnotiz und versionierte Primärquellen](../../wissen/dotnet/avalonia-headless.md#praxisprobe-ein-grüner-layouttest-belegt-noch-keine-pixel). Keine Aussage zu anderen Avalonia-Versionen, nativer Bedienbarkeit, GPU, Windows/macOS oder Produktionssicherheit.
