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
}
