---
title: "AvaloniaUI: Headless-Tests als Feedback für Coding-Agenten"
kind: guide
updated: 2026-12-04
tags: [avalonia, dotnet, xunit, testing]
---

# AvaloniaUI: Headless-Tests als Feedback für Coding-Agenten

## Fakten

`Avalonia.Headless.XUnit` stellt eine Avalonia-Umgebung ohne sichtbares natives Fenster bereit. `[AvaloniaFact]` richtet den passenden UI-Thread ein. Die offizielle Anleitung zeigt simulierte Texteingabe und eine Assertion auf ein Steuerelement.

## Einordnung

Ein ViewModel-Test prüft etwa, ob die Auswahl das korrekte Objekt liefert. Ein Headless-Test prüft zusätzlich, ob die gebundene Ansicht das Ergebnis anzeigt. Beides ersetzt keinen macOS-Smoke-Test für native Menüs, Fokus, Zwischenablage oder die tatsächliche Darstellung. Für einen Coding-Agenten ist der kurze Headless-Lauf ein wiederholbares Signal, kein visueller Qualitätsnachweis.

## Praxischeck

Drei synthetische Aufgaben mit unterschiedlichen Zuständen verwenden, die zweite auswählen und im Detailbereich auf Titel und Status prüfen. Den Modelldienst durch eine deterministische Implementierung ersetzen; den Test bei ausgeschaltetem LLM-Server starten. Einen absichtlich falschen Binding-Pfad einbauen und sicherstellen, dass der Test rot wird. Pakete zur verwendeten Avalonia-Version passend pinnen und Lizenz der konkreten Abhängigkeiten prüfen.

## Quellen

- [Avalonia: Headless Testing with xUnit](https://docs.avaloniaui.net/docs/testing/headless-xunit)
- [Avalonia-Lizenz](https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md)
