#:sdk Microsoft.NET.Sdk.Web
#:project ../mlnet-klassifikation/MlNetLabor.csproj
#:property PublishAot=false
#:property TreatWarningsAsErrors=true
using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.ML;

// Zwei synthetische Eingaben aus der bestehenden CLI. Nur lokaler Modelltransport.
if (args.Length is < 1 or > 2 || (args.Length == 2 && args[1] is not ("takt" or "takt-pause")))
    throw new ArgumentException("Aufruf: dotnet run ModellTransport.cs -- <Artefaktordner> [takt|takt-pause]");
var takt = args.Length == 2;
var pause = takt && args[1] == "takt-pause";

var vertrag = JsonSerializer.Deserialize<Modellstand>(
    File.ReadAllText(Path.Combine(args[0], "entscheidung.json")))
    ?? throw new InvalidDataException("Modellvertrag fehlt.");
using var datei = File.OpenRead(Path.Combine(args[0], "modell.zip"));
var hash = Convert.ToHexString(SHA256.HashData(datei));
if (vertrag.Schema != 1 || !double.IsFinite(vertrag.Threshold)
    || vertrag.Threshold is < 0 or > 1 || hash != vertrag.Sha256)
    throw new InvalidDataException("Modell und Vertrag passen nicht zusammen.");
datei.Position = 0;
var ml = new MLContext();
using var vorhersage = ml.Model.CreatePredictionEngine<Zeile, Score>(ml.Model.Load(datei, out _));

static Zeile Eingabe(int id) => id == 1
    ? new() { Dateien = 3, ErneuteVersuche = 0, QueueMinuten = 1 }
    : new() { Dateien = 24, ErneuteVersuche = 3, QueueMinuten = 17 };
_ = vorhersage.Predict(Eingabe(1));

var builder = WebApplication.CreateBuilder([]);
builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
builder.Logging.ClearProviders();
await using var app = builder.Build();
var stop = app.Lifetime.ApplicationStopping;
var queue = Channel.CreateBounded<Auftrag>(new BoundedChannelOptions(1)
{
    FullMode = BoundedChannelFullMode.Wait,
    SingleReader = true
});

app.MapPost("/anfrage/{id:int}", async (int id, HttpContext http) =>
{
    if (id < 1 || id > (takt ? 200 : 2))
        return Results.BadRequest();
    var auftrag = new Auftrag(id, Stopwatch.GetTimestamp(), http.RequestAborted);
    if (!queue.Writer.TryWrite(auftrag))
    {
        Protokoll(id, "abgewiesen");
        return Results.Json(new { id, stand = "abgewiesen" }, statusCode: 503);
    }
    var antwort = await auftrag.Ende.Task.WaitAsync(stop);
    return antwort is null ? Results.StatusCode(499) : Results.Ok(antwort);
});

await app.StartAsync();
var worker = Verarbeiten();
Console.WriteLine(app.Services.GetRequiredService<IServer>()
    .Features.Get<IServerAddressesFeature>()!.Addresses.Single());
try { await app.WaitForShutdownAsync(); }
finally
{
    queue.Writer.TryComplete();
    try { await worker; }
    catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
}

void Protokoll(int id, string stand)
{
    if (takt)
        Console.WriteLine(JsonSerializer.Serialize(new { id, stand }));
}

async Task Verarbeiten()
{
    await foreach (var a in queue.Reader.ReadAllAsync(stop))
    {
        var workerStart = Stopwatch.GetTimestamp();
        if (a.Abbruch.IsCancellationRequested)
        {
            Protokoll(a.Id, "vor-worker-bereits-abgebrochen");
            a.Ende.TrySetResult(null);
            continue;
        }
        try
        {
            var pauseStart = Stopwatch.GetTimestamp();
            if (pause && a.Id == 1)
                await Task.Delay(TimeSpan.FromMilliseconds(80), stop);
            var pauseMs = Stopwatch.GetElapsedTime(pauseStart).TotalMilliseconds;
            if (a.Abbruch.IsCancellationRequested)
            {
                Protokoll(a.Id, "vor-predict-abgebrochen");
                a.Ende.TrySetResult(null);
                continue;
            }
            var eingabe = Eingabe((a.Id - 1) % 2 + 1);
            var rechenstart = Stopwatch.GetTimestamp();
            var score = vorhersage.Predict(eingabe).Probability;
            var rechenzeit = Stopwatch.GetElapsedTime(rechenstart).TotalMilliseconds;
            a.Ende.TrySetResult(new Antwort(a.Id, hash, score, vertrag.Threshold,
                score >= vertrag.Threshold, Stopwatch.GetElapsedTime(a.Aufgenommen, rechenstart).TotalMilliseconds,
                rechenzeit, Stopwatch.GetElapsedTime(a.Aufgenommen, workerStart).TotalMilliseconds, pauseMs));
            Protokoll(a.Id, "berechnet");
        }
        catch (Exception fehler)
        {
            Protokoll(a.Id, "fehler");
            a.Ende.TrySetException(fehler);
        }
    }
}

sealed record Auftrag(int Id, long Aufgenommen, CancellationToken Abbruch)
{
    public TaskCompletionSource<Antwort?> Ende { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}

sealed record Antwort(int Id, string ModellSha256, float Wahrscheinlichkeit, double Schwelle,
    bool Pruefhinweis, double BisPredictMs, double PredictMs, double BisWorkerMs, double PauseMs);
