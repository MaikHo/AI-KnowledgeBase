using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;

var p = Assembly.Load("DiscordWerkbank").GetType("Program")!;
var methods = p.GetMethods(BindingFlags.NonPublic | BindingFlags.Static);
var ask = methods.Single(x => x.Name.Contains("g__AskAsync"));
var render = methods.Single(x => x.Name.Contains("g__ForDiscord"));
const string fakeModel = "synthetic-fixed";
const string input = "fiktive Eingabe";
var passed = 0;
await Test(HttpStatusCode.OK, """{"done":true,"message":{"content":"Skizze"}}""", "Skizze", null);
await Test(HttpStatusCode.ServiceUnavailable, "down", null, typeof(HttpRequestException));
await Test(HttpStatusCode.OK, "{", null, typeof(JsonException));
await Test(HttpStatusCode.OK, """{"done":false,"message":{"content":"unfertig"}}""", null, typeof(InvalidDataException));
await Test(HttpStatusCode.OK, """{"done":true,"message":{"content":"  "}}""", null, typeof(InvalidDataException));
await Test(HttpStatusCode.OK, """{"message":{"content":"kein Terminalstatus"}}""", null, typeof(InvalidDataException));
await Test(HttpStatusCode.OK, """{"done":true,"message":{"content":"__LONG__"}}""".Replace("__LONG__",new string('x', 70_000)), null, typeof(HttpRequestException));
var original = new string('x',1798)+"🧰"+new string('x',10);
var output=(string)render.Invoke(null,[original])!;
if (output.Length != 1799 || output[^1] != '…' || output.Any(char.IsSurrogate))
    throw new Exception("Trennung eines Emoji-Surrogatpaars");
passed++;
Console.WriteLine($"{passed}/8 synthetische Prüfungen bestanden.");

async Task Test(HttpStatusCode status, string body, string expected, Type error) {
    var handler=new Stub(status,body);
    using var client=new HttpClient(handler){BaseAddress=new Uri("http://127.0.0.1:11434"), MaxResponseContentBufferSize=64*1024};
    try {
        var actual=await (Task<string>)ask.Invoke(null,[client,fakeModel,input])!;
        if (error is not null || actual!=expected) throw new Exception("Falsches Ergebnis");
    } catch (Exception ex) when (error?.IsAssignableFrom(ex.GetType())==true) {}
    if(handler.Calls!=1) throw new Exception("Ein einziger Modellaufruf erwartet");
    passed++;
}
sealed class Stub(HttpStatusCode status,string body):HttpMessageHandler {
    public int Calls {get; private set;}
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct){
        Calls++;
        if (req.Method != HttpMethod.Post || req.RequestUri!.AbsolutePath!="/api/chat") throw new Exception("Falscher HTTP-Vertrag");
        using var request=JsonDocument.Parse(await req.Content!.ReadAsStringAsync(ct));
        var json=request.RootElement;
        if(json.GetProperty("model").GetString()!="synthetic-fixed"||json.GetProperty("stream").GetBoolean()
            ||json.GetProperty("options").GetProperty("num_ctx").GetInt32()!=4096
            ||json.GetProperty("options").GetProperty("num_predict").GetInt32()!=240
            ||json.GetProperty("messages")[1].GetProperty("content").GetString()!="fiktive Eingabe"
            ||json.TryGetProperty("tools",out _)) throw new Exception("Falsche Nutzlast");
        return new HttpResponseMessage(status){Content=new StringContent(body,Encoding.UTF8,"application/json")};
    }
}
