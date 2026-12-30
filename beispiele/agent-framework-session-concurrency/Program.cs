using System.Collections.Concurrent;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

foreach (string mode in new[] { "shared-unguarded", "separate-sessions", "shared-serialized", "shared-tools-serial" })
    await Probe(mode);

static async Task Probe(string mode)
{
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
    var ct = deadline.Token;
    using var services = new ServiceCollection().BuildServiceProvider();
    using var model = new GateClient();
    using var gate = new SemaphoreSlim(1);
    var history = new InMemoryChatHistoryProvider();
    var agent = new ChatClientAgent(model, options: new ChatClientAgentOptions
    {
        ChatHistoryProvider = history,
        // The default false controls concurrent functions, not concurrent agent runs.
        AllowConcurrentInvocation = mode == "shared-unguarded"
    }, services: services);

    var sessionA = await agent.CreateSessionAsync(ct);
    var sessionB = mode == "separate-sessions" ? await agent.CreateSessionAsync(ct) : sessionA;
    await agent.RunAsync("seed-a", sessionA, cancellationToken: ct);
    if (!ReferenceEquals(sessionA, sessionB))
        await agent.RunAsync("seed-b", sessionB, cancellationToken: ct);

    async Task<AgentResponse> Run(string message, AgentSession session)
    {
        if (mode != "shared-serialized")
            return await agent.RunAsync(message, session, cancellationToken: ct);
        await gate.WaitAsync(ct);
        try { return await agent.RunAsync(message, session, cancellationToken: ct); }
        finally { gate.Release(); }
    }

    var first = Run("a", sessionA);
    await model.EnteredA.Task.WaitAsync(ct);
    var second = Run("b", sessionB);
    bool overlaps;
    if (mode == "shared-serialized")
    {
        // The second call returned an incomplete task waiting for the host's session gate.
        Require(!model.EnteredB.Task.IsCompleted && !second.IsCompleted, "B must wait before entering the model");
        overlaps = false;
        model.ReleaseA.SetResult();
        await first.WaitAsync(ct);
        await second.WaitAsync(ct);
    }
    else
    {
        await model.EnteredB.Task.WaitAsync(ct);
        Require(!first.IsCompleted, "A still waits when B enters");
        await second.WaitAsync(ct);
        overlaps = true;
        model.ReleaseA.SetResult();
        await first.WaitAsync(ct);
    }

    // Only serialize after both tasks are terminal. No database or process restart.
    var restoredA = await agent.DeserializeSessionAsync(await agent.SerializeSessionAsync(sessionA, cancellationToken: ct), cancellationToken: ct);
    await agent.RunAsync("read-a", restoredA, cancellationToken: ct);
    if (!ReferenceEquals(sessionA, sessionB))
    {
        var restoredB = await agent.DeserializeSessionAsync(await agent.SerializeSessionAsync(sessionB, cancellationToken: ct), cancellationToken: ct);
        await agent.RunAsync("read-b", restoredB, cancellationToken: ct);
    }
    var seenA = model.Seen["a"];
    var seenB = model.Seen["b"];
    var readA = model.Seen["read-a"];
    Require(seenA.SequenceEqual(new[] { "seed-a", "ack:seed-a", "a" }), "A expected initial history");
    if (mode == "shared-serialized")
    {
        Require(seenB.SequenceEqual(new[] { "seed-a", "ack:seed-a", "a", "ack:a", "b" }), "B must receive confirmed A history");
        Require(readA.SequenceEqual(new[] { "seed-a", "ack:seed-a", "a", "ack:a", "b", "ack:b", "read-a" }), "serialized order");
    }
    else if (mode == "separate-sessions")
    {
        Require(seenB.SequenceEqual(new[] { "seed-b", "ack:seed-b", "b" }), "B isolated from A");
        Require(readA.SequenceEqual(new[] { "seed-a", "ack:seed-a", "a", "ack:a", "read-a" }), "A restored alone");
        Require(model.Seen["read-b"].SequenceEqual(new[] { "seed-b", "ack:seed-b", "b", "ack:b", "read-b" }), "B restored alone");
    }
    else
    {
        Require(seenB.SequenceEqual(new[] { "seed-a", "ack:seed-a", "b" }), "B starts without A history");
        Require(readA.SequenceEqual(new[] { "seed-a", "ack:seed-a", "b", "ack:b", "a", "ack:a", "read-a" }), "completion order rather than start order");
    }
    Console.WriteLine($"{mode} overlap={overlaps} B=[{string.Join(",", seenB)}] readA=[{string.Join(",", readA)}]");
}

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

sealed class GateClient : IChatClient
{
    public TaskCompletionSource EnteredA { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource EnteredB { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource ReleaseA { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public ConcurrentDictionary<string, string[]> Seen { get; } = new();

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var input = messages.Select(m => m.Text).ToArray();
        string last = input[^1];
        Seen[last] = input;
        if (last == "a")
        {
            EnteredA.SetResult();
            await ReleaseA.Task.WaitAsync(cancellationToken);
        }
        else if (last == "b") EnteredB.SetResult();
        return new ChatResponse([new ChatMessage(ChatRole.Assistant, "ack:" + last)]);
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("Non-streaming fixture");
    public object? GetService(Type serviceType, object? serviceKey = null)
        => serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;
    public void Dispose() { }
}
