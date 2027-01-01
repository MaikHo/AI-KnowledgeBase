using Microsoft.ML;
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var ml = new MLContext(seed: 17);
Row[] baseline = [new(false,-1,.1f,false), new(false,.2f,.2f,true), new(true,0,.8f,false), new(true,.9f,.9f,true)];
Row[] correct = baseline.Select(r => r with { PredictedLabel = r.Label }).ToArray();
Row[] inverse = baseline.Select(r => r with { PredictedLabel = !r.Label }).ToArray();
Row[] flippedProbability = correct.Select(r => r with { Probability = 1-r.Probability }).ToArray();
Row[] shifted = correct.Select(r => r with { Score = r.Score + 2 }).ToArray();
Row[] exactZero = [new(false,0,.1f,true),new(true,.9f,.9f,true)];

foreach (var (name, rows, expectedActual, expectedMetrics, expectedAuc) in new[] {
    ("baseline",baseline,.5,.5,.75), ("correct-labels",correct,1.0,.5,.75),
    ("inverse-labels",inverse,0.0,.5,.75), ("inverse-probability",flippedProbability,1.0,.5,.75),
    ("shifted-score",shifted,1.0,.5,.75), ("zero-score",exactZero,.5,1.0,1.0) })
{
    var data=ml.Data.LoadFromEnumerable(rows);
    var unc=ml.BinaryClassification.EvaluateNonCalibrated(data);
    var cal=ml.BinaryClassification.Evaluate(data);
    var actual=rows.Count(r=>r.Label==r.PredictedLabel)/(double)rows.Length;
    if (actual!=expectedActual || unc.Accuracy!=expectedMetrics || cal.Accuracy!=expectedMetrics || unc.AreaUnderRocCurve!=expectedAuc || cal.AreaUnderRocCurve!=expectedAuc)
        throw new Exception($"{name}: {actual}, {unc.Accuracy}, {cal.Accuracy}, {unc.AreaUnderRocCurve}, {cal.AreaUnderRocCurve}");
    var (tp, fp, fn) = (rows.Count(r=>r.Label && r.Score>0),rows.Count(r=>!r.Label && r.Score>0),rows.Count(r=>r.Label && r.Score<=0));
    if (unc.PositivePrecision!=tp/(double)(tp+fp) || unc.PositiveRecall!=tp/(double)(tp+fn) || cal.PositivePrecision!=unc.PositivePrecision || cal.PositiveRecall!=unc.PositiveRecall) throw new Exception("confusion metrics mismatch");
    var expectedLogLoss=rows.Average(r=>-Math.Log(r.Label?(double)r.Probability:1.0-r.Probability,2));
    Console.WriteLine($"{name}: label-accuracy={actual:F2}; raw-accuracy={unc.Accuracy:F2}; calibrated-accuracy={cal.Accuracy:F2}; precision={unc.PositivePrecision:F2}; recall={unc.PositiveRecall:F2}; auc={unc.AreaUnderRocCurve:F2}; logloss={cal.LogLoss:F6}");
    if(Math.Abs(cal.LogLoss-expectedLogLoss)>1e-6)throw new Exception("logloss mismatch");
}

public sealed record Row(bool Label,float Score,float Probability,bool PredictedLabel);
