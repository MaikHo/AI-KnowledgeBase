using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net;
using System.Text;
using System.Text.Json;
using OpenAI;
using OpenAI.Chat;

string fixturePath = args.Single();
using var cases = JsonDocument.Parse(File.ReadAllText(fixturePath));
var expected = File.ReadAllLines(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(fixturePath))!, "expected-dotnet.txt"));
if (cases.RootElement.GetArrayLength() != expected.Length) throw new Exception("Wrong expected case count");
int caseIndex = 0;
foreach (var fixture in cases.RootElement.EnumerateArray())
{
    string name = fixture.GetProperty("name").GetString()!;
    using var handler = new SseHandler(fixture.GetProperty("body").GetString()!);
    using var http = new HttpClient(handler);
    var client = new ChatClient("fixture-model", new ApiKeyCredential("fixture-not-a-credential"),
        new OpenAIClientOptions
        {
            Endpoint = new Uri("http://127.0.0.1:1/v1"),
            Transport = new HttpClientPipelineTransport(http),
            RetryPolicy = new ClientRetryPolicy(0)
        });
    var text = new StringBuilder();
    List<string> finishes = [];
    string ended = "normal";
    int count = 0;
    try
    {
        await foreach (var update in client.CompleteChatStreamingAsync([new UserChatMessage("fixture")]))
        {
            count++;
            foreach (var part in update.ContentUpdate)
                text.Append(part.Text);
            if (update.FinishReason is { } finish)
                finishes.Add(finish.ToString().ToLowerInvariant());
        }
    }
    catch (Exception ex) { ended = ex.GetType().Name; }
    if (handler.Requests != 1 || !handler.Valid) throw new Exception($"Invalid request for {name}");
    string line = $"{name} updates={count} text={(text.Length == 0 ? "-" : text.ToString())} finish={(finishes.Count == 0 ? "-" : string.Join(",", finishes))} end={ended}";
    if (line != expected[caseIndex++]) throw new Exception($"Unexpected result: {line}");
    Console.WriteLine(line);
}

sealed class SseHandler(string body) : HttpMessageHandler
{
    internal int Requests { get; private set; }
    internal bool Valid { get; private set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
    {
        Requests++;
        using var request = JsonDocument.Parse(await req.Content!.ReadAsStringAsync(ct));
        var root = request.RootElement;
        Valid = req.Method == HttpMethod.Post && req.RequestUri!.Host == "127.0.0.1" &&
            req.RequestUri.AbsolutePath == "/v1/chat/completions" &&
            root.GetProperty("stream").GetBoolean() && root.GetProperty("model").GetString() == "fixture-model" &&
            root.GetProperty("messages")[0].GetProperty("role").GetString() == "user" &&
            root.GetProperty("messages")[0].GetProperty("content").GetString() == "fixture";
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            RequestMessage = req,
            Content = new StringContent(body, Encoding.UTF8, "text/event-stream")
        };
    }
}
