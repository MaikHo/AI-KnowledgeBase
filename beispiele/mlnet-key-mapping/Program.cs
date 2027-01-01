using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms;
using Ordinality = Microsoft.ML.Transforms.ValueToKeyMappingEstimator.KeyOrdinality;

// Only artificial labels. No trained classifier, network or production data.
var ml = new MLContext(seed: 17);
IDataView Data(params string[] labels) => ml.Data.LoadFromEnumerable(labels.Select(x => new Input { Label = x }));
var first = Data("zebra", "amber", "blue");
var second = Data("blue", "amber", "zebra");
var query = Data("amber", "blue", "zebra", "other", "");
ITransformer Fit(IDataView fit, Ordinality order = Ordinality.ByOccurrence, int max = 10, IDataView? map = null)
    => ml.Transforms.Conversion.MapValueToKey("Key", nameof(Input.Label), maximumNumberOfKeys: max, keyOrdinality: order, keyData: map)
        .Append(ml.Transforms.Conversion.MapKeyToValue("Decoded", "Key")).Fit(fit);
string Inspect(ITransformer model)
{
    var result = model.Transform(query);
    VBuffer<ReadOnlyMemory<char>> metadata = default;
    result.Schema["Key"].GetKeyValues(ref metadata);
    var rows = ml.Data.CreateEnumerable<Output>(result, reuseRowObject: false).ToArray();
    return string.Join(",", metadata.DenseValues().Select(x => x.ToString())) + " | " +
        string.Join(",", rows.Select(x => $"{x.Key}:{(string.IsNullOrEmpty(x.Decoded) ? "<empty>" : x.Decoded)}"));
}
void Check(string name, ITransformer model, string expected)
{
    string actual = Inspect(model);
    if (actual != expected) throw new InvalidOperationException($"{name}: expected {expected}; actual {actual}");
    Console.WriteLine($"{name}: {actual}");
}
const string occurrenceA = "zebra,amber,blue | 2:amber,3:blue,1:zebra,0:<empty>,0:<empty>";
const string occurrenceB = "blue,amber,zebra | 2:amber,1:blue,3:zebra,0:<empty>,0:<empty>";
const string sorted = "amber,blue,zebra | 1:amber,2:blue,3:zebra,0:<empty>,0:<empty>";
var a = Fit(first);
Check("occurrence-A", a, occurrenceA);
Check("occurrence-B", Fit(second), occurrenceB);
Check("value-A", Fit(first, Ordinality.ByValue), sorted);
Check("value-B", Fit(second, Ordinality.ByValue), sorted);
Check("capped-A", Fit(first, Ordinality.ByValue, 2), "amber,zebra | 1:amber,0:<empty>,2:zebra,0:<empty>,0:<empty>");
Check("capped-B", Fit(second, Ordinality.ByValue, 2), "amber,blue | 1:amber,2:blue,0:<empty>,0:<empty>,0:<empty>");
Check("explicit-map-B", Fit(second, map: first), occurrenceA);
using var stream = new MemoryStream();
ml.Model.Save(a, first.Schema, stream);
stream.Position = 0;
Check("reloaded-A", ml.Model.Load(stream, out _), occurrenceA);
Console.WriteLine("8/8 passed");

public sealed class Input { public string Label { get; set; } = ""; }
public sealed class Output { public uint Key { get; set; } public string Decoded { get; set; } = ""; }
