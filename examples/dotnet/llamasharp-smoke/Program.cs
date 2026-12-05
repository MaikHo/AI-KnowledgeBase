using System.Diagnostics;
using System.Runtime.InteropServices;
using LLama;
using LLama.Common;
using LLama.Sampling;

if (args.Length != 1 || !File.Exists(args[0]))
{
    Console.Error.WriteLine("Aufruf: dotnet run -c Release -- /pfad/zum/modell.gguf");
    return 2;
}

using var stop = new CancellationTokenSource(TimeSpan.FromMinutes(2));
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
var config = new ModelParams(args[0]) { ContextSize = 1024, GpuLayerCount = 0 };
var clock = Stopwatch.StartNew();
using var weights = LLamaWeights.LoadFromFile(config);
Console.Error.WriteLine($"Modell geladen in {clock.ElapsedMilliseconds} ms auf {RuntimeInformation.RuntimeIdentifier}");

var executor = new StatelessExecutor(weights, config) { ApplyTemplate = true };
foreach (var prompt in new[] {
    "Reply with only the result of 2 + 2.",
    "Reply with only the result of 5 + 2."
})
{
    clock.Restart();
    var first = true;
    var inference = new InferenceParams {
        MaxTokens = 24,
        SamplingPipeline = new DefaultSamplingPipeline { Temperature = 0 }
    };
    await foreach (var piece in executor.InferAsync(prompt, inference, stop.Token))
    {
        if (first && !string.IsNullOrEmpty(piece))
        {
            Console.Error.WriteLine($"Erstes nichtleeres Textfragment nach {clock.ElapsedMilliseconds} ms");
            first = false;
        }
        Console.Write(piece);
    }
    Console.WriteLine();
    if (first) { Console.Error.WriteLine("Keine Textausgabe."); return 1; }
}
return 0;
