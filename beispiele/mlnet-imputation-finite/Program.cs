using System.Globalization;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var ml = new MLContext(seed: 1);
var mean = MissingValueReplacingEstimator.ReplacementMode.Mean;

void Run(string name, float[] train, float replacement)
{
    var model = ml.Transforms.IndicateMissingValues("Missing", nameof(Input.X))
        .Append(ml.Transforms.ReplaceMissingValues("Filled", nameof(Input.X), mean))
        .Fit(ml.Data.LoadFromEnumerable(train.Select(x => new Input { X = x })));
    var incoming = new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 0f, 100f };
    var input = ml.Data.LoadFromEnumerable(incoming.Select(x => new Input { X = x }));
    var rows = ml.Data.CreateEnumerable<Output>(model.Transform(input), false).ToArray();
    Require(rows.Length == 5 && rows.Select(r => r.Missing).SequenceEqual(new[] { true, false, false, false, false }),
        name + ": only NaN is flagged");
    Require(rows[0].Filled == replacement && float.IsPositiveInfinity(rows[1].Filled)
        && float.IsNegativeInfinity(rows[2].Filled) && rows[3].Filled == 0 && rows[4].Filled == 100,
        name + ": measured replacement and untouched nonmissing values");
    Require(rows.Select(r => float.IsFinite(r.Filled)).SequenceEqual(new[] { true, false, false, true, true }),
        name + ": explicit finite input contract");
    Console.WriteLine($"{name}: fit-finite={train.Count(float.IsFinite)}; filled={string.Join(",", rows.Select(r => r.Filled))}; missing={string.Join(",", rows.Select(r => r.Missing ? 1 : 0))}; finite={string.Join(",", rows.Select(r => float.IsFinite(r.Filled) ? 1 : 0))}");
}
Run("mixed", new[] { 0f, 6f, float.NaN, float.PositiveInfinity, float.NegativeInfinity }, 3f);
Run("nonfinite-only", new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity }, 0f);
Run("real-zero", new[] { 0f, 0f }, 0f);
Run("heldout-extreme", new[] { 2f, 6f }, 4f);

var vectorInput = ml.Data.LoadFromEnumerable(new[] {
    new Vec { X = new[] { 2f, float.NaN } },
    new Vec { X = new[] { 6f, float.PositiveInfinity } },
    new Vec { X = new[] { float.NaN, float.NegativeInfinity } },
});
var vectorModel = ml.Transforms.ReplaceMissingValues("Filled", nameof(Vec.X), mean, imputeBySlot: true).Fit(vectorInput);
var vectorResult = ml.Data.CreateEnumerable<VecOutput>(vectorModel.Transform(ml.Data.LoadFromEnumerable(new[] {
    new Vec { X = new[] { float.NaN, float.NaN } },
    new Vec { X = new[] { float.PositiveInfinity, float.NegativeInfinity } },
})), false).ToArray();
Require(vectorResult[0].Filled.SequenceEqual(new[] { 4f, 0f }) &&
    float.IsPositiveInfinity(vectorResult[1].Filled[0]) && float.IsNegativeInfinity(vectorResult[1].Filled[1]), "by-slot finite-fit vs transform");
Console.WriteLine($"vector-by-slot: filled={string.Join("|", vectorResult.Select(r => string.Join(",", r.Filled)))}");

static void Require(bool good, string description)
{
    if (!good) throw new InvalidOperationException(description);
}
public sealed class Input { public float X { get; set; } }
public sealed class Output { public bool Missing { get; set; } public float Filled { get; set; } }
public sealed class Vec { [VectorType(2)] public float[] X { get; set; } = []; }
public sealed class VecOutput { [VectorType(2)] public float[] Filled { get; set; } = []; }
