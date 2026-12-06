using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(TestAppSetup))]

public static class TestAppSetup
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestApp>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

public sealed class TestApp : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());
}

public sealed class StatusBindingTests
{
    [Fact]
    public void GetterUsesCurrentLanguage()
    {
        var state = new StatusState();
        Assert.Equal("1 Treffer", state.Text);
        state.SwitchToEnglish(true);
        Assert.Equal("1 result", state.Text);
        state.SwitchToEnglish(false);
        Assert.Equal("1 Treffer", state.Text);
    }

    [AvaloniaFact]
    public void BoundTextTracksLanguage()
    {
        var state = new StatusState();
        var text = new TextBlock { DataContext = state };
        using var binding = text.Bind(TextBlock.TextProperty, new Binding(nameof(StatusState.Text)));
        var window = new Window { Content = text };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("1 Treffer", text.Text);
            state.SwitchToEnglish(true);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("1 result", text.Text);
            state.SwitchToEnglish(false);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("1 Treffer", text.Text);
        }
        finally { window.Close(); }
    }
}

public sealed class StatusState : INotifyPropertyChanged
{
    private bool _english;
    public string Text => _english ? "1 result" : "1 Treffer";
    public event PropertyChangedEventHandler? PropertyChanged;
    public void SwitchToEnglish(bool value)
    {
        _english = value;
        if (Environment.GetEnvironmentVariable("DROP_STATUS_NOTIFICATION") != "1")
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Text)));
    }
}
