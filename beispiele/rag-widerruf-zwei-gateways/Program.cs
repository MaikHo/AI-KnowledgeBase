using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using System.Globalization;
using System.Net;

if (args.Length != 1 || !int.TryParse(args[0], out var policyPort) || policyPort is < 1 or > 65535)
    throw new ArgumentException("Expected loopback policy port.");

using var policy = new HttpClient(new SocketsHttpHandler { UseProxy = false })
{
    BaseAddress = new Uri($"http://127.0.0.1:{policyPort}/"),
    Timeout = TimeSpan.FromSeconds(8)
};

async Task<int> Current(CancellationToken token) =>
    int.Parse(await policy.GetStringAsync("generation", token), CultureInfo.InvariantCulture);

var remembered = await Current(CancellationToken.None);
var builder = WebApplication.CreateBuilder(Array.Empty<string>());
builder.Logging.ClearProviders();
builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
await using var app = builder.Build();
app.MapGet("/frame", async (int rev, string mode, HttpContext ctx) =>
{
    var visible = mode == "cache" ? remembered : await Current(ctx.RequestAborted);
    return Results.Text(visible == rev ? "data: SYNTHETIC\n\n" : "data: REVOKED\n\n");
});
await app.StartAsync();
var address = app.Services.GetRequiredService<IServer>()
    .Features.Get<IServerAddressesFeature>()!.Addresses.Single();
Console.WriteLine(new Uri(address).Port);
await app.WaitForShutdownAsync();
