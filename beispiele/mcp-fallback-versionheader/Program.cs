using System.Net;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;

const string legacy = "2025-11-25";
const string modern = "2026-07-28";
var old = args.Single() == "old";
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
foreach (var (profile, revision, strict) in new (string, string?, bool)[]
{
    ("auto_strict", null, true),
    ("auto_permissive", null, false),
    ("pinned_legacy", legacy, true)
})
{
    using var handler = new Fixture(strict);
    using var http = new HttpClient(handler);
    string result;
    try
    {
        await using var client = await McpClient.CreateAsync(
            new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = new Uri("http://fixture.invalid/mcp"),
                TransportMode = HttpTransportMode.StreamableHttp
            }, http),
            new McpClientOptions { ProtocolVersion = revision },
            cancellationToken: deadline.Token);
        result = client.NegotiatedProtocolVersion ?? "none";
    }
    catch (ModelContextProtocol.McpProtocolException) when (handler.Rejected && !deadline.IsCancellationRequested)
    {
        // Only a recorded fixture rejection is accepted as the old negative result.
        result = "rejected";
    }

    var expectedHeader = old && revision is null ? modern : null;
    var expectedResult = old && revision is null && strict ? "rejected" : legacy;
    if (handler.DiscoverCount != (revision is null ? 1 : 0) || handler.InitializeCount != 1
        || handler.InitializeBody != legacy || handler.InitializeHeader != expectedHeader
        || result != expectedResult || handler.Rejected != (expectedResult == "rejected"))
        throw new InvalidOperationException($"Unexpected trace: {profile}: {handler.DiscoverCount}, {handler.InitializeCount}, {handler.InitializeHeader}, {handler.InitializeBody}, {result}");
    Console.WriteLine($"{profile}: discover={handler.DiscoverCount}; initialize={handler.InitializeCount}; header={handler.InitializeHeader ?? "<absent>"}; body={handler.InitializeBody}; result={result}");
}

// This handler intercepts all HTTP calls in memory. No sockets or external server.
sealed class Fixture(bool strict) : HttpMessageHandler
{
    public int DiscoverCount { get; private set; }
    public int InitializeCount { get; private set; }
    public string? InitializeBody { get; private set; }
    public string? InitializeHeader { get; private set; }
    public bool Rejected { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (request.Method != HttpMethod.Post)
            return new HttpResponseMessage(HttpStatusCode.MethodNotAllowed);
        using var doc = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
        var root = doc.RootElement;
        if (!root.TryGetProperty("id", out var id))
            return new HttpResponseMessage(HttpStatusCode.Accepted);
        var identifier = id.GetRawText();
        var method = root.GetProperty("method").GetString();
        if (method == "server/discover")
        {
            DiscoverCount++;
            return Json(HttpStatusCode.OK, identifier, new { supportedVersions = new[] { "2025-11-25" }, capabilities = new { } });
        }
        if (method != "initialize")
            throw new InvalidOperationException($"Unexpected RPC: {method}");
        InitializeCount++;
        InitializeBody = root.GetProperty("params").GetProperty("protocolVersion").GetString();
        InitializeHeader = request.Headers.TryGetValues("MCP-Protocol-Version", out var values) ? values.Single() : null;
        if (strict && InitializeHeader is not null && InitializeHeader != InitializeBody)
        {
            Rejected = true;
            return new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("{\"jsonrpc\":\"2.0\",\"id\":" + identifier + ",\"error\":{\"code\":-32600,\"message\":\"fixture version mismatch\"}}", Encoding.UTF8, "application/json")
            };
        }
        return Json(HttpStatusCode.OK, identifier, new { protocolVersion = InitializeBody, capabilities = new { }, serverInfo = new { name = "fixture", version = "1" } });
    }

    static HttpResponseMessage Json(HttpStatusCode status, string id, object result) => new(status)
    {
        Content = new StringContent("{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"result\":" + JsonSerializer.Serialize(result) + "}", Encoding.UTF8, "application/json")
    };
}
