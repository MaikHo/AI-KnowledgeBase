using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.ML;
using Microsoft.Extensions.Primitives;
using Microsoft.ML;
using Microsoft.ML.Data;

var ml = new MLContext(seed: 1);
var input = new Input { A = 11, B = 0.75f };
var data = ml.Data.LoadFromEnumerable(new[] { input });
// Synthetic transforms only: deterministic and distinguishable output schemas.
var full = ml.Transforms.CopyColumns("Score", nameof(Input.A))
    .Append(ml.Transforms.CopyColumns("Probability", nameof(Input.B))).Fit(data);
var partial = ml.Transforms.CopyColumns("Score", nameof(Input.A)).Fit(data);
Check(full.GetOutputSchema(data.Schema).Any(c => c.Name == "Probability"), "full schema contains Probability");
Check(!partial.GetOutputSchema(data.Schema).Any(c => c.Name == "Probability"), "partial schema lacks Probability");

using var fullEngine = ml.Model.CreatePredictionEngine<Input, Output>(full,
    new PredictionEngineOptions { IgnoreMissingColumns = false, OwnsTransformer = false });
var complete = fullEngine.Predict(input);
Check(complete.Score == 11 && complete.Probability == 0.75f, "strict complete: Score=11 Probability=0.75");

using var laxEngine = ml.Model.CreatePredictionEngine<Input, Output>(partial,
    new PredictionEngineOptions { OwnsTransformer = false });
var fresh = laxEngine.Predict(input);
Check(fresh.Score == 11 && fresh.Probability == 0, "default fresh: Score=11 Probability=0 (not written)");
var changedInput = new Input { A = 22, B = 0.25f };
var reused = complete;
laxEngine.Predict(changedInput, ref reused);
Check(ReferenceEquals(complete, reused) && reused.Score == 22 && reused.Probability == 0.75f,
    "default ref: Score=22 Probability=0.75 (old member)");
var initialized = new InitializedOutput();
using var initializedEngine = ml.Model.CreatePredictionEngine<Input, InitializedOutput>(partial,
    new PredictionEngineOptions { OwnsTransformer = false });
initializedEngine.Predict(input, ref initialized);
Check(initialized.Score == 11 && initialized.Probability == -1, "default ref initialized: Score=11 Probability=-1 (initializer)");

ExpectRejected(() => ml.Model.CreatePredictionEngine<Input, Output>(partial,
    new PredictionEngineOptions { IgnoreMissingColumns = false, OwnsTransformer = false }), "strict missing", typeof(ArgumentOutOfRangeException));
ExpectRejected(() => ml.Model.CreatePredictionEngine<Input, WrongType>(full,
    new PredictionEngineOptions { OwnsTransformer = false }), "default wrong type", typeof(InvalidOperationException));

using var narrow = ml.Model.CreatePredictionEngine<Input, ScoreOnly>(full,
    new PredictionEngineOptions { IgnoreMissingColumns = false, OwnsTransformer = false });
Check(narrow.Predict(input).Score == 11, "strict narrow DTO: Score=11, extra model columns allowed");

using var loader = new SingleModelLoader(partial);
var services = new ServiceCollection();
services.AddPredictionEnginePool<Input, Output>();
services.Configure<PredictionEnginePoolOptions<Input, Output>>(o => o.ModelLoader = loader);
using var provider = services.BuildServiceProvider();
var pool = provider.GetRequiredService<PredictionEnginePool<Input, Output>>();
var engine = pool.GetPredictionEngine();
try
{
    var pooled = engine.Predict(changedInput);
    Check(pooled.Score == 22 && pooled.Probability == 0, "pool default fresh: Score=22 Probability=0 (not written)");
}
finally
{
    pool.ReturnPredictionEngine(engine);
}

Console.WriteLine("PASS all assertions");

static void Check(bool success, string label)
{
    if (!success) throw new InvalidOperationException(label);
    Console.WriteLine(label);
}

static void ExpectRejected(Func<IDisposable> create, string label, Type expectedType)
{
    IDisposable? unexpected = null;
    try
    {
        unexpected = create();
    }
    catch (Exception ex) when (ex.GetType() == expectedType && ex.Message.Contains("Probability", StringComparison.Ordinal))
    {
        Console.WriteLine($"{label}: rejected ({ex.GetType().Name})");
        return;
    }
    unexpected.Dispose();
    throw new InvalidOperationException($"{label}: engine unexpectedly created");
}

public sealed class Input { public float A { get; set; } public float B { get; set; } }
public sealed class Output { public float Score { get; set; } public float Probability { get; set; } }
public sealed class InitializedOutput { public float Score { get; set; } public float Probability { get; set; } = -1; }
public sealed class WrongType { public float Score { get; set; } public int Probability { get; set; } }
public sealed class ScoreOnly { public float Score { get; set; } }
public sealed class SingleModelLoader(ITransformer model) : ModelLoader, IDisposable
{
    private readonly CancellationTokenSource _source = new();
    public override ITransformer GetModel() => model;
    public override IChangeToken GetReloadToken() => new CancellationChangeToken(_source.Token);
    public void Dispose() => _source.Dispose();
}
