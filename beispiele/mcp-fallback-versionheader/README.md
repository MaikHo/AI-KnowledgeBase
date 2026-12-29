# MCP: Versionsheader beim Wechsel von Discovery zu Initialize

Dieses kleine Labor stellt zwei echte C# SDK-Versionen demselben künstlichen HTTP-Gegenüber gegenüber. Das eigene `HttpMessageHandler`-Objekt fängt jeden HTTP-Request im Speicher ab. Es werden keine Netzwerkverbindungen hergestellt; die Adresse `fixture.invalid` ist nur ein Platzhalter.

Voraussetzung: .NET SDK 10 (geprüft 10.0.404), Internet für den einmaligen NuGet-Restore. Die beiden Projekte teilen eine Programmdatei, pinnen aber unabhängige Paketgraphen. Keine Modell- oder Zugangsdaten.

```sh
set -e
cd beispiele/mcp-fallback-versionheader
for d in old new; do
  dotnet restore "$d/Probe.csproj" --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all
  dotnet build "$d/Probe.csproj" -c Release --no-restore -warnaserror
  dotnet run --project "$d/Probe.csproj" -c Release --no-build -- "$d" > "$d/beobachtet.txt"
  diff -u "$d/erwartet.txt" "$d/beobachtet.txt" || exit 1
done
```

Drei Profile pro Version: automatische Aushandlung mit strengem oder tolerantem Gegenüber, expliziter Legacy-Pin mit strengem Gegenüber. Die alte strikte Ablehnung ist Teil des erwarteten Ergebnisses und kein Fehler des Labors. Ein fehlender oder passender Header ist im künstlichen Handshake zulässig; ein Widerspruch wird nur im strikten Testprofil abgelehnt. Der Code prüft die tatsächliche Anzahl von Discovery und Initialize, die Header-/Body-Werte und das Verbindungsergebnis. Er akzeptiert die negative Verbindung nur als `McpProtocolException` nach belegter künstlicher Ablehnung.

[Old: 2.4.1](old/erwartet.txt) · [New: 2.5.0](new/erwartet.txt) · [Versionsvergleich, Quellen und Grenzen](../../wissen/mcp/protokollverhandlung-und-transporte.md#praxisprobe-ein-gecachter-versionsheader-kann-den-legacy-handshake-stören)

Keine Aussage über TCP, TLS, Proxy, Fremdserver, Authentifizierung oder fachliche Toolausführung. Paketlizenzen/Abhängigkeiten sind nicht Gegenstand dieses Versuchs.
