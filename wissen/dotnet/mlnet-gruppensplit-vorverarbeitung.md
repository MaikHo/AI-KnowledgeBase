---
title: "ML.NET: Ein Gruppensplit schützt nicht vor Datenleckage in der Vorverarbeitung"
kind: guide
updated: 2027-01-02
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

## Gruppentrennung ist keine Garantie für genau einen Testfold

Prüfe nicht nur, ob Training und Test **innerhalb** eines Folds getrennt sind. Zähle zusätzlich, wie oft jede Zeile über **alle** Testfolds ausgewertet wird. Für eine gewöhnliche Out-of-Fold-Auswertung soll jede erwartete Zeile genau einmal vorkommen. Sonst kann etwa eine Gruppe beim Zusammenführen der Vorhersagen doppelt zählen.

In [ML.NET 6.0.0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/DataLoadSave/DataOperationsCatalog.cs#L474-L503) sind beim Fold-Split beide Intervallgrenzen eingeschlossen. Die Prüfung mit drei synthetischen `float`-Gruppenschlüsseln `0`, `1` und `2` zeigt den Randfall: Die [Min-Max-Normalisierung der numerischen Split-Spalte](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/DataLoadSave/DataOperationsCatalog.cs#L576-L585) macht daraus `0`, `0.5` und `1`. Bei zwei Folds liegt `0.5` in beiden Testintervallen. Die Test-IDs sind `[0, 1]` und `[1, 2]`. Innerhalb beider Folds bleiben Training und Test getrennt. Bei fünf angeforderten Folds sind im selben Datensatz zwei Testfolds leer.

Der [Quellstand von scikit-learn 1.9.0](https://github.com/scikit-learn/scikit-learn/blob/77def0ed6e3beab57244885d2a584470e96c103d/sklearn/model_selection/_split.py#L612-L658) ordnet bei `GroupKFold` jede Gruppe genau einem Testfold zu und weist mehr Folds als vorhandene Gruppen zurück. Das bedeutet nicht, dass die Folds gleich groß sind oder jede Klasse überall vertreten ist. Wenn C# und Python denselben Versuch vergleichen sollen, speichere eine gemeinsame Zuordnung von stabiler Gruppen-ID zu Fold. Prüfe getrennt: keine Gruppenüberschneidung pro Fold, genau eine Testzuordnung pro erwarteter Zeile, keine leeren Folds und bei Klassifikation die Klassenverteilung. Bei wiederholter Cross-Validation gilt die Prüfung auf Einmaligkeit innerhalb **einer** Wiederholung.

**Prüfumfang 20.12.2026:** Öffentlicher API-Aufruf `MLContext.Data.CrossValidationSplit` mit ML.NET 6.0.0 unter Linux und .NET 10.0.404, drei künstliche Zeilen, zwei bzw. fünf Folds. Kein Training oder Metrikvergleich. Python-Verhalten nur anhand des Quellstands geprüft, nicht ausgeführt. Der Randfall betrifft hier numerische Split-Schlüssel; der Textschlüssel im obigen Normalisierungslabor und dessen Werte 99 und 1 bleiben davon getrennt.

## Praxisprobe: Ein Missing-Indikator ist kein Finite-Value-Gate

Beim Fit einer Imputation (Ersetzen fehlender Werte) ist nicht nur die Fold-Zuordnung wichtig. Welche Werte als Grundlage der Statistik gelten und welche Werte beim späteren Transform ersetzt werden, sind zwei verschiedene Verträge. In ML.NET 5.0.0 und 6.0.0 ignoriert die Mean-Statistik NaN und beide Unendlichkeiten; der Missing-Indikator und der Ersetzungstransform betrachten bei `Single` dagegen nur NaN als fehlend.

Das [reproduzierbare Labor](../../beispiele/mlnet-imputation-finite/README.md) fittet einen neuen `IndicateMissingValues`-/`ReplaceMissingValues(Mean)`-Transform pro Trainingsprofil. Der Test bleibt getrennt und übergibt immer `[NaN, +Infinity, -Infinity, 0, 100]`. Die folgende Tabelle zeigt tatsächliche ML.NET-Ergebnisse beider gesperrter Paketstände:

| Training | Finite Trainingswerte | Ersatz für NaN im Test | +Infinity / -Infinity nach Transform |
| --- | ---: | ---: | --- |
| 0, 6, NaN, +Inf, -Inf | 2 | 3 | unverändert |
| NaN, +Inf, -Inf | 0 | 0 | unverändert |
| 0, 0 | 2 | 0 | unverändert |
| 2, 6 | 2 | 4 | unverändert |

Der Missing-Indikator liefert jeweils `[true, false, false, false, false]`. Die eigene Prüfung `float.IsFinite` nach dem Transform ergibt `[true, false, false, true, true]`. Der Testwert 100 bleibt 100 und fließt nicht in den Fit ein. Im zusätzlichen zweispaltigen Vektorprofil mit `imputeBySlot: true` ergibt die Ersetzung zweier NaN-Werte `[4, 0]`: Der zweite Slot besitzt keine endlichen Trainingswerte. Bei Eingabe `[+Infinity, -Infinity]` bleiben auch dort beide Werte unverändert.

Der gepinnte Originalcode [MeanStatDouble in ML.NET 6.0.0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Transforms/MissingValueReplacingUtils.cs#L419-L496) schließt nichtendliche Werte aus, berücksichtigt echte Nullen im Nenner und gibt bei ausschließlich nichtendlichen Werten 0 zurück (Warnpfad im Quellcode, nicht im Versuch abgefangen). Die [NA-Prädikate](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Data/Conversion.cs#L766-L772) erkennen dagegen NaN; der [skalare Ersetzungsgetter](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Transforms/MissingValueReplacing.cs#L642-L658) verwendet dieses Prädikat. Der [Indikator](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Transforms/MissingValueIndicatorTransformer.cs#L253-L267) nutzt es ebenfalls. Diese vier Dateien sind in [ML.NET 5.0.0 (efefa92f)](https://github.com/dotnet/machinelearning/tree/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.ML.Transforms) byteidentisch.

**Fachlicher Abnahmepunkt:** Prüfe den Bestand zulässiger Trainingswerte pro Merkmal bzw. Slot, bevor das Modell gefittet wird. Entscheide ausdrücklich, ob NaN als fehlend behandelt und ersetzt werden darf und welche anderen nichtendlichen Werte abzuweisen sind. Ein numerischer Ersatz von 0 bei fehlenden finiten Werten ist kein Beleg für einen trainierten Mittelwert von 0. Prüfe anschließend die tatsächliche numerische Gültigkeit des transformierten Eingangs, bevor ein Modell oder Evaluator ihn erhält. Die unabhängige [Python-Referenz](../../beispiele/mlnet-imputation-finite/contract.py) verwendet eine strengere Beispiel-Policy: Fit ohne endliche Werte wird abgelehnt, NaN darf bei belegtem Mittelwert ersetzt werden, Infinity wird abgewiesen. Sie ist keine Aussage über das Verhalten einer Python-ML-Bibliothek.

**Prüfumfang 02.01.2027:** Linux x64, .NET SDK 10.0.404, Runtime 10.0.15, ML.NET 5.0.0 und 6.0.0 (Locked Restore, Build 0 Warnungen / 0 Fehler), fünf tatsächliche Profile je Stand mit drei byteidentischen Wiederholungen; Python 3.12.16 vier eigene Policy-Profile dreimal identisch. Kein Klassifikatortraining, keine ONNX-, produktive Datensatz-, Last- oder Plattformabnahme. [Handbuch 11.5 Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) stimmt mit separaten harten Prüfbedingungen und vergleichbaren Datensätzen überein; kein konkreter Korrekturbedarf.

## Quellen

- [ML.NET v6.0.0: CrossValidateTrain fittet den Estimator pro Fold](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/TrainCatalog.cs#L89-L114).
- [scikit-learn 1.9: Data leakage bei der Vorverarbeitung](https://scikit-learn.org/1.9/common_pitfalls.html#data-leakage).
