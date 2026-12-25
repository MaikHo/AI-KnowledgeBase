using Avalonia;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.ReactiveUI;
using System.Reactive.Disposables;

public sealed class ProbeApplication : Application { }
public static class ProbeEntry
{
    public static bool EarlyRead;
    public static bool EarlyScheduler;
    public static bool ReadyScheduler;
    public static AppBuilder BuildAvaloniaApp()
    {
        var builder = AppBuilder.Configure<ProbeApplication>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
        var originalRuntime = builder.RuntimePlatformServicesInitializer;
        if (EarlyRead || EarlyScheduler)
        {
            builder.UseRuntimePlatformSubsystem(() =>
            {
                originalRuntime?.Invoke();
                // Explicit deterministic interposition before the actual headless windowing initialization.
                if (EarlyScheduler)
                {
                    Task.Run(() =>
                    {
                        // The negative control uses only the public scheduler before windowing.
                        // Do not read Dispatcher.UIThread here, even for observation.
                        using var work = AvaloniaScheduler.Instance.Schedule(0, TimeSpan.Zero,
                            (_, _) => Disposable.Empty);
                    }).GetAwaiter().GetResult();
                    Console.WriteLine("background_early_scheduler_returned=True");
                }
                else
                {
                    var controlled = Task.Run(() => Dispatcher.UIThread.SupportsRunLoops).GetAwaiter().GetResult();
                    Console.WriteLine($"background_early_supports_run_loops={controlled}");
                }
            }, "ControlledSyntheticProbe");
        }
        return builder;
    }
}
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Contains("scope-owner"))
            return await ProbeDispatcherOwnershipAsync();

        ProbeEntry.EarlyRead = args.Contains("early");
        ProbeEntry.EarlyScheduler = args.Contains("early-scheduler");
        ProbeEntry.ReadyScheduler = args.Contains("ready-scheduler");
        var expectFailure = ProbeEntry.EarlyRead || ProbeEntry.EarlyScheduler;
        var session = HeadlessUnitTestSession.StartNew(typeof(ProbeEntry));
        try
        {
            var value = await session.Dispatch(async () =>
            {
                Console.WriteLine($"action_supports_run_loops={Dispatcher.UIThread.SupportsRunLoops}");
                if (ProbeEntry.ReadyScheduler)
                {
                    var delivered = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
                    using var work = await Task.Run(() => AvaloniaScheduler.Instance.Schedule(42, TimeSpan.Zero,
                        (_, number) => { delivered.TrySetResult(number); return Disposable.Empty; }));
                    return await delivered.Task.WaitAsync(TimeSpan.FromSeconds(5));
                }
                await Task.Yield();
                return 42;
            }, CancellationToken.None);
            Console.WriteLine($"result={value}");
            session.Dispose();
            return value == 42 && !expectFailure ? 0 : 1;
        }
        catch (Exception e)
        {
            Console.WriteLine($"exception={e.GetType().FullName}");
            Console.WriteLine(e.StackTrace);
            // The intentionally broken synthetic dispatcher cannot be drained safely. This dedicated
            // probe process exits after recording the expected failure; no user or test state survives.
            Environment.Exit(expectFailure && e is PlatformNotSupportedException ? 0 : 2);
            return 2;
        }
    }

    private static async Task<int> ProbeDispatcherOwnershipAsync()
    {
        var session = HeadlessUnitTestSession.StartNew(typeof(ProbeEntry));
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            // Capture the dispatcher in the first isolated application scope.
            var owner = await session.Dispatch(() => Dispatcher.UIThread, timeout.Token);
            var outcome = await session.Dispatch(() =>
            {
                var current = Dispatcher.UIThread;
                bool distinct = !ReferenceEquals(owner, current);
                bool lateGlobal = false;
                bool lateBound = false;
                bool currentControl = false;

                // Both delayed callbacks represent work created in the first scope.
                // The first resolves the global property only at delivery time.
                Dispatcher.UIThread.Post(() => lateGlobal = true);
                owner.Post(() => lateBound = true);
                current.Post(() => currentControl = true);
                current.RunJobs();

                Console.WriteLine($"distinct_dispatchers={distinct}");
                Console.WriteLine($"late_global_ran_in_new_scope={lateGlobal}");
                Console.WriteLine($"late_bound_ran_in_new_scope={lateBound}");
                Console.WriteLine($"current_control_ran={currentControl}");
                return distinct && lateGlobal && !lateBound && currentControl;
            }, timeout.Token);
            return outcome ? 0 : 1;
        }
        finally
        {
            // Dispatch continuations can execute on the dispatcher itself.
            // Dispose joins that dispatcher, so move disposal off its thread.
            await Task.Run(session.Dispose);
        }
    }

}
