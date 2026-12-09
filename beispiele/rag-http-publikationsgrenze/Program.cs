using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using System.Net;
using System.Text;

const string marker = "data: SYNTHETIC\n\n";
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
var ct = deadline.Token;
var modes = new[] { "early", "gate", "after-commit", "already-observed" };
var cases = modes.ToDictionary(x => x, _ => new Scenario());
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
await using var app = builder.Build();

app.MapGet("/read/{mode}", async (string mode, HttpContext ctx) =>
{
    var gate = cases[mode];
    var original = gate.Read();
    var allowed = true;
    if (mode == "already-observed")
    {
        ctx.Response.ContentType = "text/event-stream";
        await WriteFrame(ctx, marker, ct);
        await gate.Resume.Task.WaitAsync(ct);
        if (gate.IsCurrent(original))
            await WriteFrame(ctx, "data: SECOND\n\n", ct);
        return;
    }
    if (mode == "after-commit")
        allowed = gate.IsCurrent(original);
    gate.Reached.SetResult();
    await gate.Resume.Task.WaitAsync(ct);
    if (mode == "gate")
        allowed = gate.IsCurrent(original);
    ctx.Response.ContentType = "text/event-stream";
    await WriteFrame(ctx, allowed ? marker : "data: REVOKED\n\n", ct);
});
await app.StartAsync(ct);
try
{
    var address = app.Services.GetRequiredService<IServer>()
        .Features.Get<IServerAddressesFeature>()!.Addresses.Single();
    using var client = new HttpClient(new SocketsHttpHandler { UseProxy = false }) { BaseAddress = new(address) };
    foreach (var mode in modes)
    {
        var gate = cases[mode];
        var pending = client.GetAsync("/read/" + mode, HttpCompletionOption.ResponseHeadersRead, ct);
        if (mode == "already-observed")
        {
            using var response = await pending;
            using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream);
            Check(await reader.ReadLineAsync(ct) == "data: SYNTHETIC", mode);
            gate.Revoke();
            gate.Resume.SetResult();
            Check(await reader.ReadToEndAsync(ct) == "\n", mode);
        }
        else
        {
            await gate.Reached.Task.WaitAsync(ct);
            gate.Revoke();
            gate.Resume.SetResult();
            using var response = await pending;
            var expected = mode == "gate" ? "data: REVOKED\n\n" : marker;
            Check(await response.Content.ReadAsStringAsync(ct) == expected, mode);
        }
        Console.WriteLine(mode + " PASS");
    }
}
finally
{
    await app.StopAsync(CancellationToken.None);
}

static async Task WriteFrame(HttpContext ctx, string frame, CancellationToken token)
{
    var bytes = Encoding.UTF8.GetBytes(frame);
    bytes.AsSpan().CopyTo(ctx.Response.BodyWriter.GetSpan(bytes.Length));
    ctx.Response.BodyWriter.Advance(bytes.Length);
    var flush = await ctx.Response.BodyWriter.FlushAsync(token);
    if (flush.IsCanceled || flush.IsCompleted)
        throw new IOException("Flush did not accept the frame.");
}

static void Check(bool condition, string mode)
{
    if (!condition) throw new InvalidOperationException(mode);
}

sealed class Scenario
{
    private readonly object sync = new();
    private int generation;
    public TaskCompletionSource Reached { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Resume { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Read() { lock (sync) return generation; }
    public bool IsCurrent(int original) { lock (sync) return original == generation; }
    public void Revoke() { lock (sync) generation++; }
}
