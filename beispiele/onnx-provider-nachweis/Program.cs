using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.ML.OnnxRuntime;

const string cpu = "CPUExecutionProvider";
const string strictKey = "session.disable_cpu_ep_fallback";
if (args.Length != 1) throw new ArgumentException("Supply the generated synthetic fixture.");
var model = Path.GetFullPath(args[0]);
OrtEnv.Instance().DisableTelemetryEvents();
Require(OrtEnv.Instance().GetVersionString() == "1.32.0", "Native runtime version mismatch.");
using var temp = new TemporaryDirectory();
var optimized = Path.Combine(temp.Path, "optimized.onnx");
var noRun = RunCpu(model, Path.Combine(temp.Path, "no-run"), null, false);
Require(noRun.Length == 0, "No-run profile contained a kernel event.");
Console.WriteLine("1 no run: 0 kernel events (not execution evidence)");
var original = RunCpu(model, Path.Combine(temp.Path, "original"), optimized, true);
Require(original.Length > 0 && original.All(x => x == cpu), "Original provider evidence.");
Console.WriteLine($"2 original: {original.Length} CPU kernel events, result [6, 6]");
Require(File.Exists(optimized), "Missing optimized artifact.");
var after = RunCpu(optimized, Path.Combine(temp.Path, "optimized"), null, true);
Require(after.Length > 0 && after.All(x => x == cpu), "Optimized provider evidence.");
Console.WriteLine($"3 optimized: {after.Length} CPU kernel events, result [6, 6]");
using (var strict = Options(null, null))
{
    strict.AddSessionConfigEntry(strictKey, "1");
    try
    {
        using var rejected = new InferenceSession(model, strict);
        throw new InvalidOperationException("Conflicting explicit CPU session accepted.");
    }
    catch (OnnxRuntimeException ex)
    {
        Require(ex.Message.Contains("explicitly added the CPU EP", StringComparison.Ordinal) &&
                ex.Message.Contains("disabled fallback", StringComparison.Ordinal), ex.Message);
    }
}
Console.WriteLine("4 explicit CPU + disabled fallback: rejected for documented conflict");
using (var implicitCpu = Options(null, null, false))
{
    implicitCpu.AddSessionConfigEntry(strictKey, "1");
    try
    {
        using var rejected = new InferenceSession(model, implicitCpu);
        throw new InvalidOperationException("Strict default CPU graph accepted.");
    }
    catch (OnnxRuntimeException ex)
    {
        Require(ex.Message.Contains("nodes that are assigned to the default CPU EP", StringComparison.Ordinal) &&
                ex.Message.Contains("disabled", StringComparison.Ordinal), ex.Message);
    }
}
Console.WriteLine("5 implicit CPU graph + disabled fallback: rejected for assigned CPU nodes");
Console.WriteLine($"fixture SHA256={Hash(model)}; optimized SHA256={Hash(optimized)}");
Console.WriteLine("C#: 5/5; no GPU or latency measurement");

static SessionOptions Options(string? prefix, string? optimized, bool explicitCpu = true)
{
    var opts = new SessionOptions
    {
        IntraOpNumThreads = 1,
        InterOpNumThreads = 1,
        GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_BASIC
    };
    if (explicitCpu) opts.AppendExecutionProvider_CPU();
    if (prefix is not null)
    {
        opts.ProfileOutputPathPrefix = prefix;
        opts.EnableProfiling = true;
    }
    if (optimized is not null) opts.OptimizedModelFilePath = optimized;
    return opts;
}

static string[] RunCpu(string model, string prefix, string? optimized, bool execute)
{
    using var opts = Options(prefix, optimized);
    using var sess = new InferenceSession(model, opts);
    if (execute)
    {
        using var input = OrtValue.CreateTensorValueFromMemory(new float[] { 2, 4 }, new long[] { 1, 2 });
        using var run = new RunOptions();
        using var output = sess.Run(run, new Dictionary<string, OrtValue> { ["x"] = input }, sess.OutputNames);
        Require(output.Single().GetTensorDataAsSpan<float>().SequenceEqual(new float[] { 6, 6 }), "Output mismatch.");
    }
    using var profile = JsonDocument.Parse(File.ReadAllBytes(sess.EndProfiling()));
    return profile.RootElement.EnumerateArray()
        .Where(e => e.TryGetProperty("cat", out var cat) && cat.GetString() == "Node" &&
                    e.TryGetProperty("name", out var name) && name.GetString()!.EndsWith("_kernel_time", StringComparison.Ordinal))
        .Select(e => e.GetProperty("args").GetProperty("provider").GetString() ?? throw new InvalidOperationException("Missing provider"))
        .ToArray();
}

static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
sealed class TemporaryDirectory : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("ort-provider-probe-").FullName;
    public void Dispose() => Directory.Delete(Path, true);
}
