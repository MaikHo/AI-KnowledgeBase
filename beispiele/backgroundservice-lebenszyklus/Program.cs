using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// This budget only detects a stuck test. The gates determine the ordering.
static TaskCompletionSource Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);
static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

var budget = TimeSpan.FromSeconds(10);
IHost BuildHost(BackgroundService worker)
{
    var builder = Host.CreateApplicationBuilder();
    builder.Logging.ClearProviders();
    builder.Services.AddHostedService(_ => worker);
    return builder.Build();
}

// 1. Host StartAsync and even ApplicationStarted do not prove worker readiness.
var entered = Gate();
var allowInit = Gate();
var ready = Gate();
var stopped = Gate();
var background = new ProbeWorker(async token =>
{
    entered.TrySetResult();
    // Intentionally synchronous before the first await: a test-only old/new behavior boundary.
    allowInit.Task.WaitAsync(budget).GetAwaiter().GetResult();
    ready.TrySetResult();
    try { await Task.Delay(Timeout.InfiniteTimeSpan, token); }
    catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    finally { stopped.TrySetResult(); }
});
using (var host = BuildHost(background))
{
    var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
    try
    {
        await host.StartAsync().WaitAsync(budget);
        await entered.Task.WaitAsync(budget);
        Check(lifetime.ApplicationStarted.IsCancellationRequested && !ready.Task.IsCompleted,
            "Host startup is visible before worker initialization completed.");
    }
    finally { allowInit.TrySetResult(); }
    await ready.Task.WaitAsync(budget);
    await host.StopAsync().WaitAsync(budget);
    await background.ExecuteTask!.WaitAsync(budget);
    Check(stopped.Task.IsCompletedSuccessfully, "Cooperative stop did not finish cleanup.");
}
Console.WriteLine("1 host-started != worker-ready; cooperative stop observed");

// 2. A deliberately awaited, cancellable startup initialization delays host startup.
var explicitEntered = Gate();
var explicitReady = Gate();
var explicitWorker = new InitializedWorker(explicitEntered, explicitReady);
using (var host = BuildHost(explicitWorker))
{
    var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
    var start = host.StartAsync();
    try
    {
        await explicitEntered.Task.WaitAsync(budget);
        Check(!start.IsCompleted && !lifetime.ApplicationStarted.IsCancellationRequested,
            "Host reported startup before explicit initialization.");
    }
    finally { explicitReady.TrySetResult(); }
    await start.WaitAsync(budget);
    Check(lifetime.ApplicationStarted.IsCancellationRequested, "Host did not start after initialization.");
    await host.StopAsync().WaitAsync(budget);
    await explicitWorker.ExecuteTask!.WaitAsync(budget);
}
Console.WriteLine("2 awaited StartAsync initialization gates host startup");

// 3. StopAsync can end while an uncooperative worker remains alive.
var workEntered = Gate();
var workRelease = Gate();
var cancelSeen = Gate();
using (var worker = new ProbeWorker(async token =>
{
    using var registration = token.Register(() => cancelSeen.TrySetResult());
    workEntered.TrySetResult();
    await workRelease.Task; // deliberate non-cooperative work
}))
{
    await worker.StartAsync(CancellationToken.None).WaitAsync(budget);
    await workEntered.Task.WaitAsync(budget);
    using var expired = new CancellationTokenSource();
    expired.Cancel();
    try
    {
        await worker.StopAsync(expired.Token).WaitAsync(budget);
        await cancelSeen.Task.WaitAsync(budget);
        Check(!worker.ExecuteTask!.IsCompleted, "StopAsync did not return before the worker ended.");
    }
    finally { workRelease.TrySetResult(); }
    await worker.ExecuteTask!.WaitAsync(budget);
}
Console.WriteLine("3 canceled shutdown-wait returned; actual worker finished only after release");

// 4. A synchronous cancellation callback may delay even StopAsync with an expired wait token.
var callbackEntered = Gate();
var callbackRelease = Gate();
var callbackWorkerEntered = Gate();
var callbackWorkRelease = Gate();
using (var worker = new ProbeWorker(async token =>
{
    using var registration = token.Register(() =>
    {
        callbackEntered.TrySetResult();
        callbackRelease.Task.WaitAsync(budget).GetAwaiter().GetResult();
    });
    callbackWorkerEntered.TrySetResult();
    await callbackWorkRelease.Task;
}))
{
    await worker.StartAsync(CancellationToken.None).WaitAsync(budget);
    await callbackWorkerEntered.Task.WaitAsync(budget);
    using var expired = new CancellationTokenSource();
    expired.Cancel();
    var stop = Task.Run(() => worker.StopAsync(expired.Token));
    try
    {
        await callbackEntered.Task.WaitAsync(budget);
        Check(!stop.IsCompleted, "StopAsync returned despite its blocked cancellation callback.");
        callbackRelease.TrySetResult();
        await stop.WaitAsync(budget);
        Check(!worker.ExecuteTask!.IsCompleted, "Worker was expected to remain pending.");
    }
    finally
    {
        callbackRelease.TrySetResult();
        callbackWorkRelease.TrySetResult();
    }
    await worker.ExecuteTask!.WaitAsync(budget);
}
Console.WriteLine("4 expired wait token did not preempt a synchronous cancellation callback");

sealed class ProbeWorker(Func<CancellationToken, Task> execute) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => execute(stoppingToken);
}

sealed class InitializedWorker(TaskCompletionSource entered, TaskCompletionSource allow) : BackgroundService
{
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        entered.TrySetResult();
        await allow.Task.WaitAsync(cancellationToken); // await initialization before reporting startup
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken); }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
