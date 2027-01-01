using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

foreach (bool stream in new[] { false, true })
foreach (string profile in new[] { "serial-stop-first", "serial-stop-last", "parallel-stop", "parallel-host-gate", "parallel-continue" })
{
    using var watchdog = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    bool parallel = profile.StartsWith("parallel", StringComparison.Ordinal);
    bool stop = profile != "parallel-continue";
    bool gated = profile == "parallel-host-gate";
    bool stopLast = profile == "serial-stop-last";
    // These are synthetic counters, not persistent or external effects.
    int stopCalls = 0, writeCalls = 0, effects = 0, denials = 0;
    bool revoked = false;
    var stopObserved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var writeEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    async Task<string> Stop(CancellationToken ct)
    {
        Interlocked.Increment(ref stopCalls);
        // In parallel mode prove both invocations have entered before signaling termination.
        if (parallel) await writeEntered.Task.WaitAsync(ct);
        if (stop)
        {
            // Deliberately separate invocation-loop termination from host permission.
            FunctionInvokingChatClient.CurrentContext!.Terminate = true;
            revoked = true;
        }
        stopObserved.TrySetResult();
        return stop ? "stop requested" : "continue";
    }
    async Task<string> Write(CancellationToken ct)
    {
        Interlocked.Increment(ref writeCalls);
        writeEntered.TrySetResult();
        // Force the side-effect decision AFTER the stop flag in the parallel profiles.
        if (!stopLast) await stopObserved.Task.WaitAsync(ct);
        if (gated && revoked) { Interlocked.Increment(ref denials); return "denied by current host policy"; }
        Interlocked.Increment(ref effects);
        return "synthetic effect";
    }
    using var model = new ScriptedClient(stopLast);
    using var client = new FunctionInvokingChatClient(model) { AllowConcurrentInvocation = parallel };
    var options = new ChatOptions { Tools = [AIFunctionFactory.Create(Stop, "stop"), AIFunctionFactory.Create(Write, "write")] };
    List<AIContent> contents = [];
    if (stream)
    {
        await foreach (var update in client.GetStreamingResponseAsync([new(ChatRole.User, "synthetic")], options, watchdog.Token))
            contents.AddRange(update.Contents);
    }
    else
    {
        var response = await client.GetResponseAsync([new(ChatRole.User, "synthetic")], options, watchdog.Token);
        contents.AddRange(response.Messages.SelectMany(m => m.Contents));
    }
    var calls = contents.OfType<FunctionCallContent>().Select(c => c.CallId).Distinct().Order().ToArray();
    var rawResults = contents.OfType<FunctionResultContent>().ToArray();
    var results = rawResults.Select(c => c.CallId).Order().ToArray();
    var texts = contents.OfType<TextContent>().Select(c => c.Text).ToArray();
    var expected = profile switch
    {
        "serial-stop-first" => (1, 0, 0, 0, 1, 1, false),
        "serial-stop-last" => (1, 1, 1, 0, 1, 2, false),
        "parallel-stop" => (1, 1, 1, 0, 1, 2, false),
        "parallel-host-gate" => (1, 1, 0, 1, 1, 2, false),
        _ => (1, 1, 1, 0, 2, 2, true)
    };
    Require((stopCalls, writeCalls, effects, denials, model.Requests, results.Length, texts.Contains("final")) == expected, profile);
    Require(calls.SequenceEqual(new[] { "stop-id", "write-id" }), "original proposal ids");
    Require(results.SequenceEqual(profile == "serial-stop-first" ? new[] { "stop-id" } : new[] { "stop-id", "write-id" }), "result ids");
    Require(rawResults.All(r => r.Exception is null), "no function error");
    if (writeCalls == 1)
        Require(rawResults.Single(r => r.CallId == "write-id").Result?.ToString() ==
            (gated ? "denied by current host policy" : "synthetic effect"), "actual write outcome");
    Require(model.LastFollowupResultIds.SequenceEqual(stop ? Array.Empty<string>() : new[] { "stop-id", "write-id" }), "follow-up context");
    Console.WriteLine($"{(stream ? "stream" : "batch")} {profile}: requests={model.Requests} calls={string.Join(',', calls)} results={string.Join(',', results)} write={writeCalls} effects={effects} denied={denials} final={texts.Contains("final")}");
}
static void Require(bool ok, string detail) { if (!ok) throw new InvalidOperationException(detail); }

sealed class ScriptedClient(bool stopLast) : IChatClient
{
    public int Requests { get; private set; }
    public string[] LastFollowupResultIds { get; private set; } = [];
    private List<AIContent> Next(IEnumerable<ChatMessage> messages)
    {
        Requests++;
        if (Requests == 1)
        {
            var stop = new FunctionCallContent("stop-id", "stop");
            var write = new FunctionCallContent("write-id", "write");
            return stopLast ? [write, stop] : [stop, write];
        }
        LastFollowupResultIds = messages.SelectMany(m => m.Contents).OfType<FunctionResultContent>().Select(c => c.CallId).Order().ToArray();
        return [new TextContent("final")];
    }
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new ChatResponse([new ChatMessage(ChatRole.Assistant, Next(messages))]));
    }
    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Task.CompletedTask;
        yield return new ChatResponseUpdate { Role = ChatRole.Assistant, Contents = Next(messages), MessageId = $"m-{Requests}" };
    }
    public object? GetService(Type type, object? key = null) => key is null && type.IsInstanceOfType(this) ? this : null;
    public void Dispose() { }
}
