---
title: "Machine Learning in C#: Ein Klassifikator mit ML.NET"
kind: guide
updated: 2027-01-02
tags: [dotnet, csharp, machine-learning, mlnet, classification, evaluation]
---

# Machine Learning in C#: Ein Klassifikator mit ML.NET

**Kurzurteil:** Für strukturierte Daten und ein klar definiertes Ziel würde ich in C# mit einem kleinen ML.NET-Modell anfangen. Wenn eine fachliche Regel das Ergebnis schon zuverlässig bestimmt, bleibt die Regel einfacher. Das Modell in diesem Labor liefert einen **Prüfhinweis**, keine Freigabe und keinen automatischen Eingriff.

## Was wird gelernt?

Eine fiktive Testjob-Überwachung entscheidet, ob ein Job vor der Ausführung besondere Aufmerksamkeit braucht. Eingaben: Anzahl der geänderten Dateien, bisherige Wiederholungen und Wartezeit. Das Label ist der spätere Störfall. Im Labor erzeugt ein Seed 2.000 synthetische Zeilen aus einer bekannten probabilistischen Beziehung. Die letzte Phase hat absichtlich eine höhere Grundrate. Keine echten Jobdaten, kein LLM, keine Cloud.

Die ML.NET-Pipeline bündelt drei Merkmale in `Features`, normalisiert sie und trainiert logistische Regression mit SDCA. **Nur** auf den ersten 1.200 Zeilen wird gefittet, einschließlich Normalisierung. Auf den nächsten 400 wird die Alarmgrenze gewählt; die letzten 400 werden erst danach ausgewertet. Das ist eine zeitlich geordnete Simulation, kein Nachweis echter Produktdrift.

- **Training:** Parameter lernen. Bei realen Jobs nur Daten verwenden, die zum Entscheidungszeitpunkt schon vorlagen. Wiederholungen, die erst nach dem Störfall bekannt sind, wären Data Leakage.
- **Validierung:** Grenzwerte von 0,05 bis 0,95 in 0,05er-Schritten prüfen. Unter den Kandidaten mit mindestens 45 % Precision und 15 Hinweisen den höchsten Recall wählen, bei Gleichstand höhere Precision, dann höhere Schwelle. Falls keiner genügt, kein Modellartefakt erzeugen.
- **Abschlusstest:** Die eingefrorene Schwelle genau einmal auf dem Test verwenden. Nicht nach Blick auf diesen Test weiter optimieren; für einen weiteren Auswahlzyklus ist ein neues, unangetastetes Holdout nötig. Bei wiederholten Jobs für dieselbe Anlage, denselben Kunden oder Auftrag zusätzlich Gruppen sauber trennen.

## Ausgeführtes Labor

[Projektdatei](../../beispiele/mlnet-klassifikation/MlNetLabor.csproj) · [C#-Quellcode](../../beispiele/mlnet-klassifikation/Program.cs) · [NuGet-Abhängigkeitslock](../../beispiele/mlnet-klassifikation/packages.lock.json).

```sh
cd beispiele/mlnet-klassifikation
dotnet restore --locked-mode
dotnet run -c Release --no-restore -- trainieren ./ausgabe-labor
dotnet run -c Release --no-restore -- vorhersagen ./ausgabe-labor
```

Der Artefaktordner muss für die erste Ausführung neu oder leer sein. Für den nächsten Trainingslauf einen neuen Ordner verwenden. NuGet wird zum erstmaligen Restore gebraucht; Training und Inferenz laufen lokal. `modell.zip` enthält die Pipeline inklusive Vorverarbeitung. `entscheidung.json` enthält die eingefrorene Schwelle, Schemafassung und SHA-256 des ZIPs. Das schützt beim Laden vor einem versehentlichen Mischen der Dateien, nicht vor einem Angreifer, der beide austauschen kann. Lade nur vertrauenswürdige Modelle. Für verlässliche Veröffentlichung in einem Mehrprozessbetrieb wäre ein atomarer Wechsel des aktiven Modellstands nötig; diese CLI setzt einen kooperativen Einzelbenutzer voraus.

**Gemessen am 05.12.2026:** .NET SDK 10.0.404, `Microsoft.ML` 5.0.0, Linux x64/CPU. Die Validierung wählte **0,30** (17 Treffer, 18 Fehlalarme, Precision 48,6 %, Recall 36,2 %). Der spätere Test enthielt 73 Störfälle:

| Methode auf denselben 400 Testfällen | Treffer | Fehlalarme | Übersehene Störfälle | Precision | Recall | Accuracy |
|---|---:|---:|---:|---:|---:|---:|
| Immer negativ: nie warnen | 0 | 0 | 73 | nicht definiert | 0 % | 81,8 % |
| ML.NET, Referenzschwelle 0,50 | 11 | 6 | 62 | 64,7 % | 15,1 % | 83,0 % |
| ML.NET, gewählte Schwelle 0,30 | 26 | 18 | 47 | 59,1 % | 35,6 % | 83,8 % |

Test-AUPRC = 0,497; ROC-AUC = 0,806. Der Abfall der Precision bei niedrigerer Schwelle ist hier der Preis für mehr gefundene Störfälle. Die meisten Störfälle werden weiterhin verpasst. **Für die Entscheidung interessanter als Accuracy:** 15 zusätzliche Treffer kosteten auf diesem Test 12 zusätzliche Fehlalarme. Ob sich das lohnt, hängt vom Prüfaufwand und der Folge eines versäumten Störfalls ab. Bei „nie warnen“ ist Precision mathematisch undefiniert; die kleine CLI verwendet dafür den numerischen Platzhalter 0.

Ein separater Prozess lud das Modell und meldete für zwei synthetische Proben 0,013 (kein Prüfhinweis) und 0,770 (Prüfhinweis). Im zweiten Lauf blieben Schwelle und gerundete Testmetriken gleich (auffälliger Score 0,773). Ein dritter Lauf nach der kleinen Änderung an der CLI-Fehlerbehandlung, mit unverändertem Lernverfahren und Seed, wählte ebenfalls 0,30, fand aber 29 statt 26 Störfälle und meldete 23 statt 18 Fehlalarme (auffälliger Score 0,804). In beiden Wiederholungen blieb die Einstufung der zwei Beispiele gleich. Die Ursache der Abweichung wurde nicht isoliert; der Seed allein ist keine Garantie für identische Modelle oder Metriken. Für Vergleiche Laufzeit, Parallelität und Wiederholungen mit erfassen. Überschreiben des Artefaktordners und Laden eines nachträglich veränderten Modells wurden abgewiesen. Das zeigt den Aufrufpfad, keine externe Kalibrierung. Die Resultate sind weder ein Vergleich mehrerer Lernverfahren noch erwartbare Betriebstrefferquoten. Keine GPU-, macOS- oder Windows-Ausführung in dieser Stichprobe.

## Folgeversuch: Schlägt das Modell eine einfache Fachregel?

Die Vergleichsregel sammelt zwei Punkte für mindestens zwei Wiederholungen und je einen Punkt für mindestens 18 geänderte Dateien bzw. zwölf Minuten Wartezeit. Von den vier möglichen Schwellen wählte die explorative Validierung Schwelle 3 anhand der bestehenden Auswahlregel (mindestens 45 % Precision und 15 Hinweise, höchster Recall). Das vereinfacht sich zu:

```csharp
z.ErneuteVersuche >= 2 && (z.Dateien >= 18 || z.QueueMinuten >= 12)
```

Der ursprüngliche Suchlauf war eine JavaScript-Rekonstruktion. Die **eingefrorene Regel** wurde danach in derselben C#-Anwendung verifiziert: 17 Treffer und 18 Fehlalarme in der Validierung, 24 Treffer und 19 Fehlalarme im bereits bekannten Test. Die zweite Zahl bleibt explorativ und ist nicht der neue Abnahmebeleg.

**Neuer Test, vor der Auswertung festgelegt:** 400 weitere synthetische Zeilen mit unabhängigem Seed `20261206` aus derselben verschobenen Verteilung wie der bisherige Test. Training und Validierung bleiben unverändert (Seed `20261205`, 1.200 bzw. 400 Zeilen). Die Regel war fest, das Modell wählte seinen Grenzwert ausschließlich auf der Validierung. Vergleich auf denselben Zeilen und mit 59 Störfällen. Der Modelllauf für die Haupttabelle verwendete einen Thread, 50 SDCA-Iterationen und keine vorzeitige Konvergenzprüfung.

| Ansatz auf dem neuen Test | Hinweise | Treffer | Fehlalarme | Übersehen | Precision | Recall |
|---|---:|---:|---:|---:|---:|---:|
| Fachregel | 37 | 15 | 22 | 44 | 40,5 % | 25,4 % |
| ML.NET, Schwelle 0,30 | 35 | 18 | 17 | 41 | 51,4 % | 30,5 % |

Die Modelle warnen nicht immer bei denselben Jobs. **Nur die Regel** fand 2 Störfälle und erzeugte 8 Fehlalarme; **nur ML.NET** fand 5 Störfälle und erzeugte 3 Fehlalarme. Netto also drei zusätzliche Treffer und fünf weniger Fehlalarme bei zwei weniger Hinweisen. Aber: Beide Ansätze übersehen die meisten Störfälle. Die Zahlen stammen aus einem kleinen synthetischen Test, nicht aus echten Jobs oder einem Nachweis für zuverlässig bessere Betriebsqualität.

**Praxisentscheidung:** Die Regel als verständliche Baseline behalten, das Modell als Kandidat für einen Schattenbetrieb auf echten, zeitlich getrennten Daten behandeln. Dort vorab festlegen, wie viel zusätzlicher Prüfaufwand und wie viele verpasste Fälle tragbar sind. Weder Regel noch Modell sollten auf Grundlage dieses Labors autonom Freigaben erteilen oder verhindern.

### Gleicher Seed, andere Parallelität

Mit .NET SDK 10.0.404 und ML.NET 5.0.0 unter Linux x64 auf CPU wurden je fünf frische Prozesse gestartet. In diesem Teil änderte sich nur die Anzahl der SDCA-Threads (1 oder 4); Seed, Daten, Merkmale, 50 Iterationen und deaktivierte Konvergenzprüfung blieben gleich. Ausgegeben werden SHA-256 der geordneten Scores und der Entscheidungen, nicht Hashes der Modell-ZIP-Datei:

| Threads | Unterschiedliche Score-Vektoren aus 5 Läufen | Unterschiedliche Entscheidungsvektoren | Befund |
|---|---:|---:|---|
| 1 | 1 | 1 | Alle fünf Wiederholungen gleich in dieser Umgebung. |
| 4 | 5 | 2 | Immer 18 Treffer, aber je nach Lauf 18 oder 19 Fehlalarme. Die Schwelle blieb 0,30. |

ML.NET beschreibt diesen Teil von SDCA als lock-freie Parallelverarbeitung ohne Determinismusgarantie. Die kontrollierte Probe zeigt eine Auswirkung in diesem Setup, aber keine plattformübergreifende Determinismusgarantie für einen Thread. Regressionstests können deshalb einen seriellen Referenzlauf nutzen, für parallele Produktion sind Toleranzen und fachliche Abnahmekriterien sinnvoller als identische Bytes.

```sh
cd beispiele/mlnet-klassifikation
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet run -c Release --no-build -- vergleichen 1
dotnet run -c Release --no-build -- vergleichen 4
```

Für die Wiederholbarkeit jeden Aufruf in einem frischen Prozess wiederholen. Die ursprünglichen Befehle `trainieren` und `vorhersagen` bleiben davon getrennt.

## Welches Werkzeug wofür?

| Ziel | Mein Einstieg |
|---|---|
| Eigene tabellarische Daten in C# trainieren | **ML.NET.** Mit einem erklärbaren Baseline-Vergleich beginnen. Erst bei Bedarf weitere Trainer oder Modellkomplexität hinzufügen. |
| Bereits trainiertes Modell in einer .NET-App ausführen | **ONNX Runtime** prüfen. Das Exportformat allein garantiert keine Gleichheit: Vorverarbeitung, Eingabeschema, Operatoren und Vorhersagen gegen Referenzfälle testen. |
| Tiefes Netz in C# selbst trainieren und kontrollieren | **TorchSharp** untersuchen, wenn Tensoren, Gradienten und Modellarchitektur selbst Teil der Aufgabe sind. Native LibTorch-Abhängigkeiten machen Setup und Paketverteilung aufwändiger. |

**Übertrag auf Avalonia oder einen Orchestrator:** Modellartefakt getrennt vom UI- und Workflow-Code versionieren. Die App zeigt einen Score oder Hinweis; die Anwendung entscheidet, welche Folgeaktion fachlich zulässig ist. Die serielle Demo nutzt `PredictionEngine`, die laut Microsoft **nicht threadsicher** ist. Für Batchverarbeitung `Transform` einsetzen; für konkurrierende Einzelanfragen einen getrennten, dafür vorgesehenen Pool bzw. Instanzen mit klarer Lebensdauer prüfen. Beim nächsten Praxisfall zuerst eine Fachregel als zweite Baseline definieren, dann Fehlalarme, übersehene Fälle und Latenz gemeinsam auswerten.

## Folgeversuch: Gruppen-Leakage trotz zufälliger Teststichprobe

**Frage:** Misst ein zufälliger Zeilensplit die Leistung auf bisher unbekannten Gruppen, etwa neuen Anlagen oder wiederkehrenden Aufträgen? Nein. Der Split muss zur zukünftigen Entscheidung passen.

**Versuch:** 40 künstliche Gruppen mit je 20 Zeilen, ein festes binäres Label je Gruppe (abwechselnd positiv/negativ). Zwei ML.NET-Splits mit Testanteil 0,30 und Seed 17: einmal zeilenweise, einmal mit `samplingKeyColumnName: nameof(Row.Group)`. Ein absichtlich naiver C#-Lookup merkt sich pro Trainingsgruppe das Label; bei unbekannter Gruppe sagt er negativ. Es trainiert **kein** ML.NET-Modell; ML.NET führt nur die beiden Splits durch. Der Lookup ist eine Sonde für Datenüberlappung, kein brauchbarer Klassifikator.

[Ausführbarer Quellcode](../../beispiele/mlnet-klassifikation/GruppenSplit.cs), [Dependencies](../../beispiele/mlnet-klassifikation/packages.lock.json):

```sh
cd beispiele/mlnet-klassifikation
dotnet restore --locked-mode
dotnet run -c Release --no-restore -- gruppen-split
```

**Gemessen am 06.12.2026:** Linux x64/CPU, .NET SDK 10.0.404, ML.NET 5.0.0. Release-Build mit Warnungen als Fehler war sauber; zwei Läufe lieferten identische Ausgabe. Testdaten rein synthetisch, kein Modellserver oder externe Daten.

| Split | Train-/Testzeilen | Geteilte Gruppen | Testzeilen aus bekannten Gruppen | Richtige Vorhersagen des Lookups |
|---|---:|---:|---:|---:|
| Zufällige Zeilen | 559 / 241 | 40 | 241 | 241/241 (100 %) |
| Ganzer Gruppenblock | 520 / 280 | 0 | 0 | 160/280 (57,1 %) |

Bei Gruppentrennung lagen alle 120 positiven Testfälle daneben, weil der Lookup nur noch „negativ“ sagen konnte. Die Testbestände und Grundraten unterscheiden sich: Der Abstand ist kein kausaler Vergleich zweier Modelle, sondern belegt, dass eine scheinbar perfekte Messung von wiedererkannten Gruppen abhängen kann. 0,30 ist ein angestrebter Anteil; bei ganzen Gruppen ergaben sich in diesem Lauf tatsächlich 35 %. Beide Splits enthielten Tage 0–19 sowohl im Training als auch im Test. **Gruppen-Trennung ist keine Zeit-Trennung.**

**Architekturregel:** Entscheide zuerst, was im Betrieb „neu“ heißt. Neue Gruppen brauchen einen Gruppensplit mit überprüfter Schnittmenge null. Zukünftige Fälle brauchen einen fest dokumentierten Zeitstichtag und Merkmalsstände, die zum Entscheidungszeitpunkt verfügbar waren. Sollen beide Anforderungen gelten, wähle den Holdout explizit nach Gruppen *und* Zeit; dokumentiere, wie Gruppen behandelt werden, die den Stichtag überqueren. Normalisierung, Feature-Auswahl und Schwelle nur in den dafür vorgesehenen Trainings- bzw. Validierungsdaten lernen. Vor dem Modellvergleich Gruppenüberlappung, Zeitintervalle, Zielanteil und Baseline protokollieren. Gruppenschlüssel für den Split nicht automatisch als Modellmerkmal übernehmen.

- **Primärquellen:** [ML.NET TrainTestSplit](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.dataoperationscatalog.traintestsplit), [Implementierung v5.0.0](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.ML.Data/DataLoadSave/DataOperationsCatalog.cs).
- **Handbuchbezug:** [Kapitel 11.5 Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) trennt Entwicklungs- und Abnahmedaten. Analoger Prüfpunkt für Agent-Evals: Varianten derselben Aufgabe oder desselben Repositories nicht als unabhängige Holdout-Fälle zählen.

### Eine numerische Gruppen-ID kann den Testsatz verzerren (11.12.2026)

In ML.NET 5.0.0 behandelt `TrainTestSplit` die Spalte je nach Datentyp anders. Textschlüssel werden gehasht, `Single` und `Double` dagegen vor dem Split per Min-Max normalisiert. Der Testfilter nimmt den unteren Bereich bis zur gewählten Grenze. Bei Gleitkomma-IDs kann deshalb ein großer Ausreißer fast alle übrigen Schlüssel in den Testsatz drücken. Quellen: [Wertebereich des Testfilters](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.ML.Data/DataLoadSave/DataOperationsCatalog.cs#L417-L435), [Datentyp-Zweige](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.ML.Data/DataLoadSave/DataOperationsCatalog.cs#L555-L585).

**Synthetische Gegenprobe:** Mit ML.NET 5.0.0, .NET SDK 10.0.404 und Linux x64 je vier Zeilen für die IDs 0–15 sowie 10.000 erzeugen. Dieselben 68 Zeilen mit `testFraction: 0.25` und `seed: 17` splitten: einmal mit dem Textschlüssel `$"G{k:D5}"`, einmal mit demselben `k` als `float`. Im Testsatz und Trainingssatz Zeilen und die Schnittmenge der ursprünglichen Gruppen zählen. Locked Restore, strikter Release-Build und zwei frische Aufrufe mit identischer Ausgabe bestanden; kein Modell trainiert.

| Sampling-Key | Training | Test | Gruppenschnittmenge |
| --- | ---: | ---: | ---: |
| `string` | 48 | 20 | 0 |
| `float` | 4 | 64 | 0 |

Nur die Gruppe mit ID 10.000 blieb beim Float-Split im Training. Damit ist eine Gruppenschnittmenge von null zwar nötig, aber kein ausreichender Nachweis für eine brauchbare Aufteilung. Für beliebige numerisch aussehende IDs eine kanonische Text-ID oder explizit vorab zugewiesene Gruppen-Folds verwenden; danach tatsächliche Gruppengröße, Zielanteil und Zeitraum prüfen. Text-Hashing garantiert keine exakten Zeilen- oder Klassenanteile. Für Modellvergleiche dieselben festgehaltenen Fälle und Folds verwenden, wie im [Handbuch zur Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) empfohlen.

### Python und C# auf denselben Gruppen vergleichen

**Quellenstand 13.12.2026:** [ML.NET 5.0.0](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.ML.Data/DataLoadSave/DataOperationsCatalog.cs) teilt beim `CrossValidationSplit` Werte einer gemeinsamen Sampling-Key-Spalte demselben Testfold zu. Bei [scikit-learn 1.10, GroupShuffleSplit](https://scikit-learn.org/1.10/modules/generated/sklearn.model_selection.GroupShuffleSplit.html) bezieht sich `test_size` auf Gruppen, nicht auf Zeilen. Die Gruppen sind innerhalb eines Splits getrennt; über mehrere zufällige Splits hinweg können dieselben Gruppen erneut im Test auftauchen. Gleiche Seeds oder nominelle Testanteile sind daher kein Beleg für gleiche Fälle oder unabhängige Wiederholungen.

**Empfehlung für einen gepaarten Vergleich:** Eine versionierte CSV mit `GroupId,FoldId` aus demselben Datensnapshot festlegen. C# und Python lesen diese Zuordnung und trainieren je Fold nur auf dessen Trainingsgruppen. Vor dem Modellstart in beiden Sprachen dieselben Testfall-IDs und Zielhäufigkeiten vergleichen; auf Mindestzahl positiver Fälle pro Fold achten. Ist eine Gruppe in mehreren Folds eingetragen, soll die Vorprüfung abbrechen. Für einen Zeitvergleich Zeitstichtag und Label-Reife zusätzlich festhalten. Das setzt den gepaarten Vergleich aus [Handbuch 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) für Gruppendaten konkret um. Quellenprüfung und Vorschlag, kein neuer Modelllauf.

## Folgeversuch: Zeit-Split ist noch kein Schutz vor spät verfügbaren Daten

**Frage:** Reicht ein chronologischer Holdout, wenn Daten nachträglich mit einer älteren Ereigniszeit eingetragen werden? Nein. Entscheidend ist auch, wann genau dieser Merkmalswert tatsächlich abrufbar war.

**Versuch:** 60 künstliche Tagesfälle mit fester Entscheidung um 12:00 UTC; die letzten 20 liegen ab **2026-02-10 12:00 UTC** im Holdout. Ein frühes Signal ist wirklich bekannt. Eine spätere Korrektur trägt eine Ereigniszeit fünf Minuten vor der Entscheidung, wird aber erst 70 Minuten danach verfügbar und enthält das synthetische Ergebnis. Verglichen wird jeweils die jüngste zulässige Version desselben Signals. Keine Anpassung einer Schwelle an den Holdout, kein ML-Training und keine externen Daten.

| Regel auf denselben 20 Testfällen | Treffer | Fehlalarme | Übersehen | Richtig negativ |
|---|---:|---:|---:|---:|
| Nie warnen | 0 | 0 | 5 | 15 |
| Nur nach Ereigniszeit filtern | 5 | 0 | 0 | 15 |
| Ereigniszeit **und** tatsächliche Verfügbarkeit filtern | 3 | 2 | 2 | 13 |

**Gemessen am 06.12.2026:** Linux x64, .NET SDK 10.0.404; Locked Restore und Release-Build mit Warnungen als Fehler bestanden, zwei frische Aufrufe bytegleich. Die 100 % Accuracy der mittleren Regel sind konstruiertes **Leakage**: Sie liest einen Wert, den die Software damals noch nicht hätte kennen können. Der Zeit-Split ist in beiden Zeilen derselbe; nur der Join ändert sich.

**Praxis:** Merkmale versionsgebunden nach Ereignis- und Verfügbarkeitszeit rekonstruieren. Bei Backfills und Korrekturen die alte sichtbare Version aufbewahren. Gleiche Zeitstempel im realen Datenmodell deterministisch mit einer Version oder Sequenz auflösen; in dieser Fixture gibt es keine Gleichstände. Fehlende Werte und kalte Starts separat zählen. Für historisch nicht rekonstruierbare Merkmale lieber auf eine saubere Baseline verzichten, als einen scheinbar perfekten Test zu melden. Das Beispiel prüft Auswahl und Zählung, nicht die Qualität realer Prognosen. [Microsoft: Point-in-time Join und Quellenverzögerung](https://learn.microsoft.com/en-us/azure/machine-learning/offline-retrieval-point-in-time-join-concepts).

[Quellcode](../../beispiele/mlnet-klassifikation/ZeitSplit.cs):

```sh
cd beispiele/mlnet-klassifikation
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet run -c Release --no-build -- zeit-split
```

## Folgeversuch: Zukunft für bekannte Gruppen ist kein Kaltstart

**Frage:** Soll das Modell für die nächste Woche bei bereits bekannten Gruppen funktionieren oder auch für eine Gruppe, deren Ergebnisse es nie gesehen hat? Diese zwei Fragen brauchen getrennte Testkohorten. Ein Zeit-Split beantwortet nicht automatisch beide. Ein Gruppen-Split allein verhindert dagegen nicht, dass die Trainingsdaten aus einer späteren Phase stammen.

**Synthetische Fixture:** Vier Gruppen A bis D, 60 Tage, eine Entscheidung je Gruppe und Tag. A und C haben absichtlich immer das positive, B und D das negative Label. Die Labels werden erst zwei Tage und eine Stunde nach der Entscheidung sichtbar. Stichtag ist **2026-02-10 12:00 UTC**. Trainiert wird die einfache Lookup-Regel nur auf vor dem Stichtag bekannten Labels der Gruppen A/B: 76 Fälle. Von den 160 zeitlich früheren Fällen sind acht Labels zum Fitzeitpunkt noch nicht bekannt, davon vier für A/B. Historische C/D-Zeilen sind in der Offline-Fixture vorhanden, werden aber für die Kaltstart-Simulation vollständig aus dem Training ausgeschlossen. Beide Holdouts enthalten je 40 spätere Fälle und 20 positive Labels. Die Frühsignal-Regel verwendet ein zum Entscheidungszeitpunkt bekanntes, synthetisches Signal ohne Gruppen-ID. Unbekannte IDs führen beim Lookup zu keiner Warnung.

| Zukunftskohorte und Regel | Treffer | Fehlalarme | Übersehen | Richtig negativ |
|---|---:|---:|---:|---:|
| A/B, bekannte Gruppen: Lookup | 20 | 0 | 0 | 20 |
| C/D, echter Holdout neuer Gruppen: Lookup | 0 | 0 | 20 | 20 |
| Dieselben C/D, aber C/D-Historie im Training: Lookup | 20 | 0 | 0 | 20 |
| C/D, echter Holdout: Frühsignal | 10 | 10 | 10 | 10 |

**Einordnung:** Die dritte Zeile ist zulässig für *bekannte* Gruppen und ein falscher Nachweis für Kaltstart. Die letzte Zeile ist nicht „das bessere Modell“: Sie findet zehn statt null Störungen, kostet aber zehn Fehlalarme bei derselben Accuracy von 50 %. Welche Regel passt, hängt vom fachlichen Fehlerpreis ab. Die statischen Labels sind eine bewusst einfache Fixture, keine Aussage über Produktionsdaten, ML.NET-Trainer oder zeitlichen Drift.

**Praxis:** Zuerst Einsatzpopulation definieren, dann Gruppe, Zeit und die Verfügbarkeit des Labels am Fitstichtag getrennt prüfen. Ein notwendiger Gap hängt vom Labelhorizont und der Datenverzögerung ab. Merkmale zusätzlich as-of zur jeweils einzelnen Entscheidung rekonstruieren, wie im vorigen Versuch. Bei mehreren Zeitfenstern Regeln, Features und Schwellen nicht anhand der finalen Holdouts auswählen; Baselines auf denselben Fällen vergleichen. [GroupKFold](https://scikit-learn.org/1.9/modules/generated/sklearn.model_selection.GroupKFold.html) dokumentiert Gruppentrennung, [TimeSeriesSplit](https://scikit-learn.org/1.9/modules/generated/sklearn.model_selection.TimeSeriesSplit.html) Reihenfolge und Gap; beide sind hier nur methodische Referenzen. [Handbuch 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) empfiehlt gepaarte Vergleiche und getrennte Testdaten. Die Quellcodeprobe verwendet C#/.NET, kein Python und kein ML-Training.

**Ausführung am 07.12.2026:** Linux x64, .NET SDK 10.0.404. Locked Restore, Release-Build mit Warnungen als Fehler, zwei unabhängige Starts mit bytegleichen Ergebnissen. Beide bisherigen Split-Commands erneut ausgeführt. Lokale Mutation ließ die reservierten Gruppen in das Training; der Kohorten-/Zeit-Vertrag ging erwartungsgemäß rot. Nach Wiederherstellung erneuter Build und bytegleiche Ausgabe. Keine macOS-/Windows-Ausführung.

[Quellcode](../../beispiele/mlnet-klassifikation/GruppenZeitSplit.cs):

```sh
cd beispiele/mlnet-klassifikation
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet run -c Release --no-build -- gruppen-zeit-split
```

### Ein Zeilenabstand ersetzt keine Prüfung der Trainingslabels

Ein Zeit-Split beantwortet, welche **Entscheidungen** vor dem Testfenster liegen. Für das Training zählt außerdem, welche **Ergebnisse** bereits beim Fit vorlagen. Bei [`TimeSeriesSplit` in scikit-learn 1.6](https://scikit-learn.org/1.6/modules/generated/sklearn.model_selection.TimeSeriesSplit.html) ist `gap` eine Anzahl von Zeilen, keine Zeitdauer. Der Splitter prüft weder Zeitstempel noch den Zeitpunkt, zu dem ein Label bekannt wurde. Gleichmäßige Abstände sind laut Dokumentation Voraussetzung für über die Folds vergleichbare Zeitdauern. Die absichtlich unregelmäßige Folge hier demonstriert nur die Indexauswahl, nicht die Vergleichbarkeit von Metriken.

**Synthetische Probe:** G und H gehören ins Testfenster; Fit und Beginn des Testfensters liegen unmittelbar vor Tag 10. Das Beispiel lässt streng nur Labels von *vor* Tag 10 zu. `gap=1` entfernt F, obwohl dessen Label schon bekannt war. C bleibt allein durch den Split im Training, obwohl sein Label erst an Tag 12 eintrifft. Auch D bleibt zunächst drin: Dessen Label erscheint genau an Tag 10 und zählt in dieser Probe nicht mehr zum eingefrorenen Trainingsstand.

| Regel vor dem Fit | Trainingsfälle |
| --- | --- |
| Zeilenabstand allein, keine Prüfung der Label-Verfügbarkeit | A, B, C, D, E |
| Nur tatsächliche Label-Verfügbarkeit, kein zusätzlicher Zeilenabstand | A, B, E, F |
| Beides zusammen | A, B, E |

```python
from sklearn.model_selection import TimeSeriesSplit

# (ID, Tag der Entscheidung, Tag der Label-Verfügbarkeit)
rows = list(zip("ABCDEFGH", [1, 2, 3, 4, 7, 9, 10, 12],
                             [2, 3, 12, 10, 8, 9, 12, 14]))
train, test = list(TimeSeriesSplit(n_splits=2, test_size=2, gap=1)
                   .split(rows))[-1]
cutoff = rows[test[0]][1]
assert [rows[i][0] for i in train] == list("ABCDE")
assert [rows[i][0] for i in test] == list("GH")
assert [rows[i][0] for i in train if rows[i][2] < cutoff] == list("ABE")
assert [r[0] for r in rows if r[1] < cutoff and r[2] < cutoff] == list("ABEF")
```

**Praxis:** Setze in Python wie in .NET zuerst den Fit-Stichtag je Fold und filtere die Trainingsfälle nach der tatsächlichen Label-Verfügbarkeit. Wenn du zusätzlich Abstand wegen überlappender Beobachtungs- oder Label-Fenster brauchst, definiere ihn in der fachlich passenden Einheit und prüfe ihn separat. Ein Label-Stichtag ersetzt keinen solchen Abstand; ein Zeilenabstand ersetzt keinen Label-Stichtag. Lasse die Testfälle unverändert und dokumentiere separat, wann ihre Labels für das Scoring reif sind. Sind Label-Verfügbarkeit oder Reihenfolge an der Stichtagsgrenze unbekannt, ist der historische Trainingsstand nicht nachgewiesen.

**Prüfumfang (21.12.2026):** Acht synthetische Zeilen, vier Assertions mit scikit-learn 1.6.1. Kein Modell trainiert, keine Prognosequalität gemessen und kein ML.NET-Splitter ausgeführt.


## Folgeversuch: Schattenbetrieb nach Gruppen und Label-Reife bewerten

**Beobachtung:** Ein nahezu gleiches Gesamtergebnis verdeckt, dass das Modell im selben Versuch für bekannte Gruppen vier Störungen mehr und für neue Gruppen fünf weniger erkennt als die Fachregel. Direkt am Ende des Auswertungsfensters sieht sogar der Vergleich für die bekannten Gruppen anders aus: Einige positive Rückmeldungen fehlen zu diesem Zeitpunkt noch.

**Aufbau:** Das ML.NET-Labor simuliert 40 bereits gesehene und 20 strikt zurückgehaltene Gruppen, mit 1.200 Trainingsfällen (Wellen 0–29), 400 Validierungsfällen (35–44) und 720 späteren Beobachtungen (50–61). Ein Seed (1207) und eine bisher ungesehene Gruppe sind unterschiedliche Dinge. Die synthetische Wirkung der Queue-Wartezeit wird bei neuen Gruppen absichtlich verändert; der Test schätzt **keine reale Drift**. Gruppen-ID, Welle, Label und Zeitpunkt der Rückmeldung sind keine Modellmerkmale. Zum Score kommen nur die zu diesem Zeitpunkt beobachtbaren Dateien, Wiederholungen und Queue-Minuten. Die Regel bleibt der primäre Prüfhinweis (`Dateien >= 19 || Versuche >= 3`); der ML-Score ändert ihn nicht. Beide bewerten denselben Job. Es gibt keine externen Wirkungen, keine echte Live-Auslastung und keine Cloud.

Die ML.NET-Pipeline wird einschließlich Normalisierung einmal auf alten Gruppen trainiert (SDCA, ein Thread, 50 Iterationen). Aus 19 Schwellen wird **nur** auf den bekannten Validierungsgruppen die mit den meisten richtigen Hinweisen gewählt, unter der Nebenbedingung höchstens so viele Hinweise wie die Fachregel; bei Gleichstand weniger Fehlalarme, dann höhere Schwelle. Ergebnis: Schwelle 0,45, 226 statt 248 Validierungshinweise. Die Testschwelle bleibt unverändert. Das ist eine Budgetgrenze auf der Validierung, kein nachträgliches Angleichen der Hinweismengen im Test.

| Testgruppe, Labels vollständig | Fälle / Störungen | Fachregel: Treffer / Fehlalarme / übersehen | ML.NET: Treffer / Fehlalarme / übersehen | Von Störungen erkannt: Regel → ML.NET |
| --- | ---: | ---: | ---: | ---: |
| Bekannt | 480 / 208 | 160 / 138 / 48 | 164 / 117 / 44 | 76,9 % → 78,8 % |
| Neu | 240 / 39 | 32 / 109 / 7 | 27 / 100 / 12 | 82,1 % → 69,2 % |
| Beide | 720 / 247 | 192 / 247 / 55 | 191 / 217 / 56 | 77,7 % → 77,3 % |

**Reife und Paarung:** Eine negative Rückmeldung erscheint im Fixture nach einer Welle, eine positive nach vier. Bei der Zwischenbilanz (Welle 61) sind nur 386/480 bekannte und 210/240 neue Fälle beschriftet. Bei den bekannten Fällen erscheinen bis dahin 103 Regel- und 102 Modelltreffer; erst vollständig ausgereift sind es 160 und 164. `Noch unbeobachtet` ist nicht `negativ`. Die vollständig bewerteten Zeilen zeigen bei bekannten Gruppen 26 nur von der Regel und 30 nur vom Modell erkannte Störungen (bei neuen 7 bzw. 2). Berichte also auch, **wo** sich Entscheidungen unterscheiden und wie viele Labels noch fehlen. Ein vollständig reifes synthetisches Fenster akzeptiert keine Aussage über dauerhaft fehlende Rückmeldungen im Betrieb.

**Architekturfolge:** Primärentscheidung, unverbindliche Modellbewertung und spätere Zielbeobachtung separat führen. Für einen echten lokalen Schattenbetrieb pro Vorgang opake ID, Entscheidungszeit, Merkmalsvertrag, Versionen von Regel/Modell/Schwelle und Zeitpunkt der fachlichen Bestätigung festhalten. Kein Umschalten allein anhand eines Aggregats; vorher pro Kohorte Fehlalarmbudget, Mindest-Recall und Beobachtungsfenster festlegen. [Kapitel 11.5 des technischen Handbuchs](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) fordert die getrennte Bewertung unterschiedlicher Aufgabenarten; hier sind das Gruppen und Reifezustände. Als Muster für die Entkopplung, nicht als Dienstempfehlung: [Microsofts Dokumentation zu Traffic Mirroring](https://learn.microsoft.com/en-us/azure/machine-learning/how-to-safely-rollout-online-endpoints). Im Versuch wurde kein Azure-Dienst genutzt.

**Eigenständig ausgeführt:** Linux x64, .NET SDK 10.0.404, [ML.NET 5.0.0 (MIT)](https://github.com/dotnet/machinelearning/releases/tag/v5.0.0), Locked Restore mit strengem transitivem Audit, Release Build. Wiederholungen und Lauf nach Rücknahme einer Fehlmutation hatten [denselben Ausgabetext](../../beispiele/mlnet-klassifikation/schattenbetrieb-erwartet.txt) (SHA-256 `d7396beedea4831211f6ff59afef7affffc72c52515da76ca261e384d18ceb25`). Die Mutation, die alle Labels bereits beim Zwischenstand mitzählt, brach am Reifeorakel ab. Andere Laufzeit/Architektur, echte Last, Inferenzlatenz und Ergebnisverhalten mit fehlenden Labels wurden nicht geprüft.

```sh
cd beispiele/mlnet-klassifikation
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet run -c Release --no-build -- schattenbetrieb > beobachtet.txt
diff -u schattenbetrieb-erwartet.txt beobachtet.txt
```

[Quellcode der Schattenprobe](../../beispiele/mlnet-klassifikation/Schattenbetrieb.cs).

## Folgeprobe: Dauerhaft fehlende Labels können den Modellgewinn umkehren

Unter den beobachteten Labels gewinnt das Modell im neuen synthetischen Datensatz vier Treffer. Mit allen Labels verliert es drei. Die [eigenständige C#-Übung zu selektiven Labels](selektive-labels-modellvergleich.md) zeigt, wie die unbekannten Fälle die Aussage verändern und welche Nachprüfung vor einer Modellfreigabe hilft. Dabei wird kein Modell trainiert.

## Folgeprobe: Geplante Prüfquoten statt bequemer Labels

Ein Schattenbetrieb prüft Alarme oft häufiger als stille Fälle. **Gezieltes Überziehen ist auswertbar, wenn jede Einheit eine bekannte positive Auswahlwahrscheinlichkeit hat und die ausgewählten Labels verlässlich erhoben werden.** Für eine feste Grundgesamtheit ist die Summe `y / Auswahlwahrscheinlichkeit` die Horvitz–Thompson-Schätzung der Gesamtsumme; für den Anteil durch die bekannte Grundgesamtheitsgröße teilen. [Horvitz und Thompson (1952)](https://doi.org/10.1080/01621459.1952.10483446), [Statistics Canada: Survey Sampling](https://publications.gc.ca/collections/collection_2017/statcan/CS12-602-1993-eng.pdf#page=74).

**Ausgeführt am 08.12.2026:** [Synthetische JavaScript-Probe](../../beispiele/ml-audit-stichprobe/stratified.mjs) im V8-Runner. Das feste Fenster enthält 4 Alarme (3 positiv) und 20 stille Ereignisse (2 positiv). Pro Gruppe werden gleichverteilt zwei ohne Zurücklegen geprüft. Ausgewählte Alarme zählen mit Gewicht 2, stille Ereignisse mit Gewicht 10. Alle 1.140 gleich wahrscheinlichen Stichproben wurden erschöpfend ausgewertet; zwei Läufe lieferten identische Ausgabe.

| Ergebnis | Befund |
|---|---:|
| Wahrer Positivanteil im Fenster | 5 von 24 = 20,83 % |
| Naiver Anteil in den vier geprüften Fällen, Mittel über alle Ziehungen | 42,50 % |
| Gewichtete Schätzung, Mittel über alle Ziehungen | 20,83 % |
| Ziehungen ganz ohne beobachteten positiven stillen Fall | 918 von 1.140 = 80,53 % |
| Spannweite der gewichteten Schätzung über eine einzelne Ziehung | 8,33 bis 100 % |

Die rote Kontrolle setzt die Gewichte zugunsten des naiven Mittels außer Kraft und scheitert am erwarteten Populationsanteil. **Erwartungstreu ist nicht präzise.** Die Gewichte korrigieren hier die Stichprobenverzerrung, ersetzen aber kein ausreichend großes Prüfbudget für seltene stille Fehler. Für eine C#-Serving-Anwendung heißt das: Modellscore unverändert als Entscheidungseingang protokollieren, Prüfziehung separat planen und die realisierte Schicht, Auswahlwahrscheinlichkeit, Labelreife und Ausfälle erfassen. Nicht geprüfte Fälle nie als negativ zählen. Wenn ausgewählte Fälle selbst systematisch ungelabelt bleiben, genügt dieser Versuchsaufbau nicht; dann gelten die Grenzen der vorherigen Probe. Kein ML.NET-Training, keine echte Labelerhebung und kein Nachweis für künftige Kohorten.

## Folgeprobe: Null stille Fehler braucht ein geplantes Prüfbudget

**Entwurf für ein festes Audit-Fenster, keine Schätzung für künftige Fälle.** Vor dem Lauf pro Kohorte Alarmbudget und kleinste fachlich unzulässige Quote unter den **stillen** Fällen festlegen. Dazu kommen separate Kriterien für Fehlalarme und Inferenzzeit. Wenn in einer Zufallsstichprobe ohne Zurücklegen unter `n` stillen Fällen kein positiver Fall erkannt wird, beträgt die Wahrscheinlichkeit dafür bei `M` tatsächlich positiven unter `N` stillen Fällen `C(N-M,n) / C(N,n)`. Bei mehr als `M` Fehlern kann dieser Wert nur sinken. Das ist der Nullfall der [hypergeometrischen Verteilung](https://stat.ethz.ch/R-manual/R-devel/library/stats/html/Hypergeometric.html).

**Synthetische Vorgabe:** Schon eine Quote von 2 % ist unzulässig; beide Kohorten sollen gemeinsam mit höchstens 5 % Fehlerwahrscheinlichkeit für ihre Ausschlussaussagen geprüft werden. Der konservative [Bonferroni-Ansatz](https://itl.nist.gov/div898/handbook/prc/section4/prc473.htm) setzt daher vorab je Kohorte 2,5 % an, ohne Unabhängigkeit zu verlangen. Zwei isolierte 95%-Aussagen sind nicht dasselbe wie eine gemeinsame 95%-Aussage.

| Kohorte | Stille Ereignisse | Kleinste unzulässige Anzahl | Prüfungen, einzeln bei 5 % | Prüfungen bei je 2,5 % |
| --- | ---: | ---: | ---: | ---: |
| Bekannte Gruppen | 1.000 | 20 | 138 | 167 |
| Neue Gruppen | 300 | 6 | 117 | 137 |

**Ausgeführt am 09.12.2026:** [JavaScript-Probe](../../beispiele/ml-audit-stichprobe/zero-finding-budget.mjs) berechnet die Grenzfälle als exakte Ganzzahlvergleiche und enumeriert unabhängig das kleine Kontrollfenster mit zehn Ereignissen. Die Minimalität wird für jede Kohorte gegen `n−1` geprüft. Zwei Ausführungen im V8-Runner waren identisch; kein ML.NET-Training und keine Zeitmessung.

**Praxisgrenze:** Auch 304 abgeschlossene, korrekt gelabelte Prüfungen erlauben hier nur bei null Funden die geplanten Ausschlussaussagen im festgelegten Fenster. Mindestens ein Fund bedeutet zunächst „durch diese Nullfundregel nicht abgenommen“, nicht automatisch „die wahre Quote liegt über 2 %“. Fehlende oder unreife Labels sind keine Nullfunde. Klassischer Recall hat alle tatsächlichen positiven Fälle im Nenner; die hier geprüfte Quote bezieht sich nur auf stille Fälle. Ändert man Kohorten, Schwellen oder Prüfzeitpunkte nach Sichtung, gilt der obige Fehlerrahmen nicht unverändert. Das [Handbuch Kap. 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) trennt Bewertungsdimensionen; diese Probe ergänzt eine konkrete Budgetregel für eine davon.

## Primärquellen

**Versionssichtung 08.12.2026:** [ML.NET 6.0.0](https://github.com/dotnet/machinelearning/releases/tag/v6.0.0) ist der überprüfte stabile Upstream-Stand; die Release Notes nennen unter anderem ARM64-Unterstützung für Symbolic SGD und eine FastTree-Optimierung. Die älteren Labore bleiben bei ihren tatsächlich getesteten Versionen. Das obige Schranken-Orakel verwendet bewusst kein ML.NET-Paket.

- [Microsoft Learn: Trainieren und auswerten](https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/train-machine-learning-model-ml-net), [binäre Metriken](https://learn.microsoft.com/en-us/dotnet/machine-learning/resources/metrics) und [Modell speichern und laden](https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/save-load-machine-learning-models-ml-net).
- [NuGet: Microsoft.ML 5.0.0](https://www.nuget.org/packages/Microsoft.ML/5.0.0), [ML.NET-Lizenz](https://github.com/dotnet/machinelearning/blob/main/LICENSE) und [PredictionEngine-API](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.predictionengine-2).
- [ONNX Runtime: C#](https://onnxruntime.ai/docs/get-started/with-csharp.html) und [TorchSharp: Projekt und Runtime-Hinweise](https://github.com/dotnet/TorchSharp).
- [ML.NET 5.0.0: SDCA-Quellcode mit Thread- und Konvergenzoptionen](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.ML.StandardTrainers/Standard/SdcaBinary.cs#L181-L229).

## Praxisprobe ONNX: Gültige Form, falsche Merkmalreihenfolge

**Ausgeführt am 07.12.2026.** Eine .NET-Anwendung kann ein ONNX-Modell korrekt laden und trotzdem die falsche Entscheidung treffen. Der ONNX-Tensor beschreibt hier zwei Positionen, aber ihre fachliche Bedeutung ist ein eigener Vertrag. Für dieselben Facheingaben wurde die echte ONNX Runtime mit einer unabhängigen direkten C#-Rechnung verglichen. Das ist eine deterministische Releaseprüfung, nicht ein Vergleich zwischen trainierten Modellen.

**Aufbau:** Linux x64, CPU, .NET SDK 10.0.404, `Microsoft.ML.OnnxRuntime` und `Managed` 1.24.4 mit NuGet-Lock und Audit, ONNX-Erzeugung mit Python 3.12.16/`onnx` 1.23.2. Die beiden inspizierten NuGet-Archive deklarieren beigefügte MIT-Lizenzdateien und liefern jeweils Third-Party Notices. Die .NET-Zielanwendung nutzt nur den nativen ORT-CPU-Pfad, ohne Python-Prozess, und testet einen `MatMul`-Graphen (IR 9, Opset 13). Eingabe ist `features: float[1,2]`, Ausgabe `score: float[1,1]`. Der synthetische Score rechnet `2 × vibration − 0,5 × temperaturdifferenz`; Entscheidung bei Score ≥ 2. Die Werte und Gewichte sind absichtlich künstlich, keine reale Warnlogik. [Fixture, Quelltext, Lock und Messdaten](../../beispiele/onnx-merkmalvertrag/README.md).

| Prüfung | Beobachtung |
| --- | --- |
| Benannte Felder in umgekehrter Eingabereihenfolge, Binding nach fachlichem Vertrag | Score und Fachentscheidung stimmen in allen fünf Fällen mit dem C#-Orakel überein. |
| Dieselben Zahlen beim Tensorbau vertauscht, gleicher Typ und dieselbe Form | ORT führt alle fünf Aufrufe aus; vier Alarmentscheidungen kippen. Beispiel: (2,1) liefert korrekt 3,5, bei Vertauschung dagegen 1. Der symmetrische Fall (2,2) verdeckt den Fehler. |
| Tatsächlich falsche Form `[1,1]` am Runtime-Eingang | Runtime lehnt ab. Fehlende/unbekannte Feldnamen, falsche Einheit und NaN weist der vorgelagerte C#-Binder ab. |
| Nur Modellmetadaten mit vertauschter Reihenfolge, unveränderter Graph | ONNX-Checker akzeptiert das Modell; der Host lehnt es vor Inferenz ab. |

Zwei frische C#-Prozesse und ein Abschlusslauf produzierten dieselbe Sollausgabe; auch die erneute Modellerzeugung blieb bytegleich. Die absichtlich falschen Modellmetadaten brachten die Vertragsprüfung tatsächlich zum Abbruch. Die fünf Fälle sind zur Diagnose gewählt; **4/5 ist keine Fehlerquote für reale Daten.**

**Architekturfolgerung:** Train-/Export- und App-Seite sollten denselben **versionierten Merkmalsvertrag** verwenden: Semantik, Reihenfolge, Typen, Einheiten, Skalierung, fehlende Werte und Entscheidungsschwelle. Domänendaten nach Namen abbilden, erst an der Inferenzgrenze in Positionsdaten packen. Prüfe getrennt (1) Modellartefakt und fachlichen Vertrag beim Laden, (2) Feature-Binding bei der Eingabe, (3) Score und Entscheidung mit asymmetrischen Golden Cases gegen eine unabhängige Referenz. Bei einem echten exportierten Modell zusätzlich echte, anonymisierte oder synthetische Rohdatensätze durch die vollständige Vorverarbeitung beider Pipelines replayen, inklusive Schwellenrandfällen und vorab festgelegter numerischer Toleranz. Modellmetadaten helfen bei der Konsistenzprüfung, beweisen aber weder Herkunft noch Übereinstimmung mit den Gewichten; Modell, Vorverarbeitung und Schwelle gemeinsam als vertrauenswürdiges Release-Artefakt versionieren und prüfen.

**Grenzen:** Kein ML.NET-Export eines tatsächlich trainierten Modells, keine GPU-, Latenz-, macOS-/Windows- oder Distributionsprüfung. Das Labor zeigt Robustheit eines kleinen Merkmalsvertrags und keinen Vorteil von ONNX bei einem konkreten Produktionsmodell.

**Quellen und Zusammenhang:** [ONNX IR: Tensor- und Metadatenmodell](https://onnx.ai/onnx/repo-docs/IR.html), [ONNX Runtime: C# `InferenceSession`](https://onnxruntime.ai/docs/api/csharp/api/Microsoft.ML.OnnxRuntime.InferenceSession.html), [C# `CustomMetadataMap`](https://onnxruntime.ai/docs/api/csharp/api/Microsoft.ML.OnnxRuntime.ModelMetadata.html#Microsoft_ML_OnnxRuntime_ModelMetadata_CustomMetadataMap), [NuGet-Paket der geprüften Version](https://www.nuget.org/packages/Microsoft.ML.OnnxRuntime/1.24.4). [Handbuch 11.5 Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) und dessen [CSV-Evaluationsvorlage](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Templates/evaluation.csv) trennen Ergebnis und Fehlerklasse; hier ergänzt ein deterministisches Export-Gate die Bewertung nach Aufgaben.

## Praxisprobe ML.NET-ONNX-Export ohne Trainingslabel

Das Exportieren mit ausgewählten Ausgaben entfernt das Trainingslabel in diesem Labor nicht aus den Eingangsmetadaten. Die [eigenständige Übung zum ONNX-Serving-Schema](mlnet-onnx-serving-schema.md) zeigt den Export mit einem reinen Eingabeschema für den Betrieb und prüft vier Rohmerkmalsfälle.

## Folgeprobe: Geringe Score-Abweichung kann die Fachentscheidung kippen

Im konstruierten Grenzfall liegen die Wahrscheinlichkeiten aus ML.NET und ONNX Runtime numerisch dicht beieinander. Trotzdem löst die fachliche Schwelle nur in einer Runtime einen Hinweis aus. Die [eigenständige Übung mit Startbefehlen und Gegenprobe](mlnet-onnx-entscheidungsschwelle.md) zeigt, wie man numerische Toleranz und gleiche Fachentscheidung getrennt prüft.

## Quellenprobe: ML.NET-Pooling ist keine Modellfreigabe

**Geprüft am 08.12.2026:** Quellstand [ML.NET v5.0.0, MIT](https://github.com/dotnet/machinelearning/tree/efefa92f4486a43047c5b47618885a71bf7f0967). [Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/machine-learning-model-predictions-ml-net) dokumentiert, dass ein einzelner `PredictionEngine` nicht threadsicher ist. Der Pool leiht für einen Aufruf eine Instanz aus und gibt sie in einem `finally` zurück. Das vermeidet einen gemeinsam genutzten Engine-Singleton; es ist **keine** Aussage darüber, welche Modellrevision einen fachlichen Vorgang verarbeitet. [Quellcode der Pool-Erweiterung](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/PredictionEnginePoolExtensions.cs#L39-L53).

**Dateiwechsel getrennt betrachten:** `FileModelLoader` hängt bei aktiviertem Watcher am `Changed`-Ereignis. Nach erfolgreichem Modellladen benachrichtigt er den alten Change Token; `PoolLoader` erstellt einen neuen Engine-Pool. In dieser Kette ist kein fachlicher Vergleich von Rohmerkmalen, Schwelle oder Golden Cases eingebaut. Ein erfolgreich geladenes ZIP ist deshalb noch keine fachlich abgenommene Modellrevision. [Dateilader](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/ModelLoaders/FileModelLoader.cs#L54-L92) · [Poolwechsel](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/PoolLoader.cs#L30-L44).

**Fehlgeschlagener Reload ist ein eigener Testfall (Quellenprüfung 13.12.2026):** In ML.NET 5.0.0 tauscht der Dateilader den Change Token **vor** dem Laden aus. Wirft das Laden eine Ausnahme, wird der vorherige Token in diesem Pfad nicht signalisiert. Der Pool hängt an dieser Benachrichtigung. Im Quellablauf für zwei nacheinander abgearbeitete Ereignisse kann der Pool deshalb nach einem Ladefehler weiter am alten Token hängen, obwohl der Dateilader ein anschließend gültiges ZIP lädt. Nicht voraussetzen, dass „Datei repariert“ den aktiven Pool repariert. Auf der Zielplattform mit einem ungültigen synthetischen Test-ZIP und einem danach gültigen Modell prüfen, welche Revision eine echte Vorhersage liefert; falls der Wechsel nicht ankommt, kontrolliert neu starten. [Token-Tausch und Fehlerpfad](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/ModelLoaders/FileModelLoader.cs#L64-L98) · [Registrierung des Pools](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/PoolLoader.cs#L24-L43). Kein Laufzeittest von Dateiereignissen, keine Übertragung auf ML.NET 6.0 oder alle Dateisysteme. **29.12.2026:** Die [eigene Paketprobe 5.0.0/6.0.0](mlnet-onnx-serving-schema.md#praxisprobe-mlnet-6-gibt-engines-an-ihre-ursprungsgeneration-zurück) bestätigt die falsche Wiederverwendung einer alten Engine in 5.0.0 und die generationsgebundene Rückgabe im getesteten 6.0.0-Pfad. Sie löst den Token kontrolliert aus und testet nicht diesen Fehler im Dateilader; der gepinnte 6.0.0-Dateilader hat weiterhin den oben beschriebenen Token-Tausch vor dem Ladeversuch.

**Empfehlung für Blazor oder Avalonia:** Backend-Service statt Engines in den ViewModels. Vertrauenswürdige, unveränderliche Modellartefakte als Kandidaten laden und vor Aktivierung mindestens Hash, Merkmalsvertrag und Golden Cases auf der Zielplattform prüfen. Erst dann eine Revision für neue Anfragen aktivieren. Pro Inferenz dieselbe Revision für Modell, Merkmalaufbereitung, Entscheidungsschwelle und Ergebnisnachweis verwenden; alte Anfragen mit ihrer Revision abschließen. Für einen ersten Einsatz ist ein kontrollierter Neustart mit validiertem Artefakt oft einfacher als Hot Reload.

**Nächste Probe, noch nicht ausgeführt:** Zwei synthetische Modelle liefern absichtlich unterschiedliche Entscheidungen für denselben Grenzfall. Ein Prüfhaken hält einen Vorgang aus Revision A am Aufruf fest, während B validiert und aktiviert wird. Abnahme: A endet mit A, die nächste Anfrage benutzt B, und eine daten- oder schemainkompatible Revision kommt nie in den aktiven Pfad. Gepaarte Golden Cases und harte Qualitätsgrenzen orientieren sich an [Handbuch Kap. 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md); das dortige Effekte-freie [Checkpoint-Labor](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/checkpoints.py) prüft dauerhaft gespeicherten Zustand, nicht Modellbereitstellung. Keine Laufzeitaussage über Watcher-Verhalten, Parallelität beim Reload oder Latenz.

## Folgeprobe: Gruppensplit schützt nicht vor global gefitteter Vorverarbeitung

Ein sauberer Gruppensplit verhindert nicht, dass die Vorverarbeitung einen Testwert schon kennt. In der [eigenständigen ML.NET-Übung](mlnet-gruppensplit-vorverarbeitung.md) wird derselbe Rohwert je nach Fit-Grenze zu 99 oder 1, obwohl die Testgruppen gleich bleiben. Der Artikel zeigt, wie sich beide Grenzen getrennt prüfen lassen.


## Folgeprobe: Zusammengelegte Testfolds können die ROC-AUC verändern

**Prüffrage (20.12.2026):** Ist die ROC-AUC über alle Out-of-Fold-Scores (OOF) dasselbe wie der Mittelwert der ROC-AUC je Fold? Bei OOF erhält jede Testzeile einen Score von einem Modell, das diese Zeile nicht zum Training verwendet hat. Das macht die Scores verschiedener Fold-Modelle noch nicht direkt vergleichbar.

| Testfold | Score der negativen Zeile | Score der positiven Zeile | ROC-AUC je Fold |
| --- | ---: | ---: | ---: |
| A | 0,8 | 0,9 | 1,0 |
| B | 0,3 | 0,4 | 1,0 |

Beide Fold-Modelle ordnen ihre eigene positive Zeile korrekt vor der negativen ein. Nach dem Zusammenlegen werden auch **Scores verschiedener Modelle** miteinander verglichen. Von vier Positiv-negativ-Paaren sind drei korrekt geordnet; B-positiv (0,4) liegt unter A-negativ (0,8). Das ergibt **0,75 statt 1,0**. Verschiebst du nur die Score-Skala von B im Beispiel nach oben auf 0,8 und 0,9, bleiben beide Fold-Ergebnisse gleich, aber die gepoolte ROC-AUC steigt auf 1,0. Der Effekt tritt hier trotz gleich großer Folds auf. Die Verschiebung ist eine Gegenprobe, keine Empfehlung zur Kalibrierung anhand von Testlabels.

**Reproduzierbare Probe:** Python 3.12 mit `scikit-learn==1.8.0`, beziehungsweise eine .NET-10-Konsolenanwendung mit `Microsoft.ML` 6.0.0. Beide bekommen dieselben vier synthetischen Scores. Kein Training, keine Betriebsdaten und keine Aussagen zur Modellgüte.

```python
from sklearn.metrics import roc_auc_score

labels = [0, 1]
a, b = [0.8, 0.9], [0.3, 0.4]
aligned_b = [0.8, 0.9]

folds = [roc_auc_score(labels, s) for s in (a, b)]
pooled = roc_auc_score(labels * 2, a + b)
aligned = roc_auc_score(labels * 2, a + aligned_b)
assert folds == [1.0, 1.0] and pooled == 0.75 and aligned == 1.0
print(f"folds={folds}, pooled={pooled}, aligned={aligned}")
```

```csharp
using Microsoft.ML;

var ml = new MLContext();
Row[] a = [new(false, .8f), new(true, .9f)];
Row[] b = [new(false, .3f), new(true, .4f)];
double Auc(IEnumerable<Row> rows) =>
    ml.BinaryClassification.EvaluateNonCalibrated(
        ml.Data.LoadFromEnumerable(rows)).AreaUnderRocCurve;

var (first, second, pooled, aligned) =
    (Auc(a), Auc(b), Auc(a.Concat(b)), Auc(a.Concat(a)));
if ((first, second, pooled, aligned) != (1.0, 1.0, .75, 1.0))
    throw new InvalidOperationException("Unexpected AUC");
Console.WriteLine(FormattableString.Invariant(
    $"folds={first},{second}; pooled={pooled}; aligned={aligned}"));

public sealed record Row(bool Label, float Score)
{
    public bool PredictedLabel => Score >= .5f;
}
```

**Für den nächsten Evaluationslauf:** Speichere Fold-ID, Modellstand und Gruppenzuordnung mit jedem OOF-Score. Berichte ROC-AUC je Fold mit Anzahl positiver und negativer Fälle sowie die zuvor festgelegte Aggregation. Ein Fold ohne eine der beiden Klassen liefert keine interpretierbare ROC-AUC; nicht still durch null ersetzen. Wenn die Kennzahl die Rangfolge im Betrieb beschreiben soll, teste das finale Modell mit einer einheitlichen Score-Skala auf einem unberührten Holdout. Eine gepoolte OOF-ROC-AUC kann eine eigene Diagnose ergänzen, sollte aber nicht als Fold-Mittel oder als Abnahme des finalen Modells bezeichnet werden.

**Primärquellen:** [scikit-learn 1.8.0: `cross_val_predict` und Grenzen der Auswertung zusammengelegter Vorhersagen](https://scikit-learn.org/1.8/modules/generated/sklearn.model_selection.cross_val_predict.html), [`roc_auc_score`](https://scikit-learn.org/1.8/modules/generated/sklearn.metrics.roc_auc_score.html), [ML.NET: `EvaluateNonCalibrated`](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.binaryclassificationcatalog.evaluatenoncalibrated) und [binärer Evaluator in ML.NET 6.0.0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Evaluators/BinaryClassifierEvaluator.cs).


## Praxisprobe: Der Evaluator bewertet nicht automatisch das ausgegebene PredictedLabel

**Geprüft am 01.01.2027:** Nutzt eine Anwendung eine eigene Schwelle, eine nachgelagerte Fachregel oder das gespeicherte `PredictedLabel`, ist der Aufruf `ml.BinaryClassification.Evaluate(...)` allein kein Nachweis dieser konkreten Entscheidung. In ML.NET 6.0.0 binden beide öffentlichen Evaluationsmethoden zwar die Spalte `PredictedLabel`; der [Katalog erzeugt aber den Evaluator mit Standardargumenten](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/TrainCatalog.cs#L202-L233). Dessen [Standard ist Rohscore und Schwellwert 0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Evaluators/BinaryClassifierEvaluator.cs#L35-L39). Die [Zähler](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Evaluators/BinaryClassifierEvaluator.cs#L500-L527) rechnen mit `score > threshold`, nicht mit der gelieferten booleschen Entscheidung. Genau 0 ist damit negativ. Auch der kalibrierte Evaluator verwendet bei diesen Standardargumenten den Rohscore für Accuracy/Precision/Recall; die [Wahrscheinlichkeit](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Evaluators/BinaryClassifierEvaluator.cs#L663-L694) fließt separat in LogLoss (Logarithmus zur Basis 2) ein; ROC-AUC verwendet die Score-Rangfolge. Die beiden Originaldateien sind mit [ML.NET 5.0.0](https://github.com/dotnet/machinelearning/tree/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.ML.Data) bytegleich; die folgende eigene Laufzeitprobe verwendet ausschließlich 6.0.0.

**Eigener reproduzierbarer Versuch:** Vier künstliche Zeilen mit Labels negativ, negativ, positiv, positiv, Scores `-1`, `0,2`, `0`, `0,9` und Wahrscheinlichkeiten `0,1`, `0,2`, `0,8`, `0,9`. Die Varianten verändern jeweils nur die bezeichnete Spalte; die Nullgrenze verwendet separat zwei künstliche Zeilen. Die Label-Accuracy entsteht durch direkten Vergleich der übergebenen booleschen Werte mit den Labels. Beide echten ML.NET-Methoden laufen auf demselben `IDataView`. Python berechnet die erwarteten Kennzahlen separat anhand der Formeln; die probierten Wahrscheinlichkeiten sind bewusst nicht notwendigerweise eine echte Modellkalibrierung.

| Profil | Accuracy tatsächlicher PredictedLabels | Accuracy beider Evaluatoren | Positive Precision | Positive Recall | ROC-AUC | Calibrated LogLoss (bit) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Basis | 0,50 | 0,50 | 0,50 | 0,50 | 0,75 | 0,236966 |
| PredictedLabels alle korrekt | 1,00 | 0,50 | 0,50 | 0,50 | 0,75 | 0,236966 |
| PredictedLabels alle falsch | 0,00 | 0,50 | 0,50 | 0,50 | 0,75 | 0,236966 |
| Korrekte PredictedLabels, Probability invertiert | 1,00 | 0,50 | 0,50 | 0,50 | 0,75 | 2,821928 |
| Korrekte PredictedLabels, Score + 2 | 1,00 | 0,50 | 0,50 | 1,00 | 0,75 | 0,236966 |
| Zwei Zeilen: Score 0 negativ, Score 0,9 positiv | 0,50 | 1,00 | 1,00 | 1,00 | 1,00 | 0,152003 |

Die ausgetauschten `PredictedLabel`-Werte ändern die Standardmetriken nicht. Ein veränderter Score kann bei gleicher Rangfolge und gleicher Accuracy eine andere Recall-Quote erzeugen. Das Umkehren der Wahrscheinlichkeiten verschlechtert hier LogLoss, ohne die Rohscore-Entscheidung zu ändern. Eine zunächst falsch angesetzte C#-Referenzformel mit natürlichem Logarithmus wurde durch die tatsächliche Abweichung und Quellprüfung korrigiert; für ML.NET wird hier `log2` verwendet.

**Reproduktion:** [Gemeinsamer Prüfsatz, Lock, Python-Referenz und C#-Code](../../beispiele/mlnet-evaluator-label/README.md), .NET SDK 10.0.404, ML.NET 6.0.0/Linux x64, Python 3.12.16. Locked Restore, Release-Build ohne Warnungen/Fehler; je zweimal vollständige identische Ausgaben SHA256 `d20d36cb9cb8c979e1fd17b99eb8cf391ddafe5e91acedabc0164fab59878f9f`. Keine Aussage zu Modelltraining, Kalibrierung realer Scores, anderen Evaluator-Einstiegspunkten, Windows/macOS oder Produktivdaten.

**Praxis:** Wenn das Produkt eine Fachentscheidung auf dem Modellscore aufbaut, speichere Score, Probability (sofern verfügbar), konkrete Entscheidung, Schwelle und Version getrennt. Prüfe Accuracy/Confusion-Matrix/Recall/Precision anhand der tatsächlich in der Anwendung ausgewerteten Entscheidung auf dem unangetasteten Holdout. Behalte ROC-AUC für die Rangqualität und LogLoss für die Wahrscheinlichkeitsqualität getrennt; die unterschiedlichen Logarithmusbasen nicht ungeprüft zwischen Bibliotheken vergleichen. Die [Evaluation im Handbuch 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) empfiehlt bereits getrennte Bewertungsdimensionen und feste Testdaten. Die Probe konkretisiert das für ML.NET, ohne eine Änderung der Handbuchdatei zu erfordern.

## Praxisprobe: Perfekte Accuracy kann ungültige Zeilen ausblenden

**Quellenstand 01.01.2027:** Der binäre Evaluator [ML.NET 6.0.0, BinaryClassifierEvaluator.cs](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Evaluators/BinaryClassifierEvaluator.cs#L648-L697) prüft den Score vor dem Zählen: NaN oder Infinity führen zur Rückkehr aus der Zeilenverarbeitung. Auch unbekannte Labels (NaN) besitzen einen getrennten Zähler. Die Probability wird hingegen in diesem Pfad für LogLoss in Basis 2 verwendet; der Quellcode prüft dort keine allgemeine Bereichsgrenze von 0 bis 1. Die [Zähler](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Evaluators/BinaryClassifierEvaluator.cs#L461-L527) sammeln den logarithmischen Verlust. Die komplette Originaldatei unter [5.0.0](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.ML.Data/Evaluators/BinaryClassifierEvaluator.cs) ist bytegleich mit 6.0.0. Das ist ein Quellvergleich, keine tatsächlich ausgeführte 5.0.0-Prüfung.

**Tatsächlich ausgeführt:** [Neun gemeinsame synthetische Fälle](../../beispiele/mlnet-evaluator-label/README.md#metriken-und-auswertungsabdeckung) mit .NET SDK 10.0.404, ML.NET 6.0.0/Linux x64 und unabhängiger Python-3.12.16-Formelreferenz. Vier gültige, perfekt trennbare Zeilen bilden die Basis. Je Variante kommt exakt eine künstliche Zeile hinzu; keine Trainingspipeline. Das C#-Programm liest die Summe der tatsächlichen Confusion-Matrix-Einträge aus beiden Evaluatoren, nicht eine aus der Eingabezahl abgeleitete Schätzung.

| Zusätzlicher Fall | Gewertete / gelieferte Zeilen | Accuracy beider Evaluatoren | ROC-AUC | Calibrated LogLoss (bit) | Host-Formatprüfung |
| --- | ---: | ---: | ---: | ---: | --- |
| Keine zusätzliche Zeile | 4/4 | 1,00 | 1,00 | 0 | akzeptiert |
| Score NaN | 4/5 | 1,00 | 1,00 | 0 | abgelehnt |
| Score +Infinity | 4/5 | 1,00 | 1,00 | 0 | abgelehnt |
| Score −Infinity | 4/5 | 1,00 | 1,00 | 0 | abgelehnt |
| Probability NaN, endlicher negativer Score, positives Label | 5/5 | 0,80 | 1,00 | NaN | abgelehnt |
| Probability 0 bei positivem Label | 5/5 | 1,00 | 1,00 | +Infinity | akzeptiert |
| Probability 1 bei negativem Label | 5/5 | 1,00 | 1,00 | +Infinity | akzeptiert |
| Probability 1,25 bei positivem Label | 5/5 | 1,00 | 1,00 | −0,064386 | abgelehnt |
| Probability −0,25 bei negativem Label | 5/5 | 1,00 | 1,00 | −0,064386 | abgelehnt |

Die drei ungültigen Scores verschwinden aus der gewerteten Population; die perfekte Zahl gilt nur für die vier übrigen Zeilen. Eine NaN-Probability lässt hier den endlichen Score in der Accuracy-Auswertung, erzeugt aber NaN beim LogLoss. Wahrscheinlichkeiten exakt 0 und 1 sind formal im zulässigen Bereich, können bei widersprechendem Label dennoch einen unendlichen LogLoss ergeben. Der negative LogLoss bei einem Wert außerhalb [0,1] ist eine **ungültige Probability**, kein besonders gutes Modell. Im Beispiel entfällt eine künstlich erfundene Glättung; der unabhängige Python-Referenzweg bildet nur diese neun Fälle ab.

**Abnahme:** Für jede Modell-/Testgeneration gelieferte IDs, tatsächlich ausgewertete IDs bzw. Abdeckungszahlen und abgewiesene Zeilen getrennt prüfen. Ein gesondertes Host-Gate verlangt für diese kalibrierten Ergebnisse einen endlichen Score und eine endliche Probability im Intervall [0,1]; diese Formatprüfung ersetzt nicht das zweite Gate für interpretierbare Kennzahlen und fachliche Qualität. Unendliche oder negative Verlustwerte nicht in null umdeuten. Wenn gültige Grenzwerte 0/1 eine bewusst gewählte Glättungsregel benötigen, muss diese Evaluation und Dokumentation ausdrücklich versioniert werden. Confusion-Matrix-Abdeckung ist hier eine Mengenprüfung, keine Identitätsprüfung; bei produktiver Bewertung stabilen Datensatz und eindeutige Zeilen-ID separat abgleichen. [Handbuch 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) trennt Bewertungsdimensionen entsprechend. **Grenze:** kein Training, keine echte Modellkalibrierung, keine Gewichtungs-, Label-NaN-, mehrklassige, Native- oder Produktprüfung.

## Praxisprobe: Ein materialisiertes Zeilenobjekt ist kein unveränderlicher Datensatz

**Quellenstand 02.01.2027:** Bevor eine eigene Confusion-Matrix nach ID berechnet oder ein Evaluationsresultat verbucht wird, muss auch die Zeilenidentität stimmen. Die öffentliche [ML.NET-Dokumentation zur Inspektion eines DataView](https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/inspect-intermediate-data-ml-net) beschreibt die Wiederverwendung des Zeilenobjekts. Im [DataOperationsCatalog.cs unter 6.0.0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/DataLoadSave/DataOperationsCatalog.cs#L53-L136) übergibt CreateEnumerable die Option an PipeEngine. [PipeEngine.RunPipe](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Prediction/PredictionEngine.cs#L17-L45) erzeugt bei aktivierter Wiederverwendung nur einmal pro Enumeration das Zielobjekt, befüllt es für jede Zeile neu und gibt dieselbe Referenz zurück.

Auch die Eingabeseite ist ein eigener Vertrag: LoadFromEnumerable erwartet stabile wiederholte Eingaben, sofern der Aufrufer nicht bewusst nur einmal liest. [StreamingDataView](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/DataView/DataViewConstructionUtils.cs#L683-L743) hält das übergebene Enumerable und beschafft für jeden Cursor einen Enumerator. Es friert den Inhalt nicht ein. Die drei genannten Originaldateien sind mit [ML.NET 5.0.0](https://github.com/dotnet/machinelearning/tree/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.ML.Data) bytegleich; die folgende eigene Probe wurde mit beiden Paketständen tatsächlich ausgeführt.

**Eigene Laufzeitprobe:** Drei künstliche Datensätze mit ID und Score: `1:10, 2:20, 3:30`. Die Quelle zählt Durchläufe und gelieferte Werte; die gespeicherten Referenzen werden mit ReferenceEquals bzw. ReferenceEqualityComparer geprüft. Beide Locked-Profile liefern dieselben Beobachtungen.

| Profil | Beobachtetes Ergebnis |
| --- | --- |
| View und Enumerables erzeugen | 0 Durchläufe, 0 gelesene Zeilen |
| reuseRowObject: true, Werte sofort lesen und Referenzen behalten | Sofort 1:10, 2:20, 3:30; danach drei Referenzen auf 3:30, eine Objektinstanz |
| reuseRowObject: true, ToArray | Drei Arrayelemente mit 3:30, eine Instanz; diese Enumeration besitzt ein anderes Objekt als die erste |
| reuseRowObject: false, ToArray | 1:10, 2:20, 3:30; drei unabhängige Zeileninstanzen |
| reuseRowObject: true, direkte Werteprojektion | Stabil die drei ID/Score-Wertepaare |
| Quelle nach vollständigen Durchläufen absichtlich ändern und erneut lesen | Voriges Array 1:10, 2:20, 3:30; neuer Lauf 1:99, 2:20, 3:30; insgesamt 5 Durchläufe, 15 gelesene Zeilen |

Die Anzahl drei in einem Array beweist hier nicht, dass die drei beabsichtigten ID/Score-Paare erhalten geblieben sind. Ein korrekter Auswertungsschritt kann die Daten sofort verbrauchen oder die benötigten Werte während der Enumeration in eigene stabile Datensätze projizieren:

```csharp
var results = ml.Data.CreateEnumerable<Row>(view, reuseRowObject: true)
    .Select(row => (row.Id, row.Score))
    .ToArray();
```

Diese Projektion kopiert zwei Skalare; für mutable verschachtelte Werte oder Vektoren wäre ein eigener Kopiervertrag nötig. Alternativ schafft reuseRowObject: false getrennte DTO-Instanzen. Beides ersetzt keinen versionierten Eingabesnapshot. Die bewusst veränderte Quelle im letzten Fall verletzt die dokumentierte Annahme der Wiederholbarkeit, ohne dass ML.NET die Änderung in diesen Profilen abweist.

**Abnahme für eine Evaluation:** Eingabeversion, erwartete eindeutige IDs, Anzahl und Score-Werte pro ID prüfen; das Ergebnis als geordneten kanonischen Datensatz bzw. versioniertes Manifest sichern. Die spätere Berechnung von Accuracy, Recall oder ROC-AUC darf nicht von einem weiterbefüllten DTO abhängen. Ein Materialisierungs- und ein Revisionsvertrag sind getrennte Voraussetzungen. [Handbuch 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) verlangt bereits denselben Aufgabenbestand und definierte Kriterien bei Vergleichen; diese ML.NET-spezifische Konkretisierung erfordert dort keine Änderung.

**Reproduktion:** [Gemeinsames C#-Programm mit beiden Locks und Sollausgabe](../../beispiele/mlnet-row-materialisierung/README.md), .NET SDK 10.0.404 / Runtime 10.0.15, Linux x64. Keine Trainings-/Evaluator-/Deep-Copy-/Parallelitäts-/Leistungs-, Native- oder Produktprüfung; Python ist für den Nachweis dieser spezifischen ML.NET-Objektsemantik nicht erforderlich.
