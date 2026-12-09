# Fold-lokale gegenüber globaler Vorverarbeitung (ML.NET)

Kleines Labor mit synthetischen Zahlen. Benötigt .NET SDK 10.0.404 und beim ersten Restore Zugriff auf NuGet.org.

```sh
dotnet restore --locked-mode
dotnet run -c Release --no-restore
```

Der Lauf wirft bei falscher Gruppenaufteilung, abweichenden Fold-Identitäten zwischen den beiden Pfaden oder falschen Kontrollwerten einen Fehler. Erwartetes Resultat (Linux x86_64, 09.12.2026, zweimal bestätigt):

```text
Folds=5, Gruppen=40, Testzeilen=80, Überschneidungen=0
Extremwert 100 in vorenthaltenem Fold (nullbasiert=4), Trainingsmaximum=2
Pro Fold gefittet=99; mit globalem Vorab-Fit=1
```

Keine realen Daten, keine Model-Zoo-Downloads, kein Benchmark. Die absichtlich globale Normalisierung ist eine Negativkontrolle, keine Empfehlung. [Einordnung im Fachartikel](../../wissen/dotnet/mlnet-klassifikation.md#folgeprobe-gruppensplit-schützt-nicht-vor-global-gefitteter-vorverarbeitung).
