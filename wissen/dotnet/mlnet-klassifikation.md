---
title: "Machine Learning in C#: Ein Klassifikator mit ML.NET"
kind: guide
updated: 2026-12-08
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

**Gemessen am 08.12.2026:** [C#-Auswertung](../../beispiele/mlnet-klassifikation/SelectiveLabels.cs) ohne Daten oder Modellpakete; Linux x64, SDK 10.0.404. Zwei Kohorten enthalten vorab feststehende, paarweise Regel- und Modellentscheidungen. Die synthetische Wahrheit ist im Fixture bekannt, wird für die Schrankenschätzung aber nicht verwendet. Einige Rückmeldungen fehlen dauerhaft; der Ausfall konzentriert sich in der neuen Kohorte bewusst auf Fälle, bei denen nur die Regel Alarm ausgelöst hätte. Das ist ein Gegenbeispiel, keine Schätzung einer realen Ausfallrate. Eine ähnliche Grundfrage untersucht [Lakkaraju et al., KDD 2017, The Selective Labels Problem](https://www.cs.cornell.edu/home/kleinber/kdd17-selective.pdf); die folgende arithmetische Probe implementiert nicht deren Verfahren.

| Kohorte | Rückmeldungen / Fälle | Alarme Regel / Modell | Mehr erkannte Störungen laut beobachteten Labels | Möglicher Bereich bei allen Label-Zuweisungen | Tatsächliche Differenz im Fixture |
| --- | ---: | ---: | ---: | ---: | ---: |
| Bekannt | 46 / 53 | 28 / 30 | +3 | +1 bis +5 | +3 |
| Neu | 43 / 58 | 33 / 30 | +4 | −6 bis +6 | −3 |

**Paarweises Orakel:** Bei gleicher Entscheidung beider Systeme ändert ein unbekanntes Label die Treffer**differenz** nicht. Jeder unbeobachtete `nur Regel`-Fall kann sie um 1 senken, jeder `nur Modell`-Fall um 1 erhöhen. Daher: Untergrenze = beobachtete Differenz minus unbekannte Nur-Regel-Fälle; Obergrenze = beobachtete Differenz plus unbekannte Nur-Modell-Fälle. Für die neue Kohorte sind das `4−10 = −6` und `4+2 = 6`. Der Code prüft die Grenzen zusätzlich durch Enumeration aller binären Zuweisungen der unbekannten Konfliktfälle (16 bzw. 4.096). Zwei Läufe lieferten identische Ausgabe (SHA-256 `e26a47d41851fcfa52a6311176501efb0ec8eb7ac16228b5a1621d98409e7c24`). Ohne den Abzug für fehlende Nur-Regel-Labels wird das Orakel rot.

```sh
dotnet run beispiele/mlnet-klassifikation/SelectiveLabels.cs
```

**Freigabefolge:** Auch weniger ausgelöste Alarme belegen keine Verbesserung der Fehlalarmrate. Die Schranken betreffen die Zahl der gegenüber der Regel zusätzlich erkannten Störungen **in diesem festen Fenster**, nicht Recall, Precision oder Übertragbarkeit auf künftige Fälle. Kein statistisches Konfidenzintervall, kein Training und keine Upgrade-Abnahme. Ein positives Minimum kann eine notwendige Bedingung für einen Vorteil sein, reicht aber nicht als Freigabe. Ergänzend pro Kohorte Alarmbudget und Mindestqualität vorab definieren. Unbeobachtete Konfliktfälle für einen paarweisen Vergleich gezielt nachprüfen; für absoluten Recall auch Fälle prüfen, in denen beide Verfahren still geblieben sind. Rückmeldung mit Fälligkeit, tatsächlichem Beobachtungszeitpunkt und Grund für Ausfall separat führen. Das konkretisiert die getrennte Bewertung aus [Handbuch Kap. 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) für unvollständiges Feedback.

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

**Gemessen am 07.12.2026 auf Linux x64/CPU** mit .NET SDK 10.0.404, ML.NET 5.0.0, Microsoft.ML.OnnxConverter 0.23.0 und ONNX Runtime 1.24.4. Vier synthetische Eingaben wurden nach einem Ein-Thread-Training auf 40 anderen synthetischen Zeilen sowohl durch den gefitteten ML.NET-Transformer als auch durch den exportierten ONNX-Graphen ausgewertet. Mittelwert-Imputation für `B`, Verkettung und Min-Max-Transformation laufen in beiden Pipelines; CSV-Parsing und fachliche Einheiten sind hier nicht Teil des Graphen.

| Export bzw. Prüfung | Gemessen |
| --- | --- |
| Trainingsschema und Standardexport | Der Graph veröffentlicht `A, B, Label` als Eingänge; Zwischenwerte tauchen als Ausgänge auf. |
| Trainingsschema und explizite Ausgabeauswahl | Nur die drei gewünschten Ausgänge; `Label` bleibt im Eingabeschema. |
| Leere `IDataView` mit reinem Serving-Schema plus Ausgabeauswahl | Eingänge nur `A` und `B`; Ausgänge Klasse, Score und Wahrscheinlichkeit. Kein Retraining für den Export. |
| Rohmerkmale in beiden Runtimes, inklusive `B = NaN` | 4/4 gleiche Labels; toleriert werden 10⁻⁵ beim Score und 10⁻⁶ bei der Wahrscheinlichkeit. Größte beobachtete Wahrscheinlichkeitsdifferenz rund 6 × 10⁻⁸. |

**Negativkontrollen:** Wiederverwendung des Trainingsschemas ließ die Schemaassertion rot werden, obwohl die Ausgabeauswahl unverändert blieb. Eine zweite Mutation verschob nur `A` um zwei Einheiten, bei unverändertem Namen, Typ und Tensorformat; sie scheiterte am numerischen Paritätsorakel. Locked Restore mit vollständigem NuGet-Audit und Strict-Build waren grün. Vier frische Laufprozesse, davon zwei nach Rücknahme der Mutationen, erzeugten dieselbe Sollausgabe (SHA-256 `2e3844c8baac1e62ed940c9f2932d001f291a63dc6f6381f1584767bffb05a0e`). Byteidentische ONNX-Dateien wurden nicht geprüft. [Ausführbare Probe und Sollausgabe](../../beispiele/mlnet-onnx-export/README.md).

**Folgerung:** Definiere vor dem Export ein eigenes **Serving-Schema**, nicht die Zeile des Trainingsimports. Prüfe erlaubte Eingänge **und** Ausgänge am tatsächlichen Artefakt, dann Score und Entscheidung mit Rohmerkmal-Replay. Ein formal korrekter Graph und Ausgabe-Filtering ersetzen keines davon. Nicht jeder ML.NET-Trainer oder Transformer ist laut Microsoft exportierbar; die Beobachtung gilt für diesen Pipeline-/Versionsstand. Ohne Zielplattformtests, Fälle unmittelbar an der Entscheidungsschwelle und fachliche Datenprüfung folgt daraus keine Produktionsfreigabe. Lock/Audit prüfen Paketauflösung und gemeldete Schwachstellen, nicht Lizenzpflichten des vollständigen Verteilpakets.

**Quellen und Zusammenhang:** [Microsoft: Trainierte Modelle speichern und ONNX exportieren](https://learn.microsoft.com/dotnet/machine-learning/how-to-guides/save-load-machine-learning-models-ml-net), [Microsoft: Export-API](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.onnxexportextensions.converttoonnx), [Converter 0.23.0 und Paketabhängigkeiten](https://www.nuget.org/packages/Microsoft.ML.OnnxConverter/0.23.0), [ONNX Runtime 1.24.4](https://www.nuget.org/packages/Microsoft.ML.OnnxRuntime/1.24.4), [Handbuch 11.5 Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) zur getrennten Prüfung von Ergebnis und Fehlerklasse.

## Folgeprobe: Geringe Score-Abweichung kann die Fachentscheidung kippen

**Gemessen am 07.12.2026:** gleicher [Export-Fixture](../../beispiele/mlnet-onnx-export/README.md) mit 40 synthetischen Trainingszeilen, Linux x64 CPU, .NET SDK 10.0.404, ML.NET 5.0.0, OnnxConverter 0.23.0 und ONNX Runtime 1.24.4. Locked Restore mit transitivem Audit und Strict Release-Build (0 Warnungen / 0 Fehler). Die vier bisherigen Serving-Fälle stimmen in den eingebauten Klassen weiterhin überein. Im zweiten Fall liefern beide denselben angezeigten Modellscore, aber verschiedene `float`-Wahrscheinlichkeiten: **0,8866599** (ML.NET) gegenüber **0,88665986** (ORT), Differenz ca. **5,96 × 10⁻⁸**.

Die zusätzliche Prüfung wählt **absichtlich nach Sichtung** die größere der beiden Wahrscheinlichkeiten als konstruierten Grenzfall, nicht als fachlich kalibrierte Schwelle. Bei `p >= Schwelle` gibt ML.NET einen Hinweis, ORT nicht, obwohl die Differenz innerhalb der bisherigen numerischen Toleranz von 10⁻⁶ liegt. Ein expliziter dritter Status `Review` im künstlichen Band von ±10⁻⁶ hält hier **beide** Fälle zur Prüfung an. Bei fester Schwelle 0,5 werden benachbarte `float`-Werte, Gleichheit, klare Entscheidungen außerhalb des Bandes und ungültige Wahrscheinlichkeiten geprüft. [`MathF.BitIncrement`](https://learn.microsoft.com/en-us/dotnet/api/system.mathf.bitincrement?view=net-10.0) liefert den nächsten darstellbaren Wert, keine Dezimalrundung.

Zwei frische Prozessläufe und der unveränderte Wiederanlauf nach den roten Kontrollen ergaben byteidentische [Ausgaben](../../beispiele/mlnet-onnx-export/erwartet.txt), SHA-256 `c510d07fd99e37f86d21c9494e00e07958033f1c094c04a909405fcc6cb420b0`. Wechsel von `>=` zu `>` wurde bei Gleichheit rot; Deaktivieren des Bandes wurde bei der fachlichen Bandprüfung rot. Kein Vergleich anderer CPU-, GPU- oder Runtimepfade und keine Qualitätsbewertung des synthetisch trainierten Modells.

**Konsequenz:** Numerische Toleranz und Entscheidungsparität als zwei Gates prüfen. Implementiere fachliche Schwelle, Gleichheitsregel und Prüfung ungültiger Werte im Host und versioniere sie mit dem Modellvertrag. Ein Review-Band ist eine explizite Entscheidung mit Aufwand und Nebenwirkung: Es kann mehr Fälle zur Prüfung verschieben, und auch seine eigenen Ränder können abweichen. Breite und Vorgehen im Anwendungsfall anhand von Fehlerrisiko und Prüfkapazität wählen, nicht aus diesem Labor übernehmen. Für jede Zielruntime Grenzfälle und Abweichungen separat ausweisen. Das folgt der [Trennung der Verantwortlichkeiten im Handbuch, Kap. 9.2](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/02_Architekturplanung.md): Ein Modellwert ist noch keine Anwendungsentscheidung.

## Quellenprobe: ML.NET-Pooling ist keine Modellfreigabe

**Geprüft am 08.12.2026:** Quellstand [ML.NET v5.0.0, MIT](https://github.com/dotnet/machinelearning/tree/efefa92f4486a43047c5b47618885a71bf7f0967). [Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/machine-learning-model-predictions-ml-net) dokumentiert, dass ein einzelner `PredictionEngine` nicht threadsicher ist. Der Pool leiht für einen Aufruf eine Instanz aus und gibt sie in einem `finally` zurück. Das vermeidet einen gemeinsam genutzten Engine-Singleton; es ist **keine** Aussage darüber, welche Modellrevision einen fachlichen Vorgang verarbeitet. [Quellcode der Pool-Erweiterung](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/PredictionEnginePoolExtensions.cs#L39-L53).

**Dateiwechsel getrennt betrachten:** `FileModelLoader` hängt bei aktiviertem Watcher am `Changed`-Ereignis. Nach erfolgreichem Modellladen benachrichtigt er den alten Change Token; `PoolLoader` erstellt einen neuen Engine-Pool. In dieser Kette ist kein fachlicher Vergleich von Rohmerkmalen, Schwelle oder Golden Cases eingebaut. Ein erfolgreich geladenes ZIP ist deshalb noch keine fachlich abgenommene Modellrevision. [Dateilader](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/ModelLoaders/FileModelLoader.cs#L54-L92) · [Poolwechsel](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/PoolLoader.cs#L30-L44).

**Empfehlung für Blazor oder Avalonia:** Backend-Service statt Engines in den ViewModels. Vertrauenswürdige, unveränderliche Modellartefakte als Kandidaten laden und vor Aktivierung mindestens Hash, Merkmalsvertrag und Golden Cases auf der Zielplattform prüfen. Erst dann eine Revision für neue Anfragen aktivieren. Pro Inferenz dieselbe Revision für Modell, Merkmalaufbereitung, Entscheidungsschwelle und Ergebnisnachweis verwenden; alte Anfragen mit ihrer Revision abschließen. Für einen ersten Einsatz ist ein kontrollierter Neustart mit validiertem Artefakt oft einfacher als Hot Reload.

**Nächste Probe, noch nicht ausgeführt:** Zwei synthetische Modelle liefern absichtlich unterschiedliche Entscheidungen für denselben Grenzfall. Ein Prüfhaken hält einen Vorgang aus Revision A am Aufruf fest, während B validiert und aktiviert wird. Abnahme: A endet mit A, die nächste Anfrage benutzt B, und eine daten- oder schemainkompatible Revision kommt nie in den aktiven Pfad. Gepaarte Golden Cases und harte Qualitätsgrenzen orientieren sich an [Handbuch Kap. 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md); das dortige Effekte-freie [Checkpoint-Labor](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/checkpoints.py) prüft dauerhaft gespeicherten Zustand, nicht Modellbereitstellung. Keine Laufzeitaussage über Watcher-Verhalten, Parallelität beim Reload oder Latenz.

## Folgeprobe: Gruppensplit schützt nicht vor global gefitteter Vorverarbeitung

**Ausgeführt am 09.12.2026:** Linux x86_64, .NET SDK 10.0.404, Microsoft.ML 6.0.0, ausschließlich synthetische Daten. 40 Gruppen à zwei Zeilen, fünf gruppierte Folds, Seed 17. Alle Werte sind 1 oder 2, bis auf den Wert 100 in einer Gruppe. Ein einfacher SDCA-Regressionsschritt macht daraus eine ausführbare Cross-Validation-Pipeline; seine Güte ist **nicht** Gegenstand des Versuchs. Die Sonde liest den tatsächlich normalisierten Wert aus `ScoredHoldOutSet`. Beide Pfade prüfen identische Testzuordnungen; in keinem Fold überschneiden sich Trainings- und Testgruppen.

| Verfahren | Welche Daten bestimmen die Skalierung? | Normalisierter Testwert für 100 |
|---|---|---:|
| `NormalizeMinMax` als Teil des an `CrossValidate` übergebenen Estimators | Nur der Trainingsfold, dessen Rohwerte höchstens 2 sind | 99 |
| Absichtliche Negativkontrolle: `Fit` und `Transform` vor `CrossValidate` | Alle Daten; der spätere Testwert 100 hat den Maßstab mitbestimmt | 1 |

Bei `fixZero: false` wird hier nicht auf den Trainingsbereich begrenzt: `(100 − 1) / (2 − 1) = 99`. Der Wert oberhalb von 1 ist **kein** Nachweis für sich allein, sondern in dieser Fixture der erwartete Kontrollwert. Beide Durchläufe lieferten identische beobachtete Werte; das ist keine Aussage über Bitgleichheit trainierter Artefakte. Restore und Locked Restore ergaben denselben Lockfile-Hash. [Ausführbare Sonde](../../beispiele/mlnet-fold-vorverarbeitung/README.md).

**Folgerung:** Gruppensplit und Fit-Grenze sind zwei getrennte Anforderungen. In [ML.NET v6.0.0](https://github.com/dotnet/machinelearning/releases/tag/v6.0.0) fittet [`CrossValidateTrain`](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/TrainCatalog.cs#L89-L114) den übergebenen Estimator für jeden Fold neu. Einen vorher global gelernten Transform kann der Helper nicht rückgängig machen. Normalisierer, Imputation und datenabhängige Merkmalsauswahl in den jeweiligen Trainingspfad legen, außer ihre Parameter sind bewusst und nachweislich vorab fixiert. Der Gruppenschlüssel steuert hier nur den Split und ist kein Modellmerkmal. Ein zusätzlicher Zeit-/Label-Stichtag und ein unangetastetes Abschlussholdout bleiben unabhängige Anforderungen. Vgl. [Handbuch Kap. 11.5 zur Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) und [Vorverarbeitungsfallen in der scikit-learn-Dokumentation](https://scikit-learn.org/1.9/common_pitfalls.html#data-leakage).
