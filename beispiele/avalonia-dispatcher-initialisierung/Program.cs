using Avalonia;
using Avalonia.Headless;
using Avalonia.Threading;

public sealed class ProbeApplication : Application { }
public static class ProbeEntry
{
    public static bool EarlyRead;
    public static AppBuilder BuildAvaloniaApp()
    {
        var builder = AppBuilder.Configure<ProbeApplication>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
        var originalRuntime = builder.RuntimePlatformServicesInitializer;
        if (EarlyRead)
        {
            builder.UseRuntimePlatformSubsystem(() =>
            {
                originalRuntime?.Invoke();
                // Explicit deterministic interposition before the actual headless windowing initialization.
                var controlled = Task.Run(() => Dispatcher.UIThread.SupportsRunLoops).GetAwaiter().GetResult();
                Console.WriteLine($"background_early_supports_run_loops={controlled}");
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
        var session = HeadlessUnitTestSession.StartNew(typeof(ProbeEntry));
        try
        {
            var value = await session.Dispatch(async () =>
            {
                Console.WriteLine($"action_supports_run_loops={Dispatcher.UIThread.SupportsRunLoops}");
                await Task.Yield();
                return 42;
            }, CancellationToken.None);
            Console.WriteLine($"result={value}");
            session.Dispose();
            return value == 42 && !ProbeEntry.EarlyRead ? 0 : 1;
        }
        catch (Exception e)
        {
            Console.WriteLine($"exception={e.GetType().FullName}");
            Console.WriteLine(e.StackTrace);
            // The intentionally broken synthetic dispatcher cannot be drained safely. This dedicated
            // probe process exits after recording the expected failure; no user or test state survives.
            Environment.Exit(ProbeEntry.EarlyRead && e is PlatformNotSupportedException ? 0 : 2);
            return 2;
        }
    }
}
