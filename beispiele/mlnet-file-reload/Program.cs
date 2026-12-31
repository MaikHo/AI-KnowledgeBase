using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.ML;
using Microsoft.ML;

if (args.Length is < 1 or > 2 || args[0] is not ("5" or "6") ||
    (args.Length == 2 && args[1] != "rename"))
    throw new ArgumentException("Expected package profile 5 or 6 and optional rename.");
var ml = new MLContext(seed: 1);
var input = new Input { A = 11, B = 22, C = 33 };
var data = ml.Data.LoadFromEnumerable(new[] { input });
byte[] Model(string column)
{
    using var stream = new MemoryStream();
    ml.Model.Save(ml.Transforms.CopyColumns("Result", column).Fit(data), data.Schema, stream);
    return stream.ToArray();
}
var m1 = Model(nameof(Input.A));
var m2 = Model(nameof(Input.B));
var m3 = Model(nameof(Input.C));
var root = Path.Combine(Path.GetTempPath(), "mlnet-reload-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    if (args.Length == 2) RunRename();
    else
    {
        Run("control", false);
        Run("failure", true);
    }
    Console.WriteLine($"PASS profile {args[0]}");
}
finally { Directory.Delete(root, recursive: true); }

void RunRename()
{
    var file = Path.Combine(root, "active.zip");
    var staged = Path.Combine(root, "staged.zip");
    File.WriteAllBytes(file, m1);
    // Prepare the complete replacement before starting either watcher.
    File.WriteAllBytes(staged, m2);
    var events = new ReloadLog();
    var services = new ServiceCollection();
    services.AddLogging(b => b.SetMinimumLevel(LogLevel.Debug).AddProvider(events));
    services.AddPredictionEnginePool<Input, Output>().FromFile(file, watchForChanges: true);
    using var provider = services.BuildServiceProvider();
    var pool = provider.GetRequiredService<PredictionEnginePool<Input, Output>>();
    Snapshot("initial", 11, 11, 11);

    var renamed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    var watcherErrors = new ConcurrentQueue<Exception>();
    int changed = 0;
    int created = 0;
    using var witness = new FileSystemWatcher(root, Path.GetFileName(file));
    witness.Changed += (_, _) => Interlocked.Increment(ref changed);
    witness.Created += (_, _) => Interlocked.Increment(ref created);
    witness.Renamed += (_, e) =>
    {
        if (e.FullPath == file && e.OldFullPath == staged) renamed.TrySetResult(true);
    };
    witness.Error += (_, e) => watcherErrors.Enqueue(e.GetException());
    witness.EnableRaisingEvents = true;
    int previous = events.Count(101);
    int errors = events.Count(103);
    // Both paths are in the same private temporary directory. No production files.
    File.Move(staged, file, overwrite: true);
    renamed.Task.WaitAsync(TimeSpan.FromSeconds(15)).GetAwaiter().GetResult();
    // A bounded absence observation, not a guarantee of future event delivery.
    Thread.Sleep(TimeSpan.FromSeconds(1));
    if (!File.ReadAllBytes(file).SequenceEqual(m2) || File.Exists(staged) ||
        Volatile.Read(ref changed) != 0 || Volatile.Read(ref created) != 0 ||
        events.Count(101) != previous || events.Count(103) != errors || !watcherErrors.IsEmpty)
        throw new Exception("Unexpected watcher or loader behavior after replacing the file.");
    Console.WriteLine("rename: witnessed rename=yes, changed=0, created=0, loader completions=0 (1s)");
    Snapshot("rename", 22, 11, 11);

    // Positive control: an in-place write of another complete model does cause a reload.
    previous = events.Count(101);
    File.WriteAllBytes(file, m3);
    events.WaitForNew(101, previous);
    events.WaitForQuiet();
    if (Volatile.Read(ref changed) == 0 || events.Count(103) != errors || !watcherErrors.IsEmpty)
        throw new Exception("In-place control did not produce the expected successful change.");
    Console.WriteLine("in-place: witnessed changed=yes, new loader completion=yes");
    Snapshot("in-place", 33, 33, 33);

    void Snapshot(string stage, float expectedDisk, float expectedLoader, float expectedPool)
    {
        float Value(ITransformer model) => ml.Data.CreateEnumerable<Output>(model.Transform(data), false).Single().Result;
        using var stream = File.OpenRead(file);
        var diskModel = ml.Model.Load(stream, out _);
        float disk = Value(diskModel);
        float loader = Value(pool.GetModel());
        var first = pool.GetPredictionEngine();
        var second = pool.GetPredictionEngine();
        float a = first.Predict(input).Result, b = second.Predict(input).Result;
        if (ReferenceEquals(first, second)) throw new Exception("Same engine rented twice.");
        pool.ReturnPredictionEngine(second);
        pool.ReturnPredictionEngine(first);
        if (disk != expectedDisk || loader != expectedLoader || a != expectedPool || b != expectedPool)
            throw new Exception($"{stage}: disk={disk}, loader={loader}, pool={a}/{b}");
        Console.WriteLine($"{stage}: disk={disk}, loader={loader}, pool={a}/{b}");
    }
}

void Run(string name, bool injectInvalid)
{
    var file = Path.Combine(root, $"{name}.zip");
    File.WriteAllBytes(file, m1);
    var events = new ReloadLog();
    var services = new ServiceCollection();
    services.AddLogging(b => b.SetMinimumLevel(LogLevel.Debug).AddProvider(events));
    services.AddPredictionEnginePool<Input, Output>().FromFile(file, watchForChanges: true);
    using var provider = services.BuildServiceProvider();
    var pool = provider.GetRequiredService<PredictionEnginePool<Input, Output>>();
    Snapshot("initial", 11, 11);
    if (injectInvalid)
    {
        WriteAndObserve(new byte[] { 1, 2, 3, 4 }, 103);
        Snapshot("invalid", 11, 11);
    }
    WriteAndObserve(m2, 101);
    Snapshot("valid-M2", 22, injectInvalid ? 11 : 22);
    WriteAndObserve(m3, 101);
    Snapshot("valid-M3", 33, injectInvalid ? 11 : 33);
    if (injectInvalid)
    {
        // A separate provider (not a live traffic switch) loads the already validated M3 file.
        var rebuiltServices = new ServiceCollection();
        rebuiltServices.AddPredictionEnginePool<Input, Output>().FromFile(file, watchForChanges: false);
        using var rebuiltProvider = rebuiltServices.BuildServiceProvider();
        var rebuilt = rebuiltProvider.GetRequiredService<PredictionEnginePool<Input, Output>>();
        var engine = rebuilt.GetPredictionEngine();
        var value = engine.Predict(input).Result;
        rebuilt.ReturnPredictionEngine(engine);
        if (value != 33) throw new Exception($"rebuilt pool: {value}");
        Console.WriteLine($"failure/rebuilt-from-M3: pool={value}");
    }

    void WriteAndObserve(byte[] bytes, int expectedEvent)
    {
        // A known changed-file operation. Do not rely on fixed sleep as proof of a load.
        var previous = events.Count(expectedEvent);
        File.WriteAllBytes(file, bytes);
        events.WaitForNew(expectedEvent, previous);
        events.WaitForQuiet();
    }
    void Snapshot(string stage, float expectedLoader, float expectedPool)
    {
        var transformed = pool.GetModel().Transform(data);
        var loaderValue = ml.Data.CreateEnumerable<Output>(transformed, reuseRowObject: false).Single().Result;
        var rented = pool.GetPredictionEngine();
        var poolValue = rented.Predict(input).Result;
        // Hold the first engine while renting the second so one cached instance cannot mask a new pool.
        var second = pool.GetPredictionEngine();
        var secondValue = second.Predict(input).Result;
        if (ReferenceEquals(rented, second)) throw new Exception("Two concurrent rentals returned one object.");
        pool.ReturnPredictionEngine(second);
        pool.ReturnPredictionEngine(rented);
        if (loaderValue != expectedLoader || poolValue != expectedPool || secondValue != expectedPool)
            throw new Exception($"{name}/{stage}: loader {loaderValue}, pool {poolValue}/{secondValue}");
        Console.WriteLine($"{name}/{stage}: loader={loaderValue}, pool={poolValue}/{secondValue}");
    }
}
public sealed class Input { public float A { get; set; } public float B { get; set; } public float C { get; set; } }
public sealed class Output { public float Result { get; set; } }

public sealed class ReloadLog : ILoggerProvider
{
    private readonly ConcurrentDictionary<int, int> _counts = new();
    private long _last = Stopwatch.GetTimestamp();
    public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);
    public int Count(int id) => _counts.GetValueOrDefault(id);
    public void WaitForNew(int id, int previous)
    {
        if (!SpinWait.SpinUntil(() => Count(id) > previous, TimeSpan.FromSeconds(15)))
            throw new TimeoutException($"No new file-loader event {id}");
    }
    public void WaitForQuiet()
    {
        if (!SpinWait.SpinUntil(() => Stopwatch.GetElapsedTime(Interlocked.Read(ref _last)) >= TimeSpan.FromMilliseconds(300),
                TimeSpan.FromSeconds(10)))
            throw new TimeoutException("Watcher did not settle");
    }
    public void Dispose() { }
    private sealed class Logger(ReloadLog owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? ex, Func<TState, Exception?, string> formatter)
        {
            if (!category.EndsWith(".FileModelLoader", StringComparison.Ordinal)) return;
            Interlocked.Exchange(ref owner._last, Stopwatch.GetTimestamp());
            // ID 101 is shared by the informational intermediate message and the final debug message.
            if (eventId.Id == 101 && logLevel != LogLevel.Debug) return;
            owner._counts.AddOrUpdate(eventId.Id, 1, (_, old) => old + 1);
        }
    }
}
