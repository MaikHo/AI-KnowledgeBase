using System.Net;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

const string Marker = "synthetic-remembered-detail";
var acl = new DemoGrant();
var atDraft = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
var finalize = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));

var builder = WebApplication.CreateSlimBuilder(args);
builder.Logging.ClearProviders();
builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
await using var app = builder.Build();

// Fixed fixture routes, not an authentication scheme or production gateway.
// The private draft is represented by Marker; no model, database or external calls.
app.MapGet("/draft/{who}", async (string who, HttpContext http) =>
{
    int lease = acl.Current;
    if (who == "alice")
    {
        atDraft.SetResult();
        await finalize.Task.WaitAsync(http.RequestAborted);
    }
    if (who != "bob" && (who != "alice" || (lease & 1) == 0 || acl.Current != lease))
    {
        http.Response.StatusCode = 403;
        return;
    }
    await http.Response.WriteAsync(Marker, http.RequestAborted);
});

app.MapGet("/events", async (HttpContext http) =>
{
    http.Response.ContentType = "text/event-stream";
    if (http.Request.Headers["Last-Event-ID"] == "1" && acl.Current != 1)
    {
        await http.Response.WriteAsync("event: stopped\ndata: permission-changed\n\n",
            http.RequestAborted);
        return;
    }
    if (acl.Current != 1)
    {
        http.Response.StatusCode = 403;
        return;
    }
    await http.Response.WriteAsync($"id: 1\ndata: {Marker}\n\n", http.RequestAborted);
});

await app.StartAsync(deadline.Token);
try
{
    var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
    using var client = new HttpClient(new SocketsHttpHandler { UseProxy = false }) { BaseAddress = new Uri(addr) };
    async Task Check(Task<HttpResponseMessage> pending, HttpStatusCode expected, string body, string label)
    {
        using var response = await pending;
        if (response.StatusCode != expected || await response.Content.ReadAsStringAsync(deadline.Token) != body)
            throw new InvalidOperationException(label);
        Console.WriteLine($"PASS {label}");
    }

    await Check(client.GetAsync("/events", deadline.Token), HttpStatusCode.OK, $"id: 1\ndata: {Marker}\n\n", "SSE initial control received marker");
    var pending = client.GetAsync("/draft/alice", deadline.Token);
    await atDraft.Task.WaitAsync(deadline.Token);
    acl.Revoke();
    finalize.SetResult();
    await Check(pending, HttpStatusCode.Forbidden, "", "revoked draft not returned");
    await Check(client.GetAsync("/draft/bob", deadline.Token), HttpStatusCode.OK, Marker, "second identity still receives marker");
    acl.GrantAgain();
    using var replay = new HttpRequestMessage(HttpMethod.Get, "/events");
    replay.Headers.Add("Last-Event-ID", "1");
    await Check(client.SendAsync(replay, deadline.Token), HttpStatusCode.OK,
        "event: stopped\ndata: permission-changed\n\n", "old SSE cursor not reusable after regrant");
}
finally
{
    await app.StopAsync();
}

sealed class DemoGrant
{
    private int _generation = 1;
    public int Current => Volatile.Read(ref _generation);
    public void Revoke() => Interlocked.Increment(ref _generation);
    public void GrantAgain() => Interlocked.Increment(ref _generation);
}
