using System.Runtime.CompilerServices;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

#pragma warning disable MAAI001 // The pinned SDK marks partial persistence experimental.
foreach (var (name, enabled, runOverride, stop) in new (string, bool, bool?, string)[]
{
    ("default-cancel", false, null, "cancel"),
    ("enabled-cancel", true, null, "cancel"),
    ("override-off", true, false, "cancel"),
    ("override-on", false, true, "cancel"),
    ("enabled-break", true, null, "break"),
    ("enabled-complete", true, null, "complete")
})
{
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
    using var cancel = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
    using var services = new ServiceCollection().BuildServiceProvider();
    using var fake = new ProbeClient();
    var agent = new ChatClientAgent(fake, options: new ChatClientAgentOptions
    {
        ChatHistoryProvider = new InMemoryChatHistoryProvider(),
        PersistPartialMessagesOnCancellation = enabled
    }, services: services);
    var session = await agent.CreateSessionAsync(deadline.Token);
    await agent.RunAsync("seed", session, cancellationToken: deadline.Token);
    var options = new ChatClientAgentRunOptions { PersistPartialMessagesOnCancellation = runOverride };
    int updates = 0;
    bool canceled = false;
    try
    {
        await foreach (var update in agent.RunStreamingAsync("draft", session, options, cancellationToken: cancel.Token))
        {
            if (update.Text.Contains("partial", StringComparison.Ordinal))
            {
                updates++;
                if (stop == "cancel") cancel.Cancel();
                if (stop == "break") break;
            }
        }
    }
    catch (OperationCanceledException) when (cancel.IsCancellationRequested && !deadline.IsCancellationRequested)
    {
        canceled = true;
    }
    Require(updates == 1, "Consumer observed the partial text once");
    Require(canceled == (stop == "cancel"), "Cancellation outcome");
    Require(fake.Disposed, "Inner iterator was disposed");
    var restored = await agent.DeserializeSessionAsync(await agent.SerializeSessionAsync(session, cancellationToken: deadline.Token), cancellationToken: deadline.Token);
    await agent.RunAsync("read", restored, cancellationToken: deadline.Token);
    bool partialStored = stop == "cancel" && (runOverride ?? enabled);
    bool completed = stop == "complete";
    var expected = partialStored ? new[] { "seed", "ack:seed", "draft", "partial", "read" }
        : completed ? new[] { "seed", "ack:seed", "draft", "partial-final", "read" }
        : new[] { "seed", "ack:seed", "read" };
    Require(fake.ReadMessages.Select(m => m.Text).SequenceEqual(expected), "Exact history: " + string.Join("|", fake.ReadMessages.Select(m => m.Text)));
    var markedMessages = fake.ReadMessages.Where(m => m.AdditionalProperties?.TryGetValue(ChatClientAgent.PartialResponseMessageMarkerKey, out var value) == true && (value is true || value is System.Text.Json.JsonElement { ValueKind: System.Text.Json.JsonValueKind.True })).ToArray();
    int marked = markedMessages.Length;
    string markerType = marked == 1 ? markedMessages[0].AdditionalProperties![ChatClientAgent.PartialResponseMessageMarkerKey]!.GetType().Name : "-";
    Console.WriteLine($"{name}: updates={updates} canceled={canceled} disposed={fake.Disposed} marked={marked} markerType={markerType} history=[{string.Join("|", fake.ReadMessages.Select(m => m.Text))}]");
    Require(marked == (partialStored ? 1 : 0), "Exact partial marker");
}

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

sealed class ProbeClient : IChatClient
{
    public ChatMessage[] ReadMessages { get; private set; } = [];
    public bool Disposed { get; private set; }
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var input = messages.ToArray();
        if (input[^1].Text == "read") ReadMessages = input;
        return Task.FromResult(new ChatResponse([new ChatMessage(ChatRole.Assistant, "ack:" + input[^1].Text)]));
    }
    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        try
        {
            yield return new ChatResponseUpdate(ChatRole.Assistant, "partial") { MessageId = "m" };
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return new ChatResponseUpdate(ChatRole.Assistant, "-final") { MessageId = "m" };
        }
        finally { Disposed = true; }
    }
    public object? GetService(Type serviceType, object? serviceKey = null)
        => serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;
    public void Dispose() { }
}
