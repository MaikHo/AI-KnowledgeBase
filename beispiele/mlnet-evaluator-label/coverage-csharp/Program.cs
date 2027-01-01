using Microsoft.ML;
using System.Globalization;
using System.Text.Json;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args.Length != 1) throw new ArgumentException("Pass coverage-cases.json");
using var fixture = JsonDocument.Parse(File.ReadAllText(args[0]));
var ml = new MLContext(seed:17);
var baseline = fixture.RootElement.GetProperty("base").EnumerateArray().Select(Read).ToArray();
foreach (var entry in fixture.RootElement.GetProperty("cases").EnumerateArray())
{
    var extra = entry.GetProperty("extra");
    var rows = extra.ValueKind == JsonValueKind.Null ? baseline : baseline.Append(Read(extra)).ToArray();
    var data=ml.Data.LoadFromEnumerable(rows);
    var cal=ml.BinaryClassification.Evaluate(data);
    var unc=ml.BinaryClassification.EvaluateNonCalibrated(data);
    var counted = cal.ConfusionMatrix.Counts.SelectMany(x=>x).Sum();
    var otherCount = unc.ConfusionMatrix.Counts.SelectMany(x=>x).Sum();
    var host = rows.All(r => float.IsFinite(r.Score) && float.IsFinite(r.Probability)
                             && r.Probability >= 0 && r.Probability <= 1) ? "accept" : "reject";
    var accuracy = cal.Accuracy.ToString("F2");
    var loss = cal.LogLoss.ToString("F6");
    var expectedLoss = double.Parse(entry.GetProperty("logloss").GetString()!, CultureInfo.InvariantCulture);
    bool lossCorrect = double.IsFinite(expectedLoss)
        ? double.IsFinite(cal.LogLoss) && Math.Abs(cal.LogLoss - expectedLoss) < 1e-6
        : cal.LogLoss.Equals(expectedLoss);
    if (counted != entry.GetProperty("counted").GetInt32() || counted != otherCount
        || accuracy != entry.GetProperty("accuracy").GetString() || cal.Accuracy != unc.Accuracy
        || cal.AreaUnderRocCurve != 1 || unc.AreaUnderRocCurve != 1
        || !lossCorrect || loss != entry.GetProperty("logloss").GetString()
        || host != entry.GetProperty("host").GetString())
        throw new InvalidOperationException($"Mismatch: {entry.GetProperty("id").GetString()}");
    Console.WriteLine($"{entry.GetProperty("id").GetString()}: supplied={rows.Length}; counted={counted:G}; acc={accuracy}; unc={unc.Accuracy:F2}; auc={cal.AreaUnderRocCurve:F2}; logloss={loss}; host={host}");
}

static Row Read(JsonElement row) => new(row.GetProperty("label").GetBoolean(),
    float.Parse(row.GetProperty("score").GetString()!, CultureInfo.InvariantCulture),
    float.Parse(row.GetProperty("probability").GetString()!, CultureInfo.InvariantCulture),
    row.GetProperty("predictedLabel").GetBoolean());

public sealed record Row(bool Label,float Score,float Probability,bool PredictedLabel);
