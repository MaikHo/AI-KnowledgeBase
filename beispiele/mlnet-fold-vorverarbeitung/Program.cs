using Microsoft.ML;
using System.Globalization;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var ml = new MLContext(seed: 17);
var rows = Enumerable.Range(0, 40).SelectMany(g => new[] {
    new Observation { Group = $"G{g:D2}", X = 1, Label = 10 },
    new Observation { Group = $"G{g:D2}", X = g == 0 ? 100 : 2, Label = 11 }
}).ToArray();
var data = ml.Data.LoadFromEnumerable(rows);
var normalize = ml.Transforms.NormalizeMinMax("Normalized", nameof(Observation.X), fixZero: false);
var trainer = ml.Transforms.Concatenate("Features", "Normalized")
    .Append(ml.Regression.Trainers.Sdca(maximumNumberOfIterations: 20));

var splits = ml.Data.CrossValidationSplit(data, numberOfFolds: 5, samplingKeyColumnName: "Group", seed: 17);
var roster = splits.Select(s => (
    Train: ml.Data.CreateEnumerable<Observation>(s.TrainSet, false).ToArray(),
    Test: ml.Data.CreateEnumerable<Observation>(s.TestSet, false).ToArray())).ToArray();
if (roster.Any(f => f.Train.Select(r => r.Group).Intersect(f.Test.Select(r => r.Group)).Any()) ||
    roster.SelectMany(f => f.Test).GroupBy(r => r.Group).Count() != 40 ||
    roster.SelectMany(f => f.Test).GroupBy(r => r.Group).Any(g => g.Count() != 2))
    throw new Exception("Unerwartete Gruppenaufteilung.");

var correct = ml.Regression.CrossValidate(data, normalize.Append(trainer), numberOfFolds: 5,
    samplingKeyColumnName: "Group", seed: 17);
var global = normalize.Fit(data).Transform(data); // Absichtliche Negativkontrolle: Fit vor dem Split.
var leaked = ml.Regression.CrossValidate(global, trainer, numberOfFolds: 5,
    samplingKeyColumnName: "Group", seed: 17);
var values = new List<(int Fold, float Local, float Global)>();
for (int i = 0; i < roster.Length; i++)
{
    var local = ml.Data.CreateEnumerable<Scored>(correct[i].ScoredHoldOutSet, false).ToArray();
    var contaminated = ml.Data.CreateEnumerable<Scored>(leaked[i].ScoredHoldOutSet, false).ToArray();
    var expected = roster[i].Test.Select(r => (r.Group, r.X)).Order().ToArray();
    if (!expected.SequenceEqual(local.Select(r => (r.Group, r.X)).Order()) ||
        !expected.SequenceEqual(contaminated.Select(r => (r.Group, r.X)).Order()))
        throw new Exception("Angepasste und vorab gelernte Pipeline müssen denselben Fold auswerten.");
    if (local.Any(r => r.X == 100))
        values.Add((i, local.Single(r => r.X == 100).Normalized, contaminated.Single(r => r.X == 100).Normalized));
}
var v = values.Single();
if (roster[v.Fold].Train.Max(r => r.X) != 2 || Math.Abs(v.Local - 99) > 0.0001f || Math.Abs(v.Global - 1) > 0.0001f)
    throw new Exception($"Kontrollwerte falsch: {v}");
Console.WriteLine($"Folds={roster.Length}, Gruppen=40, Testzeilen={roster.Sum(s => s.Test.Length)}, Überschneidungen=0");
Console.WriteLine($"Extremwert 100 in vorenthaltenem Fold (nullbasiert={v.Fold}), Trainingsmaximum=2");
Console.WriteLine($"Pro Fold gefittet={v.Local:G9}; mit globalem Vorab-Fit={v.Global:G9}");

public class Observation
{
    public string Group { get; set; } = "";
    public float X { get; set; }
    public float Label { get; set; }
}

public sealed class Scored : Observation
{
    public float Normalized { get; set; }
}
