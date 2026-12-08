using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(RenderSetup))]

public static class RenderSetup
{
    internal static bool Fake => Environment.GetEnvironmentVariable("FAKE_DRAWING") == "1";

    public static AppBuilder BuildAvaloniaApp()
    {
        var builder = AppBuilder.Configure<RenderApp>();
        return Fake
            ? builder.UseHeadless(new AvaloniaHeadlessPlatformOptions())
            : builder.UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}

public sealed class RenderApp : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());
}

public sealed class FrameTests
{
    [AvaloniaFact]
    public void LayoutSucceedsWithEitherDrawingBackend()
    {
        var window = CreateWindow();
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var border = Assert.IsType<Border>(window.Content);
            Assert.Equal(48, border.Bounds.Width);
            Assert.Equal(32, border.Bounds.Height);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void RenderOracleChecksTheActualOutput()
    {
        var window = CreateWindow();
        try
        {
            window.Show();
            if (RenderSetup.Fake)
            {
                Assert.Throws<NotSupportedException>(() => window.GetLastRenderedFrame());
                return;
            }

            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            Assert.Equal(new PixelSize(48, 32), frame.PixelSize);
            Assert.Equal(Colors.Red, CenterPixel(frame));
        }
        finally { window.Close(); }
    }

    private static Window CreateWindow() => new()
    {
        Width = 48, Height = 32, SystemDecorations = SystemDecorations.None,
        Content = new Border
        {
            Background = Environment.GetEnvironmentVariable("MUTATE_COLOR") == "1" ? Brushes.Blue : Brushes.Red
        }
    };

    private static Color CenterPixel(WriteableBitmap bitmap)
    {
        using var buffer = bitmap.Lock();
        bool rgba = buffer.Format.Equals(PixelFormat.Rgba8888);
        if (!rgba && !buffer.Format.Equals(PixelFormat.Bgra8888))
            throw new NotSupportedException($"Unbekanntes Framebufferformat: {buffer.Format}");
        var offset = (buffer.Size.Height / 2) * buffer.RowBytes + (buffer.Size.Width / 2) * 4;
        var bytes = new byte[4];
        Marshal.Copy(IntPtr.Add(buffer.Address, offset), bytes, 0, bytes.Length);
        return rgba ? Color.FromRgb(bytes[0], bytes[1], bytes[2]) : Color.FromRgb(bytes[2], bytes[1], bytes[0]);
    }
}
