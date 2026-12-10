using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.ML;
using Microsoft.ML.Trainers;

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
    CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    if (args is ["inferenz-latenz", var modellOrdner])
        return InferenzLatenz.Ausfuehren(modellOrdner);
    if (args is ["gruppen-split"])
        return GruppenSplit.Ausfuehren();
    if (args is ["zeit-split"])
        return ZeitSplit.Ausfuehren();
    if (args is ["schattenbetrieb"])
        return Schattenbetrieb.Ausfuehren();
    if (args is ["gruppen-zeit-split"])
        return GruppenZeitSplit.Ausfuehren();

    if (args.Length == 2 && args[0] == "vergleichen" && args[1] is "1" or "4")
        return Vergleichen(int.Parse(args[1]));

    if (args.Length != 2 || (args[0] != "trainieren" && args[0] != "vorhersagen"))
    {
        Console.Error.WriteLine("Aufruf: trainieren|vorhersagen|inferenz-latenz <Artefaktordner> oder vergleichen <1|4> oder gruppen-split|zeit-split|gruppen-zeit-split|schattenbetrieb");
        return 2;
    }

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

    const int TrainingEnde = 1200, ValidierungEnde = 1600, Anzahl = 2000;
    var zeilen = Daten(20261205, Anzahl, ValidierungEnde);

    var train = ml.Data.LoadFromEnumerable(zeilen[..TrainingEnde]);
    var val = ml.Data.LoadFromEnumerable(zeilen[TrainingEnde..ValidierungEnde]);
    var test = ml.Data.LoadFromEnumerable(zeilen[ValidierungEnde..]);
    var pipeline = Merkmale(ml).Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression());
    var model = pipeline.Fit(train);
    var validierteScores = ml.Data.CreateEnumerable<Score>(model.Transform(val), reuseRowObject: false).ToArray();
    var auswahl = Schwelle(validierteScores);
    if (auswahl is not { } beste)
    {
        Console.Error.WriteLine("Kein Grenzwert genügt der Validierungsregel; kein Modell veröffentlicht.");
        return 1;
    }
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

static Zeile[] Daten(int seed, int anzahl, int verschiebungAb)
{
    var rng = new Random(seed);
    return Enumerable.Range(0, anzahl).Select(i =>
    {
        var dateien = rng.Next(1, 25);
        var versuche = rng.NextDouble() < 0.75 ? 0 : rng.Next(1, 4);
        var minuten = (float)(rng.NextDouble() * 18);
        // Künstlicher Datengenerator; das spätere Zeitfenster hat eine höhere Grundrate.
        var logit = -4.7 + 0.085 * dateien + 0.80 * versuche + 0.095 * minuten
                     + (i >= verschiebungAb ? 0.40 : 0);
        return new Zeile {
            Dateien = dateien, ErneuteVersuche = versuche, QueueMinuten = minuten,
            Label = rng.NextDouble() < 1 / (1 + Math.Exp(-logit))
        };
    }).ToArray();
}

static IEstimator<ITransformer> Merkmale(MLContext ml) =>
    ml.Transforms.Concatenate("Features", nameof(Zeile.Dateien), nameof(Zeile.ErneuteVersuche),
            nameof(Zeile.QueueMinuten))
        .Append(ml.Transforms.NormalizeMeanVariance("Features"));

static (double Grenze, Bilanz Zahlen)? Schwelle(Score[] validierung)
{
    var kandidaten = Enumerable.Range(1, 19).Select(i => i / 20d)
        .Select(t => (Grenze: t, Zahlen: Bilanz.Auswerten(validierung, t)))
        .Where(x => x.Zahlen.Precision >= 0.45 && x.Zahlen.TP + x.Zahlen.FP >= 15)
        .OrderByDescending(x => x.Zahlen.Recall)
        .ThenByDescending(x => x.Zahlen.Precision)
        .ThenByDescending(x => x.Grenze).ToArray();
    return kandidaten.Length == 0 ? null : kandidaten[0];
}

static bool Fachregel(Zeile z) =>
    z.ErneuteVersuche >= 2 && (z.Dateien >= 18 || z.QueueMinuten >= 12);

static Score[] RegelScores(Zeile[] daten) => daten.Select(z => new Score
{
    Label = z.Label, Probability = Fachregel(z) ? 1f : 0f
}).ToArray();

static int Vergleichen(int threads)
{
    var ml = new MLContext(seed: 2301);
    var bisher = Daten(20261205, 2000, 1600);
    var train = ml.Data.LoadFromEnumerable(bisher[..1200]);
    var val = ml.Data.LoadFromEnumerable(bisher[1200..1600]);
    var model = Merkmale(ml).Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(
        new SdcaLogisticRegressionBinaryTrainer.Options
        {
            NumberOfThreads = threads,
            MaximumNumberOfIterations = 50,
            ConvergenceCheckFrequency = 0
        })).Fit(train);
    var valScores = ml.Data.CreateEnumerable<Score>(model.Transform(val), false).ToArray();
    if (Schwelle(valScores) is not { } beste)
    {
        Console.Error.WriteLine("Keine geeignete Schwelle in der Validierung.");
        return 1;
    }
    Console.WriteLine($"Threads={threads}; ML-Schwelle={beste.Grenze:F2}; Validierung ML: {beste.Zahlen}");
    Console.WriteLine($"Regel Validierung: {Bilanz.Auswerten(RegelScores(bisher[1200..1600]), .5)}");
    Console.WriteLine($"Regel alter Test (explorativ): {Bilanz.Auswerten(RegelScores(bisher[1600..]), .5)}");

    // Vom bisherigen Test getrennte Daten; gleiche verschobene Verteilung, neuer Seed.
    var frisch = Daten(20261206, 400, 0);
    var regel = RegelScores(frisch);
    var modell = ml.Data.CreateEnumerable<Score>(
        model.Transform(ml.Data.LoadFromEnumerable(frisch)), false).ToArray();
    if (modell.Length != regel.Length || !modell.Select(x => x.Label).SequenceEqual(regel.Select(x => x.Label)))
        throw new InvalidDataException("Vergleichsdaten sind nicht paarweise zugeordnet.");

    Console.WriteLine($"Frischer Test Regel: {Bilanz.Auswerten(regel, .5)}");
    Console.WriteLine($"Frischer Test ML: {Bilanz.Auswerten(modell, beste.Grenze)}");
    var nurRegel = new List<Score>();
    var nurMl = new List<Score>();
    for (var i = 0; i < frisch.Length; i++)
    {
        bool r = regel[i].Probability >= .5;
        bool m = modell[i].Probability >= beste.Grenze;
        if (r && !m) nurRegel.Add(regel[i]);
        if (m && !r) nurMl.Add(modell[i]);
    }
    Console.WriteLine($"Nur Regel: {nurRegel.Count(x => x.Label)} Treffer / {nurRegel.Count(x => !x.Label)} Fehlalarme");
    Console.WriteLine($"Nur ML: {nurMl.Count(x => x.Label)} Treffer / {nurMl.Count(x => !x.Label)} Fehlalarme");
    var scoreBytes = JsonSerializer.SerializeToUtf8Bytes(modell.Select(x => x.Probability));
    var hinweise = JsonSerializer.SerializeToUtf8Bytes(modell.Select(x => x.Probability >= beste.Grenze));
    Console.WriteLine($"Score-SHA256={Convert.ToHexString(SHA256.HashData(scoreBytes))}");
    Console.WriteLine($"Entscheidungs-SHA256={Convert.ToHexString(SHA256.HashData(hinweise))}");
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
