using System.Runtime.CompilerServices;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

foreach (var profile in new[] { "native-stream", "batch-only", "both", "shared", "stream-only-batch" })
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
    var ct = timeout.Token;
    using var services = new ServiceCollection().BuildServiceProvider();
    using var model = new GateClient();
    var inner = new ChatClientAgent(model, services: services);
    var builder = new AIAgentBuilder(inner);
    int batchMiddleware = 0, streamMiddleware = 0, sharedMiddleware = 0;
    async Task<AgentResponse> Batch(IEnumerable<ChatMessage> m, AgentSession? s, AgentRunOptions? o, AIAgent next, CancellationToken c)
    {
        batchMiddleware++;
        return await next.RunAsync(m, s, o, c);
    }
    async IAsyncEnumerable<AgentResponseUpdate> Stream(IEnumerable<ChatMessage> m, AgentSession? s, AgentRunOptions? o, AIAgent next,
        [EnumeratorCancellation] CancellationToken c)
    {
        streamMiddleware++;
        await foreach (var update in next.RunStreamingAsync(m, s, o, c))
            yield return update;
    }
    switch (profile)
    {
        case "batch-only": builder.Use(Batch, null); break;
        case "both": builder.Use(Batch, Stream); break;
        case "shared":
            builder.Use(async (m, s, o, next, c) =>
            {
                sharedMiddleware++;
                await next(m, s, o, c);
            });
            break;
        case "stream-only-batch": builder.Use(null, Stream); break;
    }
    var agent = builder.Build(services);
    var session = await agent.CreateSessionAsync(ct);
    bool early = false;
    string result;
    if (profile == "stream-only-batch")
    {
        var pending = agent.RunAsync("synthetic", session, cancellationToken: ct);
        await model.Entered.Task.WaitAsync(ct);
        Require(model.StreamCalls == 1 && model.BatchCalls == 0 && !pending.IsCompleted, "stream-only batch waits for full stream");
        model.Release.TrySetResult();
        result = (await pending.WaitAsync(ct)).Text;
    }
    else
    {
        await using var updates = agent.RunStreamingAsync("synthetic", session, cancellationToken: ct).GetAsyncEnumerator(ct);
        var first = updates.MoveNextAsync().AsTask();
        await model.Entered.Task.WaitAsync(ct);
        string prefix = "";
        if (profile == "batch-only")
        {
            Require(model.BatchCalls == 1 && model.StreamCalls == 0 && !first.IsCompleted, "batch-only stream waits for batch gate");
            model.Release.TrySetResult();
        }
        else
        {
            Require(model.StreamCalls == 1 && model.BatchCalls == 0, "inner client streams");
            Require(await first.WaitAsync(ct), "first update exists before release");
            prefix = updates.Current.Text;
            // Do not assume a framework metadata-only update is text. Advance until actual text arrives.
            while (prefix.Length == 0)
            {
                Require(await updates.MoveNextAsync().AsTask().WaitAsync(ct), "text update before release");
                prefix = updates.Current.Text;
            }
            Require(prefix == "first" && !model.Release.Task.IsCompleted, "actual first text before gate opens");
            early = true;
            model.Release.TrySetResult();
        }
        if (!early)
        {
            Require(await first.WaitAsync(ct), "batch-converted update exists after release");
            prefix = updates.Current.Text;
        }
        while (await updates.MoveNextAsync().AsTask().WaitAsync(ct))
            prefix += updates.Current.Text;
        result = prefix;
    }

    Require(result == "first-final", "same complete text");
    var expected = profile switch
    {
        "batch-only" => (1, 0, 0, 1, 0, false),
        "both" => (0, 1, 0, 0, 1, true),
        "shared" => (0, 0, 1, 0, 1, true),
        "stream-only-batch" => (0, 1, 0, 0, 1, false),
        _ => (0, 0, 0, 0, 1, true)
    };
    Require((batchMiddleware, streamMiddleware, sharedMiddleware, model.BatchCalls, model.StreamCalls, early) == expected, "profile path");
    Console.WriteLine($"{profile}: middleware_batch={batchMiddleware} middleware_stream={streamMiddleware} middleware_shared={sharedMiddleware} client_batch={model.BatchCalls} client_stream={model.StreamCalls} first_text_before_release={early} text={result}");
}
static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

sealed class GateClient : IChatClient
{
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int BatchCalls { get; private set; }
    public int StreamCalls { get; private set; }

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        BatchCalls++;
        Entered.TrySetResult();
        await Release.Task.WaitAsync(cancellationToken);
        return new ChatResponse([new ChatMessage(ChatRole.Assistant, "first-final")]);
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        StreamCalls++;
        Entered.TrySetResult();
        yield return new ChatResponseUpdate(ChatRole.Assistant, "first") { MessageId = "m" };
        await Release.Task.WaitAsync(cancellationToken);
        yield return new ChatResponseUpdate(ChatRole.Assistant, "-final") { MessageId = "m" };
    }
    public object? GetService(Type type, object? key = null)
        => key is null && type.IsInstanceOfType(this) ? this : null;
    public void Dispose() => Release.TrySetResult();
}
