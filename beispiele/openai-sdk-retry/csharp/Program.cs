using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net;
using System.Text;
using System.Text.Json;
using OpenAI;
using OpenAI.Chat;

var cases = new (string Name, int Status, string? Override, bool Disabled, bool Permanent)[]
{
    ("503-then-ok", 503, null, false, false),
    ("409-then-ok", 409, null, false, false),
    ("429-veto", 429, "false", false, false),
    ("400-override", 400, "true", false, false),
    ("503-disabled", 503, null, true, false),
    ("503-exhausted", 503, null, false, true),
};
var expected = new (int Requests, int Status)[] { (2, 200), (1, 409), (2, 200), (1, 400), (1, 503), (4, 503) };
for (int i = 0; i < cases.Length; i++)
{
    var test = cases[i];
    using var handler = new FixtureHandler(test.Status, test.Override, test.Permanent);
    using var http = new HttpClient(handler);
    var options = new OpenAIClientOptions
    {
        Endpoint = new Uri("http://127.0.0.1:1/v1"),
        Transport = new HttpClientPipelineTransport(http)
    };
    if (test.Disabled)
        options.RetryPolicy = new ClientRetryPolicy(0);
    var chat = new ChatClient("fixture-model", new ApiKeyCredential("fixture-not-a-credential"), options);
    int status;
    try
    {
        ChatCompletion reply = await chat.CompleteChatAsync(new UserChatMessage("fixture"));
        if (reply.Content[0].Text != "fixture result") throw new Exception("Wrong response");
        status = 200;
    }
    catch (ClientResultException ex) { status = ex.Status; }
    if (handler.Bodies.Distinct().Count() != 1) throw new Exception("Changed request body");
    if ((handler.Bodies.Count, status) != expected[i] || handler.KeyPresent)
        throw new Exception($"Unexpected retry behavior: {test.Name}");
    Console.WriteLine($"{test.Name} {handler.Bodies.Count} {status} key={(handler.KeyPresent ? "present" : "absent")}");
}

sealed class FixtureHandler(int errorStatus, string? retryOverride, bool permanent) : HttpMessageHandler
{
    internal List<string> Bodies { get; } = [];
    internal bool KeyPresent { get; private set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
    {
        var body = await req.Content!.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        if (req.Method != HttpMethod.Post || req.RequestUri!.Host != "127.0.0.1" ||
            req.RequestUri.AbsolutePath != "/v1/chat/completions" ||
            root.GetProperty("model").GetString() != "fixture-model" ||
            root.GetProperty("messages")[0].GetProperty("role").GetString() != "user" ||
            root.GetProperty("messages")[0].GetProperty("content").GetString() != "fixture")
            throw new Exception("Wrong request");
        Bodies.Add(body);
        KeyPresent |= req.Headers.Contains("Idempotency-Key");
        bool error = Bodies.Count == 1 || permanent;
        var response = new HttpResponseMessage((HttpStatusCode)(error ? errorStatus : 200))
        {
            RequestMessage = req,
            Content = new StringContent(error
                ? """{"error":{"message":"synthetic error","type":"fixture"}}"""
                : """{"id":"chatcmpl-fixture","object":"chat.completion","created":1,"model":"fixture-model","choices":[{"index":0,"finish_reason":"stop","message":{"role":"assistant","content":"fixture result"}}]}""",
                Encoding.UTF8, "application/json")
        };
        if (error)
        {
            response.Headers.TryAddWithoutValidation("retry-after-ms", "1");
            if (retryOverride is not null)
                response.Headers.TryAddWithoutValidation("x-should-retry", retryOverride);
        }
        return response;
    }
}
