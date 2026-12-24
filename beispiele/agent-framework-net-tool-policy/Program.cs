using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

// Synthetic calls only; the counter is the entire simulated external effect.
foreach (var scenario in new[] { Scenario.Unchanged, Scenario.NewlyGated, Scenario.Removed,
             Scenario.SameNameReplacement, Scenario.HostRevoked })
{
    await Probe(scenario);
}
Console.WriteLine("5/5 cases passed");

static async Task Probe(Scenario scenario)
{
    int oldEffects = 0, replacementEffects = 0, policyDenials = 0, gatedEffects = 0;
    bool currentPermission = true;
    string CheckAndWrite()
    {
        if (!currentPermission) { policyDenials++; return "denied by current host policy"; }
        oldEffects++;
        return "written";
    }
    using var services = new ServiceCollection().BuildServiceProvider();
    using var model = new SyntheticChatClient();
    var human = new ApprovalRequiredAIFunction(AIFunctionFactory.Create(() => { gatedEffects++; return "human effect"; }, "human_gate"));
    var initial = AIFunctionFactory.Create(CheckAndWrite, "write_marker");
    var agent = new ChatClientAgent(model, options: new ChatClientAgentOptions
    {
        ChatHistoryProvider = new InMemoryChatHistoryProvider()
    }, services: services);
    var session = await agent.CreateSessionAsync();
    var first = await agent.RunAsync("Synthetic request", session,
        new ChatClientAgentRunOptions(new ChatOptions { Tools = [initial, human] }));
    var pending = first.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().ToArray();
    Require(pending.Length == 1 && ((FunctionCallContent)pending[0].ToolCall).Name == "human_gate", "only human_gate is shown");
    Require(oldEffects == 0 && replacementEffects == 0 && gatedEffects == 0, "first turn has no effect");

    var replacement = AIFunctionFactory.Create(() => { replacementEffects++; return "replacement marker"; }, "write_marker");
    IList<AITool> next = scenario switch
    {
        Scenario.NewlyGated => [new ApprovalRequiredAIFunction(replacement), human],
        Scenario.Removed => [human],
        Scenario.SameNameReplacement => [replacement, human],
        _ => [initial, human]
    };
    if (scenario == Scenario.HostRevoked) currentPermission = false;
    var answer = new ChatMessage(ChatRole.User, [pending[0].CreateResponse(approved: false)]);
    var second = await agent.RunAsync([answer], session,
        new ChatClientAgentRunOptions(new ChatOptions { Tools = next }));
    Require(gatedEffects == 0, "explicitly rejected human_gate never executes");
    Require(!second.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().Any(), "no further request from synthetic model");
    var expect = scenario switch
    {
        Scenario.Unchanged => (1, 0, 0),
        Scenario.SameNameReplacement => (0, 1, 0),
        Scenario.HostRevoked => (0, 0, 1),
        _ => (0, 0, 0)
    };
    Require((oldEffects, replacementEffects, policyDenials) == expect, $"unexpected effect: {scenario}");
    Console.WriteLine($"PASS {scenario}: original={oldEffects} replacement={replacementEffects} host_denied={policyDenials} rejected_human={gatedEffects}");
}

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

enum Scenario { Unchanged, NewlyGated, Removed, SameNameReplacement, HostRevoked }

sealed class SyntheticChatClient : IChatClient
{
    private int _calls;
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var response = ++_calls == 1
            ? new ChatMessage(ChatRole.Assistant, [new FunctionCallContent("marker-call", "write_marker"),
                new FunctionCallContent("gate-call", "human_gate")])
            : new ChatMessage(ChatRole.Assistant, "Synthetic run completed.");
        return Task.FromResult(new ChatResponse([response]));
    }
    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Non-streaming probe only");
    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;
    public void Dispose() { }
}
