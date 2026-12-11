---
title: "ML.NET: Ein Gruppensplit schützt nicht vor Datenleckage in der Vorverarbeitung"
kind: guide
updated: 2026-12-11
tags: [dotnet, mlnet, cross-validation, data-leakage, testing]
description: "Ein ML.NET-Labor zeigt, wie ein vorab gefitteter Normalisierer einen zurückgehaltenen Testwert einfließen lässt."
---

# ML.NET: Ein Gruppensplit schützt nicht vor Datenleckage in der Vorverarbeitung

Keine Gruppe steht gleichzeitig in Training und Test. Trotzdem kennt die Vorverarbeitung einen Testwert, den der Trainingsfold nie gesehen hat. Das passiert, wenn der Normalisierer vor der Cross-Validation mit **allen** Daten gefittet wird.

## Direkt ausprobieren

Mit Git und .NET SDK 10.0.404. Der erste Restore braucht Zugang zu NuGet oder einen vollständigen Paketcache. Das [Labor](../../beispiele/mlnet-fold-vorverarbeitung/README.md) erzeugt seine Daten selbst und lädt kein Modell herunter.

```sh
git clone https://github.com/MaikHo/AI-KnowledgeBase.git
cd AI-KnowledgeBase/beispiele/mlnet-fold-vorverarbeitung
dotnet restore --locked-mode
dotnet run -c Release --no-restore
```

Der Test verteilt 40 Gruppen à zwei Zeilen auf fünf Folds. Nur eine Gruppe enthält den Extremwert 100. In dem Fold, in dem diese Gruppe nur im Test vorkommt, liegen die Trainingswerte zwischen 1 und 2. Beide Varianten verwenden dieselben Testgruppen, unterscheiden sich aber darin, **wann** der Normalisierer gefittet wird.

| Variante | Woraus der Normalisierer seine Grenzen lernt | Normalisierter Testwert für 100 |
| --- | --- | ---: |
| Normalisierer ist Teil des Estimators, den `CrossValidate` pro Fold fittet. | Nur aus den Trainingswerten 1 bis 2. | `(100 − 1) / (2 − 1) = 99` |
| Normalisierer wird vorab global gefittet, danach folgt `CrossValidate`. | Aus allen Rohwerten, darunter bereits der spätere Testwert 100. | `(100 − 1) / (100 − 1) = 1` |

Die **99** ist hier kein Fehler. Mit `fixZero: false` wird in diesem Fall nicht auf den Trainingsbereich begrenzt. Die **1** ist auch kein Gütesiegel: Der Testwert hat den Maßstab, mit dem er bewertet wird, selbst mitbestimmt. Das Labor prüft den Wert aus dem tatsächlichen `ScoredHoldOutSet` und die Gruppenüberschneidung getrennt. Es misst keine Modellgüte.

**Erneut ausgeführt am 09.12.2026:** Linux x64, .NET SDK 10.0.404, ML.NET 6.0.0, Locked Restore. Fünf Folds, 40 Gruppen, 80 Testzeilen, null Gruppenüberschneidungen; die Messwerte sind 99 und 1 wie erwartet.

## Was du im eigenen Projekt prüfen kannst

1. **Gruppen trennen:** Dieselbe Maschine, derselbe Kunde oder derselbe Vorgang darf im jeweiligen Fold nicht gleichzeitig im Training und im Test landen, wenn genau diese Trennung dein Einsatzszenario abbildet.
2. **Lernende Vorverarbeitung in den Fold legen:** Normalisierung, gelernte Imputation und datenabhängige Merkmalsauswahl ausschließlich aus den Trainingsdaten fitten. Anschließend den trainierten Transform auf die Testdaten anwenden. Vorab fest definierte Einheitenumrechnungen sind etwas anderes als aus den Testdaten gelernte Parameter.
3. **Zwei Prüfungen behalten:** Eine für die Gruppenaufteilung und eine für die Herkunft der Vorverarbeitungsparameter. Ein Extremwert, den nur der Testfold enthält, macht einen versehentlichen globalen Fit sichtbar.

Der Gruppenschlüssel steuert in der Übung nur die Aufteilung; er geht nicht als Modellmerkmal ein. Ein zeitlicher Stichtag und ein unangetastetes Abschlussholdout bleiben zusätzliche Prüfungen. Danach lohnt sich die getrennte Frage, [ob fehlende Rückmeldungen den Modellvergleich verzerren](selektive-labels-modellvergleich.md).

## CrossValidate schützt nur den übergebenen Estimator

**Quellenprüfung und Abgleich mit dem Laborcode, 11.12.2026 (ML.NET 6.0.0).** `CrossValidateTrain` fittet den Estimator auf dem Trainingsanteil jedes Folds und wendet das Ergebnis auf dessen Testanteil an. Das [Labor](../../beispiele/mlnet-fold-vorverarbeitung/Program.cs) ruft tatsächlich zweimal `ml.Regression.CrossValidate` auf, einmal mit lernender Vorverarbeitung in der Pipeline und einmal mit einem bereits global gefitteten Transformer. Es vergleicht die ausgewerteten Gruppen und Rohwerte zusätzlich mit der separaten Split-Liste. Die Rechenwerte oben stammen aus dem dokumentierten Lauf vom 09.12.; in dieser Nachprüfung wurde nichts erneut ausgeführt.

**Split-Schlüssel und Modellmerkmale trennen.** Der [ML.NET-Quellcode](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/DataLoadSave/DataOperationsCatalog.cs#L523-L585) behandelt einen Textschlüssel wie im Labor als Hash-Eingabe. Für einen numerischen `Single`- oder `Double`-Schlüssel passt er vor der Aufteilung hingegen einen Min-Max-Transform für die **Split-Spalte** an. Das ist nicht der Normalisierer für die Merkmale und kein Nachweis für eine Leckage in der Modellpipeline. Ein numerischer Schlüssel oder ein Seed ersetzt aber weder den Nachweis der Gruppenbelegung noch einen zeitlichen Stichtag. In Python erfüllen [`GroupKFold`](https://scikit-learn.org/1.9/modules/generated/sklearn.model_selection.GroupKFold.html) und [`Pipeline`](https://scikit-learn.org/1.9/common_pitfalls.html#data-leakage) die beiden Rollen getrennt; mit derselben Gruppenliste sind noch keine identischen Folds in beiden Bibliotheken garantiert.

**Nicht geprüft:** Verschachtelte Hyperparametersuche, zeitliche Generalisierung und Modellgüte. Für einen fairen Vergleich zwischen C# und Python dieselbe feste Fold-Zuordnung verwenden und vor dem Fit prüfen. Das [Handbuch zur Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) ordnet ein, warum vergleichbare Prüfbedingungen entscheidend sind.

## Quellen

- [ML.NET v6.0.0: CrossValidateTrain fittet den Estimator pro Fold](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/TrainCatalog.cs#L89-L114).
- [scikit-learn 1.9: Data leakage bei der Vorverarbeitung](https://scikit-learn.org/1.9/common_pitfalls.html#data-leakage).
