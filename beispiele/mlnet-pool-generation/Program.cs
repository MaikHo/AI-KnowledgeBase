using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.ML;
using Microsoft.Extensions.Primitives;
using Microsoft.ML;

// Two deterministic, distinguishable synthetic models. No training or file watcher.
var ml = new MLContext(seed: 1);
var input = new Input { A = 11, B = 22 };
var data = ml.Data.LoadFromEnumerable(new[] { input });
var m1 = ml.Transforms.CopyColumns("Result", nameof(Input.A)).Fit(data);
var m2 = ml.Transforms.CopyColumns("Result", nameof(Input.B)).Fit(data);
using var loader = new ControlledLoader(m1);
var services = new ServiceCollection();
services.AddPredictionEnginePool<Input, Output>();
services.Configure<PredictionEnginePoolOptions<Input, Output>>(o => o.ModelLoader = loader);
using var provider = services.BuildServiceProvider();
var pool = provider.GetRequiredService<PredictionEnginePool<Input, Output>>();
if (args.Length != 1 || (args[0] != "5" && args[0] != "6"))
    throw new ArgumentException("Expected package version: 5 or 6.");
var expectOldReturn = args[0] == "5";
var assembly = typeof(PredictionEnginePool<Input, Output>).Assembly;
Console.WriteLine($"assembly: {assembly.FullName}");
var borrowed = pool.GetPredictionEngine();
Check(borrowed.Predict(input).Result == 11, "initial engine", 11);
loader.Replace(m2); // Cancel invokes the registered reload callback synchronously.
var current = pool.GetPredictionEngine();
Check(current.Predict(input).Result == 22, "new generation before old return", 22);
// Keep the new engine rented to avoid another engine masking the old return.
pool.ReturnPredictionEngine(borrowed);
var after = pool.GetPredictionEngine();
var value = after.Predict(input).Result;
Check(value == (expectOldReturn ? 11 : 22), "generation after old return", value);
Check(ReferenceEquals(after, borrowed) == expectOldReturn, "old engine reused", ReferenceEquals(after, borrowed));
pool.ReturnPredictionEngine(after);
pool.ReturnPredictionEngine(current);
Console.WriteLine($"PASS package profile {args[0]}");

static void Check(bool success, string label, object value)
{
    if (!success) throw new InvalidOperationException($"{label}: {value}");
    Console.WriteLine($"{label}: {value}");
}
public sealed class Input { public float A { get; set; } public float B { get; set; } }
public sealed class Output { public float Result { get; set; } }
public sealed class ControlledLoader(ITransformer model) : ModelLoader, IDisposable
{
    private ITransformer _model = model;
    private CancellationTokenSource _source = new();
    public override ITransformer GetModel() => _model;
    public override IChangeToken GetReloadToken() => new CancellationChangeToken(_source.Token);
    public void Replace(ITransformer next)
    {
        _model = next;
        var old = _source;
        _source = new();
        old.Cancel();
        old.Dispose();
    }
    public void Dispose() => _source.Dispose();
}
