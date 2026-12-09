---
title: "Modellvergleich: Fehlende Labels können das Ergebnis umkehren"
kind: guide
updated: 2026-12-09
tags: [dotnet, csharp, maschinelles-lernen, evaluation, selective-labels]
description: "Eine C#-Übung zeigt, warum ein scheinbarer Treffergewinn ohne Rückmeldungen nicht belastbar ist."
---

# Modellvergleich: Fehlende Labels können das Ergebnis umkehren

Eine Alarmregel soll durch ein Modell ersetzt werden. Unter den Fällen mit Rückmeldung erkennt das Modell vier Störungen mehr. Bei vollständigen Rückmeldungen hätte es in derselben synthetischen Gruppe aber drei Störungen **weniger** erkannt. Die Vorhersagen haben sich nicht geändert. Geändert hat sich nur, für welche Fälle ein Label vorliegt.

## Direkt ausprobieren

Mit Git und .NET 10 SDK. Der [C#-Versuch](../../beispiele/mlnet-klassifikation/SelectiveLabels.cs) braucht keine ML.NET-Pakete und trainiert kein Modell. Er wertet bereits vorgegebene Vorhersagen für dieselben synthetischen Fälle aus.

```sh
git clone https://github.com/MaikHo/AI-KnowledgeBase.git
cd AI-KnowledgeBase
dotnet run --file beispiele/mlnet-klassifikation/SelectiveLabels.cs
```

| Kohorte | Rückmeldungen | Alarme Regel / Modell | Mehr erkannte Störungen laut beobachteten Labels | Möglicher Bereich bei vollständigen Labels | Vollständige Wahrheit der Testdaten |
| --- | ---: | ---: | ---: | ---: | ---: |
| Bekannt | 46 von 53 | 28 / 30 | +3 | +1 bis +5 | +3 |
| Neu | 43 von 58 | 33 / 30 | +4 | −6 bis +6 | −3 |

## So kommt die Spanne zustande

- **Regel und Modell sind sich einig:** Auch ein bisher unbekanntes Label verändert den Unterschied ihrer Trefferzahlen für diesen Fall nicht.
- **Nur die Regel löst Alarm aus:** Falls es eine Störung war, sinkt der Vorsprung des Modells um einen Treffer.
- **Nur das Modell löst Alarm aus:** Falls es eine Störung war, steigt sein Vorsprung um einen Treffer.

In der neuen Kohorte fehlen zehn Rückmeldungen nach einem Alarm nur durch die Regel und zwei nach einem Alarm nur durch das Modell. Aus dem beobachteten +4 folgt daher: **4 − 10 = −6** im ungünstigsten und **4 + 2 = 6** im günstigsten Fall. Das Programm prüft diese Grenzen zusätzlich, indem es alle binären Belegungen der unbekannten Konfliktfälle durchgeht: 16 beziehungsweise 4.096 Belegungen. Die tatsächliche Differenz kennt es nur, weil die Daten synthetisch sind.

**Gegenprobe:** Ersetze in einer Kopie die Berechnung der `untergrenze` durch `var untergrenze = beobachtet;`. Starte die Kopie statt des Originals. Die Prüfung muss fehlschlagen: Der Abzug für fehlende Nur-Regel-Fälle fehlt.

**Erneut ausgeführt am 09.12.2026:** Linux x64, .NET SDK 10.0.404. Beide Kohorten lieferten die erwarteten Ergebnisse, die Gegenprobe schlug fehl.

## Was du vor einer Modellfreigabe prüfen kannst

1. **Rückmeldungen je Kohorte ausweisen.** Fehlende Labels nicht als „keine Störung“ zählen. Fälligkeit, tatsächliches Eintreffen und Ausfallgrund getrennt speichern.
2. **Konfliktfälle nachprüfen.** Für den Treffervergleich sind die Fälle am informativsten, in denen Regel und Modell verschieden entscheiden. Für absoluten Recall musst du auch Fälle prüfen, in denen beide still geblieben sind.
3. **Treffergewinn und Alarmaufwand getrennt bewerten.** Weniger Alarme beweisen keine geringere Fehlalarmrate. Wenn die Spanne einen Nachteil zulässt, reichen die beobachteten +4 nicht für die Freigabe. Ein positives Minimum allein ersetzt ebenfalls keine unabhängige Qualitätsprüfung.

Die Rechnung ist für gepaarte Entscheidungen über dieselben Fälle mit derselben fest definierten Zielgröße gedacht. Sie misst keinen künftigen Vorteil, ist kein Konfidenzintervall und sagt nicht, wie ein Alert den Ausgang selbst verändert hätte.

## Quellen

- [Lakkaraju et al., The Selective Labels Problem, KDD 2017](https://www.cs.cornell.edu/home/kleinber/kdd17-selective.pdf), Abstract und Einleitung, geprüft am 09.12.2026. Das Paper analysiert selektiv beobachtete Ergebnisse; die C#-Übung implementiert nicht das dort vorgeschlagene Verfahren.
- [Technisches Handbuch, Kapitel 11.5: Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) zur getrennten Prüfung von Ergebnissen und Fehlerklassen. [ML.NET-Grundlagen und weitere Versuche](mlnet-klassifikation.md).
