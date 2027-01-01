---
title: "ML.NET nach ONNX: Was darf das fertige Modell als Eingabe verlangen?"
kind: guide
updated: 2027-01-01
tags: [dotnet, mlnet, onnx, serving, testing]
description: "Ein C#-Labor trennt Trainingsschema, tatsächliche Ein- und Ausgaben des ONNX-Graphs und numerische Prüfung."
---

# ML.NET nach ONNX: Was darf das fertige Modell als Eingabe verlangen?

Beim Training steht in jeder Zeile das richtige Ergebnis, das `Label`. Im späteren Betrieb kennt die Anwendung dieses Ergebnis noch nicht: Das Modell soll es gerade vorhersagen. Darum muss das **Serving-Schema**, also der Eingabevertrag im Betrieb, ohne Trainingslabel auskommen.

## Direkt ausprobieren

Mit Git und .NET SDK 10.0.404. Der erste Restore braucht Zugang zu NuGet oder einen vollständigen Paketcache. Das [C#-Labor](../../beispiele/mlnet-onnx-export/README.md) erzeugt seine Trainingsdaten selbst und exportiert das Modell im Arbeitsspeicher.

```sh
git clone https://github.com/MaikHo/AI-KnowledgeBase.git
cd AI-KnowledgeBase/beispiele/mlnet-onnx-export
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet run -c Release --no-build
```

| Export | Was die ONNX-Runtime-Metadaten angeben |
| --- | --- |
| Trainingsschema, Ausgaben nicht eingeschränkt | `A`, `B` und `Label` als Eingänge; neben dem Ergebnis auch Zwischenausgaben. |
| Trainingsschema, Ausgaben explizit ausgewählt | Nur Klasse, Score und Wahrscheinlichkeit als Ausgaben. `Label` steht **weiterhin** in den Eingangsmetadaten. |
| Leere `IDataView` mit reinem Serving-Schema sowie ausgewählte Ausgaben | Eingänge nur `A` und `B`. Der bereits trainierte Transformer wird exportiert, ohne neu zu trainieren. |

Die Befunde lesen den **tatsächlich exportierten Graphen**, nicht bloß die C#-Klasse. Das Beispiel prüft zusätzlich dieselben vier Rohmerkmalsfälle in ML.NET und ONNX Runtime. Einer enthält `B = NaN`: Die trainierte Imputation muss in beiden Pfaden ausführbar sein. Die Referenz prüft gleiche Klassen und getrennte numerische Toleranzen für Score und Wahrscheinlichkeit.

**Gegenprobe:** Im dritten `ConvertToOnnx`-Aufruf in einer Kopie die leere `IDataView` wieder durch `training` ersetzen. Die Auswahl der Ausgaben bleibt unverändert. `SERVING-SCHEMA` muss fehlschlagen, weil der Eingang `Label` zurückkommt.

**Erneut ausgeführt am 09.12.2026:** Linux x64/CPU, .NET SDK 10.0.404, ML.NET 5.0.0, OnnxConverter 0.23.0 und ONNX Runtime 1.24.4. Locked Restore aus vorhandenem Cache, Release-Build ohne Warnungen und Fehler; Ausgabe bytegleich zur Referenz. Die Gegenprobe scheiterte am erwarteten Schema-Gate. Kein Lauf auf macOS, Windows oder GPU.

## Was du im eigenen Projekt getrennt abnehmen solltest

1. **Schema:** Welche Ein- und Ausgänge meldet das ausgelieferte Modell tatsächlich? Prüfe Namen, Typ und Form gegen eine explizite Liste. Die Ausgabeauswahl ersetzt keine Prüfung der Eingänge.
2. **Einheiten und Vorverarbeitung:** Schicke dieselben Rohmerkmale durch beide Pfade. Nimm bewusst einen Fall mit fehlendem Wert. Das Labor prüft Imputation und Skalierung, aber kein CSV-Parsing und keine fachlichen Einheiten.
3. **Entscheidung:** Ein erfolgreicher Format- und Zahlenvergleich schützt nicht automatisch vor einer unterschiedlichen Entscheidung an der [fachlichen Schwelle](mlnet-onnx-entscheidungsschwelle.md).

Nicht jeder ML.NET-Trainer oder Transformer ist nach ONNX exportierbar. Der Befund gilt für die getestete Pipeline und ihre Paketversionen.

## Modellwechsel: Dateiwächter und fachliche Freigabe trennen

**Quellenstand 13.12.2026, Microsoft.Extensions.ML 5.0.0:** Ein einzelner `PredictionEngine` ist [nicht threadsicher](https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/serve-model-web-api-ml-net). Beim Dateireload baut [PoolLoader](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.Extensions.ML/PoolLoader.cs) einen neuen Pool. [ReturnPredictionEngine](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.Extensions.ML/PredictionEnginePool.cs) ermittelt den Pool jedoch bei der Rückgabe erneut, und die [Rückgabepolicy](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.Extensions.ML/PredictionEnginePoolPolicy.cs) vergleicht keine Modellgeneration. Daraus ergibt sich ein mögliches Überlappen: Eine vor dem Reload ausgeliehene Engine kann nach dem Wechsel in den neuen Pool zurückgegeben werden. Auch der [komfortable Predict-Aufruf](https://github.com/dotnet/machinelearning/blob/v5.0.0/src/Microsoft.Extensions.ML/PredictionEnginePoolExtensions.cs) nutzt diese Rückgabe. Das ist eine Ableitung aus dem Quellcode, kein beobachteter Laufzeitfehler und keine Aussage über spätere Versionen.

**Ursprünglicher Abnahmeplan (13.12.2026):** Zwei synthetische Modelle M1 und M2 liefern für dieselbe Eingabe unterscheidbare Werte. Eine M1-Engine ausleihen, bis zum nachgewiesenen M2-Poolwechsel halten und erst dann zurückgeben. Prüfen, ob anschließende Aufrufe noch M1 liefern. Eine nicht ladbare Datei darf die zuletzt freigegebene Generation nicht ablösen. Wenn ein strikter Versionswechsel gefordert ist, Empfehlung: Modell, Vorverarbeitung und Schwelle als validierten Satz aktivieren; pro Anfrage genau eine Generation binden und protokollieren. Alte Aufrufe dürfen auf ihrer Generation fertig werden, aber ihre Engine nicht in die neue zurückgeben. Das ist ein Betriebsvertrag für native ML.NET-Modelle; das obige ONNX-Schemalabor prüft ihn nicht.

## Praxisprobe: ML.NET 6 gibt Engines an ihre Ursprungsgeneration zurück

**Geprüft am 29.12.2026:** Die oben beschriebene Überlappung wurde am ausgeführten Paket Microsoft.Extensions.ML 5.0.0 und 6.0.0 mit .NET SDK 10.0.404 unter Linux x64 untersucht. Die endgültigen Locked-Release-Profile liefen je dreimal mit identischem Ergebnis. Beide Modelle besitzen dieselbe Eingabeklasse; eine reine CopyColumns-Transformation liefert für dieselbe Eingabe entweder A=11 (M1) oder B=22 (M2). Der eigene [reproduzierbare Versuch](../../beispiele/mlnet-pool-generation/README.md) nutzt den echten PredictionEnginePool über DI, einen kontrollierten ModelLoader und einen synchron ausgelösten Change Token. Kein Training, keine Annahme über reale Modellgüte.

| Schritt | Paket 5.0.0 | Paket 6.0.0 |
| --- | --- | --- |
| M1-Engine ausleihen | 11 | 11 |
| Wechsel auf M2 auslösen, neue Engine ausleihen und behalten | 22 | 22 |
| M1-Engine zurückgeben, weitere Engine ausleihen | 11 | 22 |
| Weitere Engine ist exakt dasselbe Objekt wie die alte M1-Engine | ja | nein |

Die neue Engine wird während der Rückgabe bewusst nicht zurückgelegt, damit sie den Effekt im Pool nicht verdeckt. In Version 5 ist damit eine alte Vorhersage **nach bestätigtem Wechsel** tatsächlich wieder aufgetreten. In Version 6 wurde im gleichen Ablauf keine alte Engine erneut ausgeliehen. Die Paketversionen sind durch die Projekt-/Lockdateien und die Wiederherstellung festgelegt; beide Assemblies melden die AssemblyVersion 1.0.0.0 und sind darüber allein nicht unterscheidbar.

**Originalcode:** [5.0.0: PoolLoader](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/PoolLoader.cs) tauscht den Pool, [ReturnPredictionEngine](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/PredictionEnginePool.cs) greift bei der Rückgabe auf den aktuellen Pool zu. [6.0.0: PoolLoader](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.Extensions.ML/PoolLoader.cs) erfasst beim Ausleihen den Ursprung in einer ConditionalWeakTable; Return nutzt diesen Pool, nicht den gerade aktuellen. Der alte Pool wird beim Wechsel entsorgt; auch das alte ITransformer-Modell wird entsorgt, falls es IDisposable implementiert und nicht identisch mit dem neuen Modell ist. [PredictionEnginePool 6](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.Extensions.ML/PredictionEnginePool.cs) verwendet diese Methoden.

**Grenze:** Der Test löst den Wechsel deterministisch aus; er testet keine realen Dateiwächterereignisse, kein fehlerhaftes ZIP, keine parallele echte Vorhersage während der Entsorgung eines IDisposable-Modells und keine Zielplattform außer Linux x64. Der [Dateilader 6.0.0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.Extensions.ML/ModelLoaders/FileModelLoader.cs) tauscht im Quellcode weiterhin den Token vor LoadModel und signalisiert ihn nur nach erfolgreichem Laden. Die Fehlerhypothese beim anschließenden gültigen Reload ist in der folgenden separaten Dateiwächterprobe geprüft. Ein fachlich abgenommener Wechsel erfordert weiterhin Modellidentität, Vorverarbeitung, Schwelle und getestete Lebensdauer laufender Anfragen. Ein Upgrade allein ist keine solche Abnahme.

## Praxisprobe: Nach Dateiladefehler kann der Pool alt bleiben

**Geprüft am 29.12.2026:** Die Rückgabe an die Ursprungsgeneration in Microsoft.Extensions.ML 6.0.0 behebt nicht automatisch die Fehlerbehandlung beim Datei-Reload. [FileModelLoader 5.0.0](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/ModelLoaders/FileModelLoader.cs) und [6.0.0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.Extensions.ML/ModelLoaders/FileModelLoader.cs) sind in dieser Datei am identischen Blob `ff19eb96841a3aab87681da6650791676a131dc2` belegt.

In WatcherChanged wird der neue ReloadToken **vor** LoadModel abgelegt. Erst nach erfolgreichem LoadModel signalisiert previousToken.OnReload(); bei Fehler bleibt das bisherige Modell erhalten, der zuvor registrierte Token aber ungesignalisiert. Der nächste erfolgreiche Ladevorgang signalisiert den inzwischen neuen Token. [PoolLoader 5](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/PoolLoader.cs) und [PoolLoader 6](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.Extensions.ML/PoolLoader.cs) registrieren den Wechsel über ChangeToken.OnChange. [GetModel in 6.0.0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.Extensions.ML/PredictionEnginePool.cs) liest dagegen direkt das Loader-Modell. Diese Trennung erklärt, weshalb ein erfolgreicher Datei-Load allein keinen erfolgreichen Poolwechsel beweist.

Der eigene [ausführbare C#-Versuch](../../beispiele/mlnet-file-reload/README.md) verwendet echte Dateiwächterereignisse auf Linux x64, SDK 10.0.404, Locked-Pakete 5.0.0 und 6.0.0. Drei native, synthetische CopyColumns-Modelle lesen für dieselbe Eingabe A=11, B=22 oder C=33. Die gültigen Modelldateien werden in-place geschrieben; die Negativkontrolle ersetzt M1 zunächst durch vier ungültige Bytes. Der Versuch wartet auf neue Fehler- bzw. Abschlusslogs, liest das Loader-Modell über Transform und hält zwei unterschiedliche Engines gleichzeitig ausgeliehen. Beide Paketprofile lieferten in je zwei endgültigen Läufen bytegleich:

| Vorgang | GetModel().Transform | Zwei gleichzeitig ausgeliehene Engines |
| --- | ---: | ---: |
| Kontrolle: initial M1 | 11 | 11 / 11 |
| Kontrolle: gültiges M2 | 22 | 22 / 22 |
| Kontrolle: gültiges M3 | 33 | 33 / 33 |
| Fehlerzweig: initial M1 | 11 | 11 / 11 |
| Nicht ladbare Datei, Error-Log | 11 | 11 / 11 |
| Gültiges M2, neuer Abschlusslog | 22 | 11 / 11 |
| Gültiges M3, neuer Abschlusslog | 33 | 11 / 11 |
| Separat neu aufgebauter Provider mit M3 | nicht geprüft | eine Engine: 33 |

**Fachliche Konsequenz:** Ein Log „Reload completed“, ein aktueller Modellhash am Loader und ein erfolgreiches Predict ohne Fehler sind einzeln keine Abnahme des aktiven Pools. Verwende nach jedem Wechsel (insbesondere nach fehlgeschlagenem Reload) eine unterscheidbare Golden-Case-Vorhersage durch den tatsächlich genutzten Pool als Freigabegate. Bei Abweichung keine neue Generation als aktiv ausweisen; validierten Provider getrennt vorbereiten, an der Anwendungsgrenze bewusst umschalten und laufende Anfragen der alten Generation kontrolliert beenden. Im Labor liefert ein neu aufgebauter Provider mit gültiger M3-Datei tatsächlich 33; das ist kein Nachweis eines unterbrechungsfreien oder threadsicheren Live-Wechsels.

**Grenze:** Der Test wartet auf tatsächlich neue Log-Ereignisse und eine begrenzte Ruhephase; er garantiert keine vollständige Dateiwächter-Ereignisabdeckung. Keine parallelen Predict-Aufrufe, keine entsorgbaren nativen Modellressourcen, keine atomare Dateiumbenennung, keine Last-, Windows-, macOS- oder ONNX-Runtime-Messung. Kein Fix am Upstream-Paket behauptet. Der kontrollierte Tokenversuch im vorigen Abschnitt und diese reale Datei-Fehlerprobe sind getrennte Tests.

## Praxisprobe: Dateiersatz ist kein bestätigter Modellreload

**Geprüft am 31.12.2026:** Auch eine vollständig vorab erzeugte, gültige Ersatzdatei kann an der Reload-Grenze scheitern, ohne dass ein Ladefehler auftritt. In beiden gepinnten Paketständen [5.0.0, L54–61](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/ModelLoaders/FileModelLoader.cs#L54-L61) und [6.0.0, L54–61](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.Extensions.ML/ModelLoaders/FileModelLoader.cs#L54-L61) registriert `FileModelLoader` nur den `Changed`-Handler. `Renamed` und `Created` sind keine zusätzlichen Handler. Das ist eine andere Fehlerklasse als der zuvor untersuchte Tokenwechsel nach fehlerhaftem Laden.

Der [.NET-10.0.15-Linux-Watcher](https://github.com/dotnet/runtime/blob/a3788b71495457354b64ca8040b6ded5ff6ca4f9/src/libraries/System.IO.FileSystem.Watcher/src/System/IO/FileSystemWatcher.Linux.cs#L696-L746) unterscheidet Modifikation von zusammengehörenden Move-Ereignissen. Ein erkanntes Move-Paar kann `Renamed` ergeben; `Changed` wird für andere Ereignisarten erzeugt. [Filter und separate Handler](https://github.com/dotnet/runtime/blob/a3788b71495457354b64ca8040b6ded5ff6ca4f9/src/libraries/System.IO.FileSystem.Watcher/src/System/IO/FileSystemWatcher.cs#L408-L444) behandeln beim Rename alten und neuen Namen. [API-Dokumentation zu Renamed](https://learn.microsoft.com/en-us/dotnet/api/system.io.filesystemwatcher.renamed?view=net-10.0) und [Changed](https://learn.microsoft.com/en-us/dotnet/api/system.io.filesystemwatcher.changed?view=net-10.0) sind ebenfalls getrennt.

Mit dem bestehenden [C#-Labor, Modus `rename`](../../beispiele/mlnet-file-reload/README.md#dateiersatz-per-rename) erzeugen wir vor Start beider Watcher M1 und M2. `File.Move(staged, active, overwrite: true)` ersetzt M1 am gleichen Pfad innerhalb desselben privaten temporären Verzeichnisses. Ein unabhängiger .NET-Watcher mit demselben Dateinamenfilter bestätigt den konkreten Rename von `staged.zip` nach `active.zip`. Dann wird eine Sekunde lang auf weitere Ereignisse bzw. Loaderlogs beobachtet. Die tatsächlich publizierten Bytes werden mit M2 verglichen, die Datei separat deserialisiert, und zwei Engine-Objekte gleichzeitig gehalten. Anschließend dient ein in-place geschriebener M3 als Positivkontrolle, die auf einen tatsächlich neuen Reload-Abschluss wartet.

| Beobachtung (Linux, beide Paketstände) | Datei deserialisiert | Loader | Zwei Pool-Engines |
| --- | ---: | ---: | ---: |
| Initial | 11 | 11 | 11 / 11 |
| Rename bestätigt; innerhalb 1 s kein Changed oder Created, kein neuer Reload-Abschluss oder Fehler | 22 | 11 | 11 / 11 |
| In-place-Positivkontrolle; Changed und neuer Reload-Abschluss belegt | 33 | 33 | 33 / 33 |

Die Paketprofile liefen mit .NET SDK 10.0.404 / Runtime 10.0.15 in je zwei endgültigen lokalen Locked-Release-Läufen bytegleich (0 Warnungen/0 Fehler beim Build); die früheren Fehlerproben bleiben unverändert und die Referenzausgaben stimmen ebenfalls. Die gültige Datei M2 war am erwarteten Pfad tatsächlich vorhanden; trotzdem blieb der aktive Inferenzzustand im untersuchten Fenster M1. Der unabhängig gelesene Inhalt am Pfad und ein Watcher-Ereignis sind folglich **kein Aktivierungsnachweis**. Das anschließende M3 ist keine Wiederholung von M2 und kein Nachweis einer automatischen Reparatur verloren gegangener Änderungen.

**Betriebsentscheidung:** Modell in einer separaten Generation vorbereiten, Dateipfad/Hash und Schema bestimmen, ggf. den neuen Provider ausdrücklich laden, dieselben Golden Cases am tatsächlich genutzten Inferenzpfad prüfen und erst danach den aktiven Generationseintrag ändern. Ein Watcher ist ein Anlass zum erneuten Abgleich, kein dauerhaftes Journal erfolgreicher Modellaktivierungen. Diese Empfehlung passt zu den getrennten Bewertungskriterien in [Handbuch 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md); das Handbuch ist hier kein Nachweis für Dateiwächter oder Modellwechsel.

**Grenzen:** Keine allgemeine Garantie für ausbleibende Events nach mehr als einer Sekunde; keine quantitative Verzögerungs-, Event-Verlust- oder Lastmessung, keine Übertragung auf macOS/Windows/Netzlaufwerke. Kein Crash-/fsync-/Dauerhaftigkeitsnachweis, keine sichere Schreiboperation in fremden Ordnern, kein produktiver Live-Wechsel oder Parallel-Predict-Test. Der Versuch enthält nur synthetische native ML.NET-Transformationen, keine ONNX-Inferenz. Er behauptet keinen Upstream-Fix.

## Praxisprobe: Fehlende Ausgabespalten können still gültige DTO-Werte hinterlassen

**Geprüft am 01.01.2027:** Ein erfolgreich konstruiertes `PredictionEngine<TSrc,TDst>`-Objekt und ein erfolgreiches Predict bestätigen nicht automatisch, dass der Transformer alle fachlich erwarteten Ausgaben produziert hat. ML.NET bindet das Output-DTO (den C#-Ergebnistyp) an die tatsächlichen Ausgabespalten des Transformers. Die Option `IgnoreMissingColumns` ist in 5.0.0 und 6.0.0 standardmäßig true; das [API-Dokument](https://learn.microsoft.com/dotnet/api/microsoft.ml.modeloperationscatalog.createpredictionengine) allein lässt die Richtung des Fehlens weniger deutlich erkennen als die Implementierung.

In den gepinnten [PredictionEngine-Quellen 5.0.0](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.ML.Data/Prediction/PredictionEngine.cs#L108-L129) und [6.0.0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Prediction/PredictionEngine.cs#L108-L129) wird das Mapping mit dem tatsächlichen Schema aufgebaut. Der jeweils bytegleiche [TypedCursorable 5.0.0](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.ML.Data/DataView/TypedCursor.cs#L98-L124) / [6.0.0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/DataView/TypedCursor.cs#L98-L124) iteriert die angeforderten DTO-Spalten. Fehlt eine davon im tatsächlichen `IDataView`, überspringt er sie mit der Standardoption. Bei false wirft er stattdessen einen Schemafehler. Vorhandene, aber inkompatibel typisierte Spalten werden auch mit true zurückgewiesen. Die [FillValues-Implementierung](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/DataView/TypedCursor.cs#L529-L533) schreibt ausschließlich die akzeptierten Setter. Das [Predict(ref)-Verfahren](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Prediction/PredictionEngine.cs#L67-L81) kann ein existierendes DTO wiederverwenden; das [Predict ohne ref](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Prediction/PredictionEngine.cs#L153-L162) erstellt ein neues.

Bei `PredictionEnginePool` ist die Option ebenfalls relevant. Die [Pool-Policy 5.0.0](https://github.com/dotnet/machinelearning/blob/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.Extensions.ML/PredictionEnginePoolPolicy.cs#L35-L40) nutzt den Standardaufruf. [6.0.0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.Extensions.ML/PredictionEnginePoolPolicy.cs#L35-L42) setzt OwnsTransformer bewusst auf false; die [Option IgnoreMissingColumns](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Prediction/PredictionEngine.cs#L182-L202) bleibt damit auf true. Die Korrektur der Engine-Generationen ist kein striktes Schema-Gate.

Unser [ausführbares C#-Labor](../../beispiele/mlnet-output-schema/README.md) verwendet zwei echte, gesperrte Paketprofile mit Microsoft.ML und Microsoft.Extensions.ML 5.0.0 / 6.0.0 sowie zwei deterministische CopyColumns-Transformer (kein Training). Beide liefern Score, nur einer liefert Probability. Die vollständige Variante berechnet für Eingabe A=11 und B=0.75 die Werte 11 und 0.75; diese Zahlen sind reine Testdaten und keine Modellwahrscheinlichkeit. Das fehlende Feld wird am tatsächlichen Schema vor dem Aufruf nachgewiesen. Beide Versionen ergaben in je zwei abschließenden lokalen Läufen dieselbe Ausgabe:

| Fall | Score | Probability / Ergebnis |
| --- | ---: | --- |
| Vollständiges Schema, strict | 11 | 0.75 |
| Fehlende Spalte, Standard, frischer DTO | 11 | 0, nicht geschrieben |
| Fehlende Spalte, Standard, ref auf vorher vollständigen DTO | 22 | 0.75, alter Wert derselben Instanz |
| Fehlende Spalte, Standard, DTO mit Initialwert −1 | 11 | −1, nicht geschrieben |
| Fehlende Spalte, strict | – | ArgumentOutOfRangeException bei Engine-Erstellung |
| Vorhandene float-Spalte gegen int-Member, Standard | – | InvalidOperationException bei Engine-Erstellung |
| Vollständiges Modell, strict, DTO verlangt nur Score | 11 | Modell-Zusatzspalte erlaubt |
| Tatsächlicher Pool mit fehlender Spalte, frischer DTO | 22 | 0, nicht geschrieben |

**Konsequenz:** Null bzw. 0 kann ein fachlich gültiger Wert sein, und ein alter Wert kann plausibel aussehen. Ein erfolgreiches Predict, ein plausibler numerischer Wert oder ein HTTP 200 genügen daher nicht als Ausgabevertrag. Lege vor Aktivierung und pro Modellgeneration explizit fest, welche Namen, Roh-/Vektortypen und Formen erforderlich sind, und prüfe diese gegen das tatsächliche Ausgabeschema der Serving-Eingabe. Für die direkte Engine ist `IgnoreMissingColumns = false` ein zusätzliches defensives Gate für die **angeforderten** DTO-Spalten, kein vollständiger Gleichheitsvergleich aller Modellspalten und kein Form-/Wertevalidierungsnachweis. Ein Pool mit Standardoption benötigt dieselbe explizite Schemaabnahme vor Freigabe und Golden Cases durch den tatsächlich genutzten Inferenzpfad. Initialwerte oder NaN als Sentinel sind kein Ersatz für die Schemaprüfung. Validierung der fachlichen Bedeutung und Schwellenlogik ist ein getrenntes Erfolgskriterium.

**Grenze:** .NET SDK 10.0.404 / Runtime 10.0.15, Linux x64, beide Profile Locked Restore und Release-Build 0 Warnungen/0 Fehler. Keine tatsächliche Klassifikation, kein trainiertes Modell, kein ONNX-/HTTP-, Nebenläufigkeits-, Reload-, Windows-/macOS- oder Leistungstest. Keine Belege für jeden möglichen Vektor- und Schemafehler; der Typ- und Namensbefund wurde nur in diesen kontrollierten Fällen ausgeführt. Die betriebliche Empfehlung passt zu den separaten harten Gates und repräsentativen Aufgaben in [Handbuch 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md), das Handbuch ist kein Beleg für den ML.NET-DTO-Vertrag. Keine upstream Korrektur behauptet.

## Praxisprobe: Ein Klassenschlüssel ist ohne Mapping nicht stabil

**Geprüft am 01.01.2027:** Ein numerischer Klassenwert kann bei zwei separat gefitteten ML.NET-Transformern unterschiedliche fachliche Bedeutungen haben, obwohl Datentyp und Anzahl der Kategorien gleich sind. `MapValueToKey` lernt eine pro Spalte gültige Zuordnung; Schlüssel sind einsbasiert, unbekannte Werte werden als fehlender Schlüssel abgebildet. `MapKeyToValue` nutzt die `KeyValues`-Annotation. Siehe [Originaldokumentation der API](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.conversionsextensionscatalog.mapvaluetokey) und [Estimator 6.0.0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Transforms/ValueToKeyMappingEstimator.cs#L30-L70). Die vier geprüften Quelldateien (`ValueToKeyMappingEstimator`, `ValueToKeyMappingTransformer`, dessen `Impl`, `KeyToValue`) sind im gepinnten [5.0.0-Stand](https://github.com/dotnet/machinelearning/tree/efefa92f4486a43047c5b47618885a71bf7f0967/src/Microsoft.ML.Data/Transforms) und 6.0.0-Stand bytegleich.

Der [ausführbare C#-Versuch](../../beispiele/mlnet-key-mapping/README.md) passt dieselbe Pipeline an zwei Reihenfolgen an: A = zebra, amber, blue; B = blue, amber, zebra. Bei `ByOccurrence` (Standard) bestimmt das erste Auftreten die IDs. Bei `ByValue` sortiert der [Text-Builder](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Transforms/ValueToKeyMappingTransformerImpl.cs#L111-L137) ordinal **nach** dem Sammeln. Der [Train-Pfad](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Transforms/ValueToKeyMappingTransformer.cs#L548-L638) begrenzt die Sammlung; ein Limit kann deshalb die Kategorieauswahl schon vor der Sortierung ändern. `keyData` kann ein getrennt festgelegtes Mapping vorgeben. Die Probe liest die tatsächliche Metadatenannotation und die Rückwandlung aus dem Transform-Ergebnis.

| Fit-Profil | KeyValues (Schlüssel 1, 2, …) | amber / blue / zebra |
| --- | --- | --- |
| A, ByOccurrence | zebra, amber, blue | 2 / 3 / 1 |
| B, ByOccurrence | blue, amber, zebra | 2 / 1 / 3 |
| A und B, ByValue | amber, blue, zebra | 1 / 2 / 3 |
| A, ByValue, maximal 2 | amber, zebra | 1 / 0 / 2 |
| B, ByValue, maximal 2 | amber, blue | 1 / 2 / 0 |
| B mit explizitem keyData A | zebra, amber, blue | 2 / 3 / 1 |
| A, gespeichert und geladen | zebra, amber, blue | 2 / 3 / 1 |

In allen acht Ausführungsprofilen ergeben der unbekannte Text `other` und leerer Text Schlüssel 0; die Rückwandlung ist leer. Ein durch das Limit ausgeschlossenes Label hat hier ebenfalls 0. Das stimmt mit der [Text-KeyMapper-Implementierung](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Transforms/ValueToKeyMappingTransformerImpl.cs#L640-L666) und dem [Metadatenvertrag der Rückwandlung](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Transforms/KeyToValue.cs#L225-L260) überein. `ByValue` ist **keine Garantie einer identischen Kategorieauswahl**, wenn sich das zulässige Vokabular oder dessen Erfassung ändert.

**Abnahme im Betrieb:** Nutze fachliche Labels statt hartcodierter numerischer Schlüssel; versioniere das Kategorienmapping mit dem Modell bzw. dem vollständigen Transformationsvertrag. Bei einem Vergleich zweier Modelle prüfe Label-Mapping und bei Klassifikatoren zusätzlich die tatsächliche Score-Slot-Zuordnung für jede Klasse. Unbekannte bzw. nicht abgedeckte Kategorien explizit behandeln, nicht stillschweigend einer bekannten Klasse zuordnen. Der sicherste Vergleich ist eine Golden-Case-Prüfung mit fachlich eindeutigen Klassen, nicht allein die Anzahl oder der Typ der Scores. Der [Handbuchabschnitt Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) zur getrennten, gepaarten Abnahme passt dazu.

**Prüfumfang:** Locked-Paketprofile 5.0.0 und 6.0.0, SDK 10.0.404, Runtime 10.0.15, Linux x64, je acht echte Transformationsfälle in zwei bytegleichen lokalen Läufen. Das Modell besteht nur aus Value/Key-Transformationen; kein trainierter Klassifikator, Score-Vektor, ONNX-Export, tatsächlicher Pool-Wechsel, Plattform- oder Lastnachweis. Ein Save/Load im MemoryStream bestätigt die Zuordnung für diese Probe, keine Dateisystem- oder Crash-Dauerhaftigkeit. Die API-spezifische Probe benötigt kein synthetisches Python-Gegenstück.

## Praxisprobe: Ein Score-Slot ist ohne Modellmapping keine Klasse

**Geprüft am 01.01.2027:** Auch wenn zwei trainierte Klassifikatoren denselben Ausgabetyp `Vector<Single>` mit genau drei Einträgen liefern, kann der gleiche Index eine andere Klasse meinen. Der [Originalscorer in ML.NET 6.0.0](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Scorers/MulticlassClassificationScorer.cs#L405-L427) greift auf `KeyValues` des Trainingslabels zu. Er übernimmt diese Werte nur unter den passenden Bedingungen als `SlotNames` der Score-Ausgabespalte: [Vektorgröße, Texttyp und Mapping](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Scorers/MulticlassClassificationScorer.cs#L477-L508). Der [PredictedLabel-Getter](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Scorers/MulticlassClassificationScorer.cs#L562-L594) bildet Argmax auf den einsbasierten Schlüssel ab. Der [SDCA-Trainer](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.StandardTrainers/Standard/SdcaMulticlass.cs#L159-L170) deklariert Score als Vektor und PredictedLabel als Schlüssel. Beide Dateien sind im tatsächlich verglichenen [5.0.0-Stand](https://github.com/dotnet/machinelearning/tree/efefa92f4486a43047c5b47618885a71bf7f0967/src) und 6.0.0-Stand bytegleich.

Der [ausführbare C#-Versuch](../../beispiele/mlnet-score-slots/README.md) trainiert pro Profil einen echten `SdcaMaximumEntropy`-Klassifikator mit 60 künstlichen Zeilen, drei orthogonalen Merkmalen, einem Thread und einer festen Seed-Vorgabe. Die drei Kontrollzeilen stehen fachlich für zebra, amber und blue. `MapValueToKey` lernt das Mapping, `MapKeyToValue` dekodiert PredictedLabel. Aus der tatsächlichen Transformationsausgabe lesen wir beide Annotationen, die Score-Vektorlänge und den eindeutigen größten endlichen Score. Die bewusst falsche Negativkontrolle verwendet dagegen immer das Label-Array aus Modell A, ohne das aktuelle Modell zu befragen.

| Fit-Profil | Score.SlotNames | Argmax-Index für zebra / amber / blue | Dekodierung mit altem Array A |
| --- | --- | --- | --- |
| A, ByOccurrence | zebra, amber, blue | 0 / 1 / 2 | zebra, amber, blue |
| B, ByOccurrence | blue, amber, zebra | 2 / 1 / 0 | blue, amber, zebra |
| A und B, ByValue | amber, blue, zebra | 2 / 0 / 1 | blue, zebra, amber |
| B mit explizitem Vokabular A | zebra, amber, blue | 0 / 1 / 2 | zebra, amber, blue |
| A nach Save/Load | zebra, amber, blue | 0 / 1 / 2 | zebra, amber, blue |

Die mit dem **jeweils aktuellen Modell** dekodierte Ausgabe ist in allen sechs erfolgreich trainierten/geprüften Profilen zebra, amber, blue. Alle Score-Vektoren haben drei endliche Werte, und PredictedLabel ist jeweils Argmax + 1. Das hartcodierte Array A interpretiert im B-Profil zwei von drei eindeutigen Kontrollklassen falsch, beim sortierten Mapping drei von drei. Die eigentliche Inferenz kann also konsistent sein, während der nachgelagerte Verbraucher falsche Fachlabels erzeugt. Eine zusätzliche Gegenprobe bestätigt, dass ein `keyData` mit zwei Spalten in beiden Versionen abgewiesen wird; die erfolgreiche Kontrolle verwendet ein separates Vokabular mit nur einer Spalte (siehe [ValueToKeyMappingEstimator](https://github.com/dotnet/machinelearning/blob/6eff5ccedce81728c927bfa0155284aadd38531d/src/Microsoft.ML.Data/Transforms/ValueToKeyMappingEstimator.cs#L155-L162)).

**Abnahme im Betrieb:** Behandle die Slot-Reihenfolge als Teil des versionsgebundenen Modellvertrags. Vor der Aktivierung eines neuen Klassifikators tatsächliche Ausgabespalten, Typen, Vektorgröße und eindeutige fachliche Slot-Namen zusammen prüfen und durch Golden Cases absichern. Wenn SlotNames fehlen, nicht auf eine ausgedachte Reihenfolge ausweichen; ein explizit geprüftes Mapping ist erforderlich. Das [Handbuchkapitel 11.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) zur vergleichbaren Evaluation und getrennten harten Gates widerspricht dieser Empfehlung nicht. Bei einer ONNX-Ausgabe den tatsächlich exportierten Metadaten- bzw. Ausgabevertrag separat prüfen; die ML.NET-Annotation belegt ihn nicht automatisch.

**Prüfumfang:** Locked-Paketprofile Microsoft.ML 5.0.0 und 6.0.0, SDK 10.0.404 / Runtime 10.0.15, Linux x64. Je sieben echte Fälle (sechs Modellprofile und eine negative Vokabularprüfung), zwei identische lokale Protokolle je Profil. Keine Score-Betrags-, Kalibrierungs-, unabhängige Generalisierungs-, ONNX-, HTTP-, Pool-, Parallelitäts- oder Dateisystemabnahme. Save/Load im MemoryStream; kein neuer Modellserver oder Produktivzugriff. API-spezifische .NET-Probe, bewusst kein simuliertes Python-Ersatzmodell.

## Quellen

- Microsoft: [Modelle speichern und nach ONNX exportieren](https://learn.microsoft.com/dotnet/machine-learning/how-to-guides/save-load-machine-learning-models-ml-net) und [ConvertToOnnx](https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.onnxexportextensions.converttoonnx).
- [ONNX Runtime: InferenceSession](https://onnxruntime.ai/docs/api/csharp/api/Microsoft.ML.OnnxRuntime.InferenceSession.html) zur Laufzeitabfrage der Ein- und Ausgänge.
