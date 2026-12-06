---
title: "AvaloniaUI: Headless-Tests als Feedback für Coding-Agenten"
kind: guide
updated: 2026-12-06
tags: [avalonia, dotnet, xunit, testing]
---

# AvaloniaUI: Headless-Tests als Feedback für Coding-Agenten

## Fakten

`Avalonia.Headless.XUnit` stellt eine Avalonia-Umgebung ohne sichtbares natives Fenster bereit. `[AvaloniaFact]` richtet den passenden UI-Thread ein. Die offizielle Anleitung zeigt simulierte Texteingabe und eine Assertion auf ein Steuerelement.

## Einordnung

Ein ViewModel-Test prüft etwa, ob die Auswahl das korrekte Objekt liefert. Ein Headless-Test prüft zusätzlich, ob die gebundene Ansicht das Ergebnis anzeigt. Beides ersetzt keinen macOS-Smoke-Test für native Menüs, Fokus, Zwischenablage oder die tatsächliche Darstellung. Für einen Coding-Agenten ist der kurze Headless-Lauf ein wiederholbares Signal, kein visueller Qualitätsnachweis.

## Praxischeck

Drei synthetische Aufgaben mit unterschiedlichen Zuständen verwenden, die zweite auswählen und im Detailbereich auf Titel und Status prüfen. Den Modelldienst durch eine deterministische Implementierung ersetzen; den Test bei ausgeschaltetem LLM-Server starten. Einen absichtlich falschen Binding-Pfad einbauen und sicherstellen, dass der Test rot wird. Pakete zur verwendeten Avalonia-Version passend pinnen und Lizenz der konkreten Abhängigkeiten prüfen.


## Praxisprobe: Getter korrekt, Anzeige trotzdem falsch

**Ausgeführt am 06.12.2026:** identischer synthetischer C#-Testquelltext auf Linux x86_64 mit .NET SDK 10.0.404. Zwei gepinnte Profile: [Avalonia.Headless.XUnit 11.3.9](https://www.nuget.org/packages/Avalonia.Headless.XUnit/11.3.9) mit xUnit 2.9.3 und [Avalonia.Headless.XUnit 12.2.1](https://www.nuget.org/packages/Avalonia.Headless.XUnit/12.2.1) mit xUnit v3 3.2.2. Jeweils passende FluentTheme-Version. Ein sprachneutraler Zustand berechnet „1 Treffer“ bzw. „1 result“; nur der UI-Test liest einen tatsächlich gebundenen `TextBlock.Text` nach DE → EN → DE und Dispatcher-Verarbeitung.

| Versuch | 11.3.9 / xUnit v2 | 12.2.1 / xUnit v3 |
| --- | --- | --- |
| Getter und gebundene Anzeige, mit Benachrichtigung | 2/2 bestanden | 2/2 bestanden |
| Nur `PropertyChanged` für den Anzeigenwert unterdrückt | Getter grün, Anzeige blieb deutsch | Getter grün, Anzeige blieb deutsch |
| Benachrichtigung wieder aktiv | 2/2 bestanden | 2/2 bestanden |

Der erste Versuch, nur die Avalonia-Pakete auf 12.2.1 zu ändern und xUnit v2 beizubehalten, scheiterte beim Build mit **CS0433**: `FactAttribute` war in v2- und v3-Assemblies vorhanden. Das Manifest von 12.2.1 verlangt `xunit.v3.extensibility.core` 3.2.2. Das getestete neue Profil ersetzt v2 durch `xunit.v3` und setzt `OutputType=Exe`; das alte bleibt unverändert. Kein Beleg, dass jede Avalonia-12-Version oder jedes bestehende Testprojekt genau denselben Paketfehler hat. [xUnit-Migrationshinweise](https://xunit.net/docs/getting-started/v3/migration).

**Anwendung:** Den Getter separat testen, aber bei Binding- oder Lokalisierungsfehlern auch die sichtbare Property am Control prüfen. Den Rotor für Rot/Grün an der Benachrichtigung ansetzen, nicht den erwarteten Text ändern. Das konkretisiert die Negativprobe aus [Handbuch Kap. 9.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md). Kein Modell, keine native GUI, keine visuellen, Fokus- oder Accessibility-Prüfungen; auch kein Migrationsnachweis für eine vollständige Anwendung.

[Fixture und Lockfiles](../../beispiele/avalonia-statusbindung/StatusBindingTests.cs). Die Verzeichnisse `old` und `new` verwenden dieselbe Quelldatei:

~~~sh
cd beispiele/avalonia-statusbindung
dotnet restore old/Probe.csproj --locked-mode
dotnet test old/Probe.csproj -c Release --no-restore
dotnet restore new/Probe.csproj --locked-mode
dotnet test new/Probe.csproj -c Release --no-restore
# Absichtlich rot: genau ein Test scheitert, der Getter bleibt grün.
DROP_STATUS_NOTIFICATION=1 dotnet test new/Probe.csproj -c Release --no-build
~~~

## Quellen

- [Avalonia: Headless Testing with xUnit](https://docs.avaloniaui.net/docs/testing/headless-xunit)
- [Avalonia-Lizenz](https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md)
