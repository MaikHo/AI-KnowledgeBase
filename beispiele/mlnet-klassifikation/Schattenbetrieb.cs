using Microsoft.ML;
using Microsoft.ML.Trainers;

/// <summary>Synthetischer Schattenbetrieb mit zeitlich verspäteter Rückmeldung.</summary>
internal static class Schattenbetrieb
{
    internal static int Ausfuehren()
    {
        const int seed = 1207, bekannteGruppen = 40, alleGruppen = 60;
        const int testStart = 50, testEnde = 62;
        var random = new Random(seed);
        var train = Erzeuge(0, 30, bekannteGruppen);
        var val = Erzeuge(35, 45, bekannteGruppen);
        var test = Erzeuge(testStart, testEnde, alleGruppen);
        int[] trainGruppen = train.Select(row => row.Gruppe).Distinct().ToArray();
        int freigabe = testStart - 1;
        if (train.Any(row => row.LabelAb > 34) || val.Any(row => row.LabelAb > freigabe)
            || test.Any(row => row.Gruppe >= bekannteGruppen && trainGruppen.Contains(row.Gruppe)))
            throw new InvalidOperationException("Zeit- oder Gruppenvertrag verletzt.");

        var ml = new MLContext(seed);
        var pipeline = ml.Transforms.Concatenate("Features", nameof(Signale.Dateien), nameof(Signale.Versuche), nameof(Signale.QueueMinuten))
            .Append(ml.Transforms.NormalizeMeanVariance("Features"))
            .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(new SdcaLogisticRegressionBinaryTrainer.Options
            {
                NumberOfThreads = 1, MaximumNumberOfIterations = 50, ConvergenceCheckFrequency = 0
            }));
        var model = pipeline.Fit(ml.Data.LoadFromEnumerable(train.Select(row => new Training
        {
            Dateien = row.Eingabe.Dateien, Versuche = row.Eingabe.Versuche,
            QueueMinuten = row.Eingabe.QueueMinuten, Label = row.Label
        })));
        // Serieller Host: zur Inferenz kommen ausschließlich Merkmale von diesem Entscheidungszeitpunkt.
        using var predictor = ml.Model.CreatePredictionEngine<Signale, Ausgabe>(model);
        var bewertetVal = val.Select(Bewerte).ToArray();
        var regelBudget = bewertetVal.Count(row => row.Regel);
        var gewinner = Enumerable.Range(1, 19).Select(i => i / 20d)
            .Select(g => (Grenze: g, Zahlen: Bilanz(bewertetVal.Select(row => (row.Label, row.Score >= g)))))
            .Where(item => item.Zahlen.Hinweise <= regelBudget && item.Zahlen.Hinweise > 0)
            .OrderByDescending(item => item.Zahlen.Tp).ThenBy(item => item.Zahlen.Fp)
            .ThenByDescending(item => item.Grenze).First();

        var replay = test.Select(Bewerte).ToArray();
        Console.WriteLine($"Train={train.Length}; Val={val.Length}; Test={test.Length}; Grenze={gewinner.Grenze:F2}; Val-Budget={regelBudget}; Val-Hinweise-Modell={gewinner.Zahlen.Hinweise}");
        AusgabeFuer("bekannt", replay.Where(row => row.Gruppe < bekannteGruppen).ToArray());
        AusgabeFuer("neu", replay.Where(row => row.Gruppe >= bekannteGruppen).ToArray());
        return 0;

        Datensatz[] Erzeuge(int start, int bis, int gruppen) => (from welle in Enumerable.Range(start, bis - start)
            from gruppe in Enumerable.Range(0, gruppen)
            select Einzelprobe(welle, gruppe)).ToArray();

        Datensatz Einzelprobe(int welle, int gruppe)
        {
            var signal = new Signale
            {
                Dateien = random.Next(1, 29), Versuche = random.Next(0, 5), QueueMinuten = random.Next(0, 32)
            };
            // Bewusst verschobene Merkmalswirkung für neue Gruppen; keine empirische Annahme.
            var queueEffekt = gruppe < bekannteGruppen ? 0.095 : -0.035;
            var logit = -3.65 + 0.080 * signal.Dateien + 0.48 * signal.Versuche
                + queueEffekt * signal.QueueMinuten + 0.12 * (gruppe % 5 - 2);
            var label = random.NextDouble() < 1 / (1 + Math.Exp(-logit));
            return new(gruppe, signal, label, welle + (label ? 4 : 1));
        }

        Beobachtung Bewerte(Datensatz row)
        {
            bool regel = row.Eingabe.Dateien >= 19 || row.Eingabe.Versuche >= 3;
            float score = predictor.Predict(row.Eingabe).Probability;
            if (!float.IsFinite(score) || score is < 0 or > 1)
                throw new InvalidOperationException("Ungültige ML-Ausgabe.");
            return new(row.Gruppe, row.LabelAb, row.Label, regel, score);
        }

        void AusgabeFuer(string name, Beobachtung[] alle)
        {
            foreach (int stichtag in new[] { testEnde - 1, testEnde + 3 })
            {
                var reif = alle.Where(row => row.LabelAb <= stichtag).ToArray();
                var regel = Bilanz(reif.Select(row => (row.Label, row.Regel)));
                var modell = Bilanz(reif.Select(row => (row.Label, row.Score >= gewinner.Grenze)));
                var nurModell = reif.Count(row => row.Label && !row.Regel && row.Score >= gewinner.Grenze);
                var nurRegel = reif.Count(row => row.Label && row.Regel && row.Score < gewinner.Grenze);
                var regelVolumen = alle.Count(row => row.Regel);
                var modellVolumen = alle.Count(row => row.Score >= gewinner.Grenze);
                Console.WriteLine($"{name} t={stichtag}: reif={reif.Length}/{alle.Length}; ausstehend={alle.Length - reif.Length}; Hinweise Regel/ML={regelVolumen}/{modellVolumen}");
                Console.WriteLine($"  Regel {regel}; ML {modell}; Positiv nur Regel/ML={nurRegel}/{nurModell}");
                if (regel.Tp + nurModell != modell.Tp + nurRegel ||
                    (stichtag == testEnde - 1 ? reif.Length >= alle.Length : reif.Length != alle.Length))
                    throw new InvalidOperationException("Paarungs- oder Reifevertrag verletzt.");
            }
        }
    }

    private static Matrix Bilanz(IEnumerable<(bool Label, bool Alarm)> paare)
    {
        int tp = 0, fp = 0, tn = 0, fn = 0;
        foreach (var (label, alarm) in paare)
        {
            if (label) { if (alarm) tp++; else fn++; }
            else { if (alarm) fp++; else tn++; }
        }
        return new(tp, fp, tn, fn);
    }

    private sealed record Datensatz(int Gruppe, Signale Eingabe, bool Label, int LabelAb);
    private sealed record Beobachtung(int Gruppe, int LabelAb, bool Label, bool Regel, float Score);

    private record struct Matrix(int Tp, int Fp, int Tn, int Fn)
    {
        internal readonly int Hinweise => Tp + Fp;
        public override readonly string ToString() => $"TP/FP/TN/FN={Tp}/{Fp}/{Tn}/{Fn}";
    }

    private class Signale
    {
        public float Dateien { get; set; }
        public float Versuche { get; set; }
        public float QueueMinuten { get; set; }
    }

    private sealed class Training : Signale
    {
        public bool Label { get; init; }
    }

    private sealed class Ausgabe
    {
        public float Probability { get; set; }
    }
}
