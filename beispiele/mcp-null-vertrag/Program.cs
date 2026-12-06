using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Client;
using ModelContextProtocol.Server;

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(15));
if (args is ["server"])
{
    var primitives = new McpServerPrimitiveCollection<McpServerTool>();
    primitives.Add(McpServerTool.Create(() => new Receipt("probe-1", null),
        new() { Name = "required_null", UseStructuredContent = true }));
    primitives.Add(McpServerTool.Create(() => new Receipt("probe-2", "ok"),
        new() { Name = "non_null", UseStructuredContent = true }));
    primitives.Add(McpServerTool.Create(() => new Receipt("probe-3", null), new()
    {
        Name = "custom_omission", UseStructuredContent = true,
        SerializerOptions = new(ModelContextProtocol.McpJsonUtilities.DefaultOptions)
        { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull }
    }));
    var options = new McpServerOptions { ToolCollection = primitives };
    await using var server = McpServer.Create(new StdioServerTransport(options), options);
    await server.RunAsync(budget.Token);
    return;
}

Require(args is ["omits"] or ["writes"], "Use omits for SDK 2.4.0, writes for SDK 2.4.1.");
var transport = new StdioClientTransport(new()
{
    Command = Environment.ProcessPath!,
    Arguments = [typeof(Receipt).Assembly.Location, "server"],
});
await using var client = await McpClient.CreateAsync(transport,
    new() { ProtocolVersion = "2026-07-28" }, cancellationToken: budget.Token);
var advertised = await client.ListToolsAsync(cancellationToken: budget.Token);
Require(advertised.Count == 3, "Expected exactly three read-only fixtures.");
foreach (var name in new[] { "required_null", "non_null", "custom_omission" })
{
    var tool = advertised.Single(t => t.Name == name);
    var schema = tool.ProtocolTool.OutputSchema!.Value;
    var required = schema.GetProperty("required").EnumerateArray().Select(e => e.GetString()).ToArray();
    Require(required.Contains("note"), $"Missing note in outputSchema.required: {name}");
    var noteTypes = schema.GetProperty("properties").GetProperty("note").GetProperty("type")
        .EnumerateArray().Select(e => e.GetString()).ToHashSet();
    Require(noteTypes.SetEquals(new[] { "string", "null" }), $"Unexpected note type: {name}");
    var result = await client.CallToolAsync(name, cancellationToken: budget.Token);
    Require(result.IsError != true && result.StructuredContent.HasValue, $"Tool failure: {name}");
    var json = result.StructuredContent!.Value;
    bool present = json.TryGetProperty("note", out var note);
    if (name == "non_null")
        Require(present && note.GetString() == "ok", "Non-null control failed.");
    else if (name == "required_null" && args[0] == "writes")
        Require(present && note.ValueKind == JsonValueKind.Null, "Required null was not written.");
    else
        Require(!present, $"Expected missing property: {name}");
    Console.WriteLine(JsonSerializer.Serialize(new { tool = name, required, payload = json }));
}

public sealed record Receipt(string Id, string? Note);
