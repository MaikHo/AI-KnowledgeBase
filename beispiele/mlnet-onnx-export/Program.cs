using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
var ml = new MLContext(seed:17);
var training = ml.Data.LoadFromEnumerable(Enumerable.Range(1,40)
    .Select(i => new Row { A=i % 13, B=i % 7 == 0 ? float.NaN : i % 9, Label=i % 13 + 2*(i % 9) > 12 }));
// Parsing/Messwerteinheiten gehören weiterhin in den Host; die Probe beginnt bei Rohmerkmalen.
var pipeline = ml.Transforms.ReplaceMissingValues("CleanB",nameof(Row.B),MissingValueReplacingEstimator.ReplacementMode.Mean)
    .Append(ml.Transforms.Concatenate("Features",nameof(Row.A),"CleanB"))
    .Append(ml.Transforms.NormalizeMinMax("Features"))
    .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(new Microsoft.ML.Trainers.SdcaLogisticRegressionBinaryTrainer.Options { NumberOfThreads=1, MaximumNumberOfIterations=50 }));
var model = pipeline.Fit(training);
using var buffer = new MemoryStream();
ml.Model.ConvertToOnnx(model, training, buffer);
using var session=new InferenceSession(buffer.ToArray());
Console.WriteLine("inputs " + string.Join(", ",session.InputMetadata.Select(x=>x.Key+":"+string.Join(",",x.Value.Dimensions))));
Console.WriteLine("outputs " + string.Join(", ",session.OutputMetadata.Select(x=>x.Key+":"+string.Join(",",x.Value.Dimensions))));
using var outputsOnly = new MemoryStream();
ml.Model.ConvertToOnnx(model, training, outputsOnly, "PredictedLabel", "Score", "Probability");
using var stillLabel = new InferenceSession(outputsOnly.ToArray());
Console.WriteLine("training-schema with selected outputs " + string.Join(", ",stillLabel.InputMetadata.Keys));
if (!stillLabel.InputMetadata.ContainsKey("Label")) throw new InvalidOperationException("EXPECTED-LABEL-METADATA");

using var reduced = new MemoryStream();
ml.Model.ConvertToOnnx(model, ml.Data.LoadFromEnumerable(Array.Empty<InferenceRow>()), reduced, "PredictedLabel", "Score", "Probability");
using var minimal = new InferenceSession(reduced.ToArray());
Console.WriteLine("selected inputs " + string.Join(", ",minimal.InputMetadata.Keys));
if (!minimal.InputMetadata.Keys.Order().SequenceEqual(new[] { "A", "B" }))
    throw new InvalidOperationException("SERVING-SCHEMA");
Console.WriteLine("selected outputs " + string.Join(", ",minimal.OutputMetadata.Keys));
var serving = new[] { new Row { A=4, B=float.NaN }, new Row { A=10, B=8 }, new Row { A=3, B=1 }, new Row { A=1, B=0 } };
var baseline = ml.Data.CreateEnumerable<ScoreRow>(model.Transform(ml.Data.LoadFromEnumerable(serving)),false).ToArray();
var onnxProbabilities = new float[serving.Length];
for (var i=0;i<serving.Length;i++)
{
    var row=serving[i];
    var input=new List<NamedOnnxValue> {
        NamedOnnxValue.CreateFromTensor("A", new DenseTensor<float>(new[] {row.A}, new[] {1,1})),
        NamedOnnxValue.CreateFromTensor("B", new DenseTensor<float>(new[] {row.B}, new[] {1,1})) };
    using var result=minimal.Run(input);
    var score=result.Single(v=>v.Name=="Score.output").AsTensor<float>().First();
    var prob=result.Single(v=>v.Name=="Probability.output").AsTensor<float>().First();
    onnxProbabilities[i] = prob;
    var flag=result.Single(v=>v.Name=="PredictedLabel.output").AsTensor<bool>().First();
    Console.WriteLine(FormattableString.Invariant($"{i} ML.NET {baseline[i].Score} {baseline[i].Probability} {baseline[i].PredictedLabel} / ONNX {score} {prob} {flag}"));
    if (!float.IsFinite(score) || !float.IsFinite(prob) || Math.Abs(score-baseline[i].Score)>1e-5f || Math.Abs(prob-baseline[i].Probability)>1e-6f || flag!=baseline[i].PredictedLabel)
        throw new InvalidOperationException("SERVING-PARITY");
}
// Fachvertrag außerhalb des exportierten Modells. Das Band ist nur eine Demo.
const float threshold = 0.5f;
const float band = 0.000001f;
float below = MathF.BitDecrement(threshold);
float above = MathF.BitIncrement(threshold);
if (MeetsThreshold(below, threshold) || !MeetsThreshold(threshold, threshold) || !MeetsThreshold(above, threshold))
    throw new InvalidOperationException("EXACT-COMPARATOR");
if (Classify(below, threshold, band) != Decision.Review ||
    Classify(threshold, threshold, band) != Decision.Review ||
    Classify(above, threshold, band) != Decision.Review ||
    Classify(0.49f, threshold, band) != Decision.NoHint ||
    Classify(0.51f, threshold, band) != Decision.Hint ||
    Classify(float.NaN, threshold, band) != Decision.Invalid ||
    Classify(float.PositiveInfinity, threshold, band) != Decision.Invalid ||
    Classify(1.01f, threshold, band) != Decision.Invalid ||
    Classify(-0.01f, threshold, band) != Decision.Invalid)
    throw new InvalidOperationException("BUSINESS-BOUNDARY");
Console.WriteLine(FormattableString.Invariant(
    $"fixed threshold {threshold:R}: below={below:R} equal={threshold:R} above={above:R}; 9 policy checks"));

// Bewusst nachträglich konstruierter Gegenfall, keine Kalibrierung:
float mlProb = baseline[1].Probability;
float ortProb = onnxProbabilities[1];
float witnessThreshold = MathF.Max(mlProb, ortProb);
bool mlHint = MeetsThreshold(mlProb, witnessThreshold);
bool ortHint = MeetsThreshold(ortProb, witnessThreshold);
var mlDecision = Classify(mlProb, witnessThreshold, band);
var ortDecision = Classify(ortProb, witnessThreshold, band);
Console.WriteLine(FormattableString.Invariant(
    $"witness threshold {witnessThreshold:R}: delta={MathF.Abs(mlProb-ortProb):R}; ML.NET={mlHint}; ONNX={ortHint}; guarded={mlDecision}/{ortDecision}"));
if (mlProb != ortProb && (mlHint == ortHint || mlDecision != Decision.Review || ortDecision != Decision.Review))
    throw new InvalidOperationException("RUNTIME-WITNESS");

static bool MeetsThreshold(float probability, float threshold) => probability >= threshold;

static Decision Classify(float probability, float threshold, float band)
{
    if (!float.IsFinite(probability) || probability < 0f || probability > 1f)
        return Decision.Invalid;
    if (MathF.Abs(probability - threshold) <= band)
        return Decision.Review;
    return MeetsThreshold(probability, threshold) ? Decision.Hint : Decision.NoHint;
}

public enum Decision { NoHint, Review, Hint, Invalid }
public class Row { public float A {get;set;} public float B {get;set;} public bool Label {get;set;} }

public class ScoreRow { public float Score {get;set;} public float Probability {get;set;} public bool PredictedLabel {get;set;} }
public class InferenceRow { public float A {get;set;} public float B {get;set;} }
