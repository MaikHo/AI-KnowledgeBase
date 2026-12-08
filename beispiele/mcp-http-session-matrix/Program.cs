using System.Net;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using ModelContextProtocol;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

const string modern = "2026-07-28";
const string legacy = "2025-11-25";
using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(30));
var ct = budget.Token;
var cases = new[] {
    (HttpServerSessionMode.Stateless, true, false),
    (HttpServerSessionMode.Stateful, false, true),
    (HttpServerSessionMode.StatefulForInitializeClients, true, true),
};

foreach (var (mode, allowsModern, legacyHasSession) in cases)
{
    var builder = WebApplication.CreateBuilder(Array.Empty<string>());
    builder.Logging.ClearProviders();
    builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
    builder.Services.AddMcpServer(options => options.ProtocolVersion = null)
        .WithHttpTransport(options => options.SessionMode = mode)
        .WithTools<ProbeTools>();

    await using var app = builder.Build();
    app.MapMcp("/mcp");
    await app.StartAsync(ct);
    try
    {
        var address = app.Services.GetRequiredService<IServer>().Features
            .Get<IServerAddressesFeature>()!.Addresses.Single();
        var endpoint = new Uri(new Uri(address), "/mcp");
        using var http = new HttpClient(new HttpClientHandler
        {
            UseProxy = false, AllowAutoRedirect = false,
        });

        await CheckClient("legacy", legacy, legacy, legacyHasSession);
        if (allowsModern)
            await CheckClient("modern", modern, modern, false);
        else
        {
            try
            {
                await using var rejected = await Connect(modern);
                throw new InvalidOperationException("Gepinnter Client hat eine unerwartete Verbindung aufgebaut.");
            }
            catch (McpException ex) when (ex.Message.Contains("does not support the requested protocol version", StringComparison.Ordinal))
            {
                Console.WriteLine($"{mode}: modern -> abgelehnt (Revision nicht unterstuetzt)");
            }
        }
        await CheckClient("auto", null, allowsModern ? modern : legacy, !allowsModern);

        Task<McpClient> Connect(string? revision) => McpClient.CreateAsync(
            new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = endpoint,
                TransportMode = HttpTransportMode.StreamableHttp,
            }, http),
            new McpClientOptions { ProtocolVersion = revision },
            cancellationToken: ct);

        async Task CheckClient(string profile, string? revision, string expectedRevision, bool expectedSession)
        {
            await using var client = await Connect(revision);
            var hasSession = !string.IsNullOrEmpty(client.SessionId);
            if (client.NegotiatedProtocolVersion != expectedRevision || hasSession != expectedSession)
                throw new InvalidOperationException($"Unerwartetes Protokoll oder Session für {mode}/{profile}.");
            var result = await client.CallToolAsync("fixture_read", cancellationToken: ct);
            if (result.IsError == true || result.Content.SingleOrDefault() is not TextContentBlock { Text: "fixture-ok" })
                throw new InvalidOperationException($"Toolvertrag verletzt für {mode}/{profile}.");
            Console.WriteLine($"{mode}: {profile} -> {client.NegotiatedProtocolVersion}, Session={hasSession}, fixture-ok");
        }
    }
    finally
    {
        await app.StopAsync();
    }
}

public sealed class ProbeTools
{
    [McpServerTool(Name = "fixture_read")]
    public static string Read() => "fixture-ok";
}
