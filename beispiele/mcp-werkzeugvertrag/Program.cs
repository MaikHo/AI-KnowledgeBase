using System.Text;
using System.Text.Json;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

var tools = new McpServerPrimitiveCollection<McpServerTool>();
var schemaOnly = McpServerTool.Create((string query, int limit) =>
    limit is < 1 or > 50 ? "{\"error\":\"Ungültiges Limit\"}" : "fixture-ok",
    new() { Name = "schema_only" });
var guarded = new CheckedTool(McpServerTool.Create((string query, int limit) => "fixture-ok",
    new() { Name = "host_checked" }));

// Dieselbe publizierte Form; bewusst kein externer Schema-Validator im Testclient.
using var schema = JsonDocument.Parse("""
    {"type":"object","properties":{"query":{"type":"string","maxLength":128},
     "limit":{"type":"integer","minimum":1,"maximum":50}},
     "required":["query","limit"],"additionalProperties":false}
    """);
schemaOnly.ProtocolTool.InputSchema = schema.RootElement.Clone();
guarded.ProtocolTool.InputSchema = schema.RootElement.Clone();
tools.Add(schemaOnly);
tools.Add(guarded);

var options = new McpServerOptions { ToolCollection = tools, ProtocolVersion = "2026-07-28" };
await using var server = McpServer.Create(new StdioServerTransport(options), options);
using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(15));
await server.RunAsync(budget.Token);

sealed class CheckedTool(McpServerTool inner) : DelegatingMcpServerTool(inner)
{
    public override ValueTask<CallToolResult> InvokeAsync(RequestContext<CallToolRequestParams> request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var args = request.Params?.Arguments;
        if (args is null || args.Count != 2 || !args.TryGetValue("query", out var query)
            || query.ValueKind != JsonValueKind.String || query.GetString()!.EnumerateRunes().Count() > 128
            || !args.TryGetValue("limit", out var limit) || limit.ValueKind != JsonValueKind.Number
            || !limit.TryGetInt32(out int n) || n is < 1 or > 50)
            return ValueTask.FromResult(new CallToolResult
            {
                IsError = true,
                Content = [new TextContentBlock { Text = "Erwartet: query (Text) und limit (1–50)." }]
            });

        return base.InvokeAsync(request, cancellationToken);
    }
}
