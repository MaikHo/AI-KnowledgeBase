using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.ML;

try
{
    return Start(args);
}
catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static int Start(string[] args)
{
    if (args.Length != 2 || (args[0] != "trainieren" && args[0] != "vorhersagen"))
    {
        Console.Error.WriteLine("Aufruf: trainieren|vorhersagen <Artefaktordner>");
        return 2;
    }

    CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    var ml = new MLContext(seed: 2301);
    var ordner = Path.GetFullPath(args[1]);
    var modellPfad = Path.Combine(ordner, "modell.zip");
    var protokollPfad = Path.Combine(ordner, "entscheidung.json");

    if (args[0] == "vorhersagen")
    {
        var daten = JsonSerializer.Deserialize<Modellstand>(File.ReadAllText(protokollPfad))
                   ?? throw new InvalidDataException("Modellstand fehlt.");
        using var stream = File.OpenRead(modellPfad);
        if (daten.Schema != 1 || !double.IsFinite(daten.Threshold) || daten.Threshold is < 0 or > 1
            || Convert.ToHexString(SHA256.HashData(stream)) != daten.Sha256)
            throw new InvalidDataException("Modell, Schema oder Entscheidungsschwelle passen nicht zusammen.");
        stream.Position = 0;
        var transformer = ml.Model.Load(stream, out _);
        // Diese CLI arbeitet seriell. PredictionEngine nicht zwischen Requests teilen.
        using var predictor = ml.Model.CreatePredictionEngine<Zeile, Score>(transformer);
        foreach (var (name, probe) in new[]
        {
            ("ruhiger Job", new Zeile { Dateien = 3, ErneuteVersuche = 0, QueueMinuten = 1 }),
            ("auffälliger Job", new Zeile { Dateien = 24, ErneuteVersuche = 3, QueueMinuten = 17 })
        })
        {
            float p = predictor.Predict(probe).Probability;
            Console.WriteLine($"{name}: Score={p:F3}; {(p >= daten.Threshold ? "Prüfhinweis" : "kein Prüfhinweis")}");
        }
        return 0;
    }

    Directory.CreateDirectory(ordner);
    if (File.Exists(modellPfad) || File.Exists(protokollPfad))
        throw new IOException("Vorhandene Artefakte nicht überschreiben. Neuen Zielordner verwenden.");

    var rng = new Random(20261205);
    const int TrainingEnde = 1200, ValidierungEnde = 1600, Anzahl = 2000;
    var zeilen = Enumerable.Range(0, Anzahl).Select(i =>
    {
        var dateien = rng.Next(1, 25);
        var versuche = rng.NextDouble() < 0.75 ? 0 : rng.Next(1, 4);
        var minuten = (float)(rng.NextDouble() * 18);
        // Künstlicher Datengenerator. Das letzte Zeitfenster hat eine höhere Grundrate.
        var logit = -4.7 + 0.085 * dateien + 0.80 * versuche + 0.095 * minuten
                     + (i >= ValidierungEnde ? 0.40 : 0);
        return new Zeile {
            Dateien = dateien, ErneuteVersuche = versuche, QueueMinuten = minuten,
            Label = rng.NextDouble() < 1 / (1 + Math.Exp(-logit))
        };
    }).ToArray();

    var train = ml.Data.LoadFromEnumerable(zeilen[..TrainingEnde]);
    var val = ml.Data.LoadFromEnumerable(zeilen[TrainingEnde..ValidierungEnde]);
    var test = ml.Data.LoadFromEnumerable(zeilen[ValidierungEnde..]);
    var pipeline = ml.Transforms.Concatenate("Features", nameof(Zeile.Dateien),
            nameof(Zeile.ErneuteVersuche), nameof(Zeile.QueueMinuten))
        .Append(ml.Transforms.NormalizeMeanVariance("Features"))
        .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression());
    var model = pipeline.Fit(train);
    var validierteScores = ml.Data.CreateEnumerable<Score>(model.Transform(val), reuseRowObject: false).ToArray();
    const double MindestPrecision = 0.45;
    const int MindestHinweise = 15;
    var kandidaten = Enumerable.Range(1, 19).Select(i => i / 20d)
        .Select(t => (Grenze: t, Zahlen: Bilanz.Auswerten(validierteScores, t)))
        .Where(x => x.Zahlen.Precision >= MindestPrecision && x.Zahlen.TP + x.Zahlen.FP >= MindestHinweise)
        .OrderByDescending(x => x.Zahlen.Recall)
        .ThenByDescending(x => x.Zahlen.Precision)
        .ThenByDescending(x => x.Grenze).ToArray();
    if (kandidaten.Length == 0)
    {
        Console.Error.WriteLine("Kein Grenzwert genügt der Validierungsregel; kein Modell veröffentlicht.");
        return 1;
    }
    var beste = kandidaten[0];
    Console.WriteLine($"Split: Train={TrainingEnde}; Validierung={ValidierungEnde - TrainingEnde}; Test={Anzahl - ValidierungEnde}");
    Console.WriteLine($"Grenze vor Test eingefroren: {beste.Grenze:F2}");
    Console.WriteLine($"Validierung: {beste.Zahlen}");
    var testView = model.Transform(test);
    var testScores = ml.Data.CreateEnumerable<Score>(testView, reuseRowObject: false).ToArray();
    var modelMetrik = ml.BinaryClassification.Evaluate(testView);
    Console.WriteLine($"Test immer-negativ: {Bilanz.Auswerten(testScores, double.PositiveInfinity)}");
    Console.WriteLine($"Test Standardgrenze 0.50: {Bilanz.Auswerten(testScores, 0.50)}");
    Console.WriteLine($"Test gewählte Grenze: {Bilanz.Auswerten(testScores, beste.Grenze)}");
    Console.WriteLine($"Test AUPRC={modelMetrik.AreaUnderPrecisionRecallCurve:F3}; ROC-AUC={modelMetrik.AreaUnderRocCurve:F3}");

    using (var ausgabe = new FileStream(modellPfad, FileMode.CreateNew))
        ml.Model.Save(model, train.Schema, ausgabe);
    using (var datei = File.OpenRead(modellPfad))
    using (var protokoll = new FileStream(protokollPfad, FileMode.CreateNew))
        JsonSerializer.Serialize(protokoll, new Modellstand(1, beste.Grenze,
            Convert.ToHexString(SHA256.HashData(datei))));
    return 0;
}

public sealed class Zeile
{
    public float Dateien { get; set; }
    public float ErneuteVersuche { get; set; }
    public float QueueMinuten { get; set; }
    public bool Label { get; set; }
}

public sealed class Score
{
    public bool Label { get; set; }
    public float Probability { get; set; }
}

public sealed record Modellstand(int Schema, double Threshold, string Sha256);

public readonly record struct Bilanz(int TP, int FP, int TN, int FN)
{
    public double Precision => TP + FP == 0 ? 0 : (double)TP / (TP + FP);
    public double Recall => TP + FN == 0 ? 0 : (double)TP / (TP + FN);
    public double Accuracy => (double)(TP + TN) / (TP + FP + TN + FN);
    public override string ToString() => $"TP/FP/TN/FN={TP}/{FP}/{TN}/{FN}; "
        + $"Precision={Precision:F3}; Recall={Recall:F3}; Accuracy={Accuracy:F3}";

    public static Bilanz Auswerten(IEnumerable<Score> scores, double grenze)
    {
        int tp = 0, fp = 0, tn = 0, fn = 0;
        foreach (var score in scores)
        {
            if (score.Probability >= grenze)
            {
                if (score.Label) tp++; else fp++;
            }
            else
            {
                if (score.Label) fn++; else tn++;
            }
        }
        return new Bilanz(tp, fp, tn, fn);
    }
}
