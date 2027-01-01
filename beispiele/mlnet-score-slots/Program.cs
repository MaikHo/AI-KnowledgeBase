using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;
using Microsoft.ML.Transforms;
using Ordinality = Microsoft.ML.Transforms.ValueToKeyMappingEstimator.KeyOrdinality;

// Synthetic separable categories. No real data or production inference.
var a = new[] { "zebra", "amber", "blue" };
var b = new[] { "blue", "amber", "zebra" };
var probes = new[] { Row("zebra"), Row("amber"), Row("blue") };
var ml = new MLContext(seed: 17);
IDataView Data(string[] order) => ml.Data.LoadFromEnumerable(Enumerable.Range(0, 20).SelectMany(_ => order.Select(Row)));
IDataView query = ml.Data.LoadFromEnumerable(probes);
ITransformer Fit(IDataView fit, Ordinality ord = Ordinality.ByOccurrence, IDataView? map = null)
    => ml.Transforms.Conversion.MapValueToKey("LabelKey", nameof(Input.Label), keyOrdinality: ord, keyData: map)
        .Append(ml.MulticlassClassification.Trainers.SdcaMaximumEntropy(new SdcaMaximumEntropyMulticlassTrainer.Options
        {
            LabelColumnName = "LabelKey", FeatureColumnName = nameof(Input.Features), NumberOfThreads = 1,
            MaximumNumberOfIterations = 50
        }))
        .Append(ml.Transforms.Conversion.MapKeyToValue("Decoded", "PredictedLabel")).Fit(fit);
string[] GetLabels(DataViewSchema.Column col, bool key)
{
    VBuffer<ReadOnlyMemory<char>> result = default;
    if (key) col.GetKeyValues(ref result); else col.GetSlotNames(ref result);
    return result.DenseValues().Select(x => x.ToString()).ToArray();
}
void Check(string name,ITransformer model,string[] expected)
{
    var result = model.Transform(query);
    var keys = GetLabels(result.Schema["PredictedLabel"], true);
    var slots = GetLabels(result.Schema["Score"], false);
    if (!keys.SequenceEqual(expected) || !slots.SequenceEqual(expected))
        throw new InvalidOperationException($"{name}: metadata {string.Join(',', keys)} / {string.Join(',', slots)}");
    var rows = ml.Data.CreateEnumerable<Output>(result, reuseRowObject: false).ToArray();
    var indices = new List<int>();
    for (int i = 0; i < probes.Length; i++)
    {
        var r = rows[i];
        if (r.Score.Length != slots.Length || r.Score.Any(x => !float.IsFinite(x))) throw new InvalidOperationException("Invalid score");
        int best = Array.IndexOf(r.Score, r.Score.Max());
        if (r.Score.Count(x => x == r.Score[best]) != 1 || r.PredictedLabel != (uint)(best + 1) ||
            r.Decoded != probes[i].Label || slots[best] != probes[i].Label) throw new InvalidOperationException($"{name}: prediction mismatch");
        indices.Add(best);
    }
    var stale = indices.Select(i => a[i]).ToArray();
    var expectedStale = probes.Select(row => a[Array.IndexOf(expected, row.Label)]).ToArray();
    if (!stale.SequenceEqual(expectedStale)) throw new InvalidOperationException("Stale-label negative control mismatch");
    Console.WriteLine($"{name}: slots={string.Join(',', slots)} | winner-index(zebra,amber,blue)={string.Join(',', indices)} | decoded={string.Join(',', rows.Select(r => r.Decoded))} | stale-A={string.Join(',', stale)}");
}
static Input Row(string label) => new() { Label = label, Features = label switch
{
    "zebra" => [1, 0, 0], "amber" => [0, 1, 0], "blue" => [0, 0, 1], _ => throw new ArgumentOutOfRangeException(nameof(label))
}};
var dataA = Data(a); var dataB = Data(b);
var modelA = Fit(dataA);
Check("occurrence-A",modelA,a);
Check("occurrence-B",Fit(dataB),b);
Check("value-A",Fit(dataA,Ordinality.ByValue),["amber","blue","zebra"]);
Check("value-B",Fit(dataB,Ordinality.ByValue),["amber","blue","zebra"]);
// keyData is a single-column vocabulary rather than a training IDataView.
try { _ = Fit(dataB,map:dataA); throw new InvalidOperationException("Multiple-column keyData was accepted"); }
catch (ArgumentOutOfRangeException e) when (e.ParamName == "keyData") { Console.WriteLine("multi-column-keyData: rejected"); }
var mapA = ml.Data.LoadFromEnumerable(a.Select(label => new Vocabulary { Label = label }));
Check("explicit-map-B",Fit(dataB,map:mapA),a);
using var mem = new MemoryStream();
ml.Model.Save(modelA,dataA.Schema,mem); mem.Position=0;
Check("reload-A",ml.Model.Load(mem,out _),a);
Console.WriteLine("7/7 passed");
public sealed class Vocabulary { public string Label { get; set; } = ""; }
public sealed class Input { public string Label { get; set; } = ""; [VectorType(3)] public float[] Features { get; set; } = []; }
public sealed class Output { public uint PredictedLabel { get; set; } public string Decoded { get; set; } = ""; public float[] Score { get; set; } = []; }
