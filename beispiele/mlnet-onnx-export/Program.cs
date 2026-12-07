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
for (var i=0;i<serving.Length;i++)
{
    var row=serving[i];
    var input=new List<NamedOnnxValue> {
        NamedOnnxValue.CreateFromTensor("A", new DenseTensor<float>(new[] {row.A}, new[] {1,1})),
        NamedOnnxValue.CreateFromTensor("B", new DenseTensor<float>(new[] {row.B}, new[] {1,1})) };
    using var result=minimal.Run(input);
    var score=result.Single(v=>v.Name=="Score.output").AsTensor<float>().First();
    var prob=result.Single(v=>v.Name=="Probability.output").AsTensor<float>().First();
    var flag=result.Single(v=>v.Name=="PredictedLabel.output").AsTensor<bool>().First();
    Console.WriteLine(FormattableString.Invariant($"{i} ML.NET {baseline[i].Score} {baseline[i].Probability} {baseline[i].PredictedLabel} / ONNX {score} {prob} {flag}"));
    if (!float.IsFinite(score) || !float.IsFinite(prob) || Math.Abs(score-baseline[i].Score)>1e-5f || Math.Abs(prob-baseline[i].Probability)>1e-6f || flag!=baseline[i].PredictedLabel)
        throw new InvalidOperationException("SERVING-PARITY");
}
public class Row { public float A {get;set;} public float B {get;set;} public bool Label {get;set;} }

public class ScoreRow { public float Score {get;set;} public float Probability {get;set;} public bool PredictedLabel {get;set;} }
public class InferenceRow { public float A {get;set;} public float B {get;set;} }
