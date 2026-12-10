#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false
#:property TreatWarningsAsErrors=true
using System.Net;
using System.Threading.Channels;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

// Nur Labor: fiktive Berechnung und Prüfsignale, kein Modell und keine Latenzmessung.
var builder = WebApplication.CreateBuilder([]);
builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
builder.Logging.ClearProviders();
await using var app = builder.Build();
var queue = Channel.CreateBounded<Auftrag>(new BoundedChannelOptions(1)
{
    FullMode = BoundedChannelFullMode.Wait,
    SingleReader = true
});
var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
var auftraege = new Dictionary<int, Auftrag>();
var zustandSperre = new object();
var stopping = app.Lifetime.ApplicationStopping;

app.MapGet("/ready", () => Results.Ok());
app.MapGet("/stand/{id:int}", (int id) =>
{
    lock (zustandSperre)
    {
        return auftraege.TryGetValue(id, out var a)
            ? Results.Ok(new { a.Stand, a.AbbruchGesehen })
            : Results.NotFound();
    }
});
app.MapPost("/freigabe", () =>
{
    freigabe.TrySetResult();
    return Results.NoContent();
});
app.MapPost("/anfrage/{id:int}", async (int id, HttpContext http) =>
{
    if (id is < 1 or > 4)
        return Results.BadRequest();
    var auftrag = new Auftrag(id, http.RequestAborted);
    lock (zustandSperre)
    {
        if (!auftraege.TryAdd(id, auftrag))
            return Results.Conflict();
        if (!queue.Writer.TryWrite(auftrag))
        {
            auftrag.Stand = "abgewiesen";
            return Results.Json(new { id, stand = auftrag.Stand }, statusCode: 503);
        }
        auftrag.Stand = "wartet";
    }
    using var beobachtung = http.RequestAborted.Register(() =>
    {
        lock (zustandSperre) auftrag.AbbruchGesehen = true;
    });
    try
    {
        return Results.Ok(new { id, stand = await auftrag.Ende.Task.WaitAsync(stopping) });
    }
    catch (OperationCanceledException) when (stopping.IsCancellationRequested)
    {
        return Results.StatusCode(503);
    }
});

await app.StartAsync();
var worker = Verarbeiten();
Console.WriteLine(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single());
try { await app.WaitForShutdownAsync(); }
finally
{
    queue.Writer.TryComplete();
    try { await worker; }
    catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
}

async Task Verarbeiten()
{
    await foreach (var a in queue.Reader.ReadAllAsync(stopping))
    {
        lock (zustandSperre)
        {
            if (a.Abbruch.IsCancellationRequested)
            {
                a.Stand = "vor-berechnung-abgebrochen";
                a.Ende.SetResult(a.Stand);
                continue;
            }

            a.Stand = "rechnet";
        }
        if (a.Id == 1) await freigabe.Task.WaitAsync(stopping);
        lock (zustandSperre)
        {
            a.Stand = "berechnet";
            a.Ende.SetResult(a.Stand);
        }
    }
}

sealed class Auftrag(int id, CancellationToken abbruch)
{
    public int Id { get; } = id;
    public CancellationToken Abbruch { get; } = abbruch;
    public string Stand { get; set; } = "neu";
    public bool AbbruchGesehen { get; set; }
    public TaskCompletionSource<string> Ende { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
