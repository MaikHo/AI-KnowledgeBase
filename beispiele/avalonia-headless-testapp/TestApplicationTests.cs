using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Xunit;

#if REGISTER_TEST_APP
[assembly: AvaloniaTestApplication(typeof(ProbeSetup))]
#endif

public static class ProbeSetup
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<ProbeApp>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

public sealed class ProbeApp : Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        Resources["probe-resource"] = "synthetic";
    }
}

public sealed record ProbeModel(string[] Items);

public sealed class TestApplicationTests
{
    private static readonly HashSet<ProbeApp> Seen = new(ReferenceEqualityComparer.Instance);
    [AvaloniaFact]
    public void FirstTestUsesRegisteredApplication() => Check("alpha");

    [AvaloniaFact]
    public void SecondTestUsesRegisteredApplication() => Check("beta");

    private static void Check(string expected)
    {
        var app = Assert.IsType<ProbeApp>(Application.Current);
        lock (Seen) Assert.True(Seen.Add(app));
        Assert.Equal("synthetic", app.Resources["probe-resource"]);
        app.Resources["probe-resource"] = "changed-" + expected;
        Assert.True(Dispatcher.UIThread.SupportsRunLoops);

        var list = new ListBox
        {
            DataContext = new ProbeModel([expected, "other"])
        };
        list.Bind(ItemsControl.ItemsSourceProperty, new Binding(nameof(ProbeModel.Items)));
        var window = new Window { Width = 360, Height = 240, Content = list };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var container = Assert.IsType<ListBoxItem>(list.ContainerFromIndex(0));
            Assert.Equal(expected, container.Content);
        }
        finally
        {
            window.Close();
        }
    }
}
