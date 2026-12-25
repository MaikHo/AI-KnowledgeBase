using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

var cases = new (string Name, string Json, bool Unique)[]
{
    ("eindeutig", """{"model":"wanted","nested":{"model":"other"}}""", true),
    ("doppelt", """{"model":"other","model":"wanted"}""", false),
    ("escape-alias", """{"model":"other","m\u006fdel":"wanted"}""", false),
    ("verschachtelt", """{"model":"wanted","nested":{"id":"a","id":"b"}}""", false),
    ("array-objekt", """{"model":"wanted","items":[{"id":"a","id":"b"}]}""", false),
    ("getrennte-objekte", """{"model":"wanted","items":[{"id":"a"},{"id":"b"}]}""", true),
    ("case-sensitive", """{"model":"wanted","Model":"other"}""", true),
    ("eindeutige-erweiterung", """{"model":"wanted","extension":{"x":1}}""", true)
};

var strictConverter = new JsonSerializerOptions(JsonSerializerOptions.Strict);
strictConverter.Converters.Add(new ProposalConverter());
var passed = 0;
foreach (var test in cases)
{
    byte[] bytes = Encoding.UTF8.GetBytes(test.Json);
    if (bytes.Length > 1024) throw new InvalidOperationException("Fixture überschreitet das Bytebudget.");
    var document = Accepted(() =>
    {
        using var parsed = JsonDocument.Parse(bytes,
            new JsonDocumentOptions { AllowDuplicateProperties = false });
        return parsed.RootElement.GetProperty("model").GetString();
    });
    var element = Accepted(() => JsonSerializer.Deserialize<JsonElement>(bytes, JsonSerializerOptions.Strict)
        .GetProperty("model").GetString());
    var converter = Accepted(() => JsonSerializer.Deserialize<Proposal>(bytes, strictConverter)?.Model);
    var parseValue = Accepted(() =>
    {
        var reader = new Utf8JsonReader(bytes);
        using var parsed = JsonDocument.ParseValue(ref reader);
        return parsed.RootElement.GetProperty("model").GetString();
    });
    Console.WriteLine($"{test.Name}: Parse={document}, StrictElement={element}, StrictConverter={converter}, ParseValue={parseValue}");
    string expected = test.Unique ? "wanted" : "abgelehnt";
    if (document != expected || element != expected || converter != "wanted" || parseValue != "wanted")
        throw new InvalidOperationException($"Unerwartetes Ergebnis: {test.Name}");
    passed++;
}
Console.WriteLine($"{passed}/{cases.Length} Sollfälle erfüllt.");

static string Accepted(Func<string?> read)
{
    try { return read() ?? "null"; }
    catch (JsonException) { return "abgelehnt"; }
}

sealed record Proposal(string Model);
sealed class ProposalConverter : JsonConverter<Proposal>
{
    public override Proposal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // Absichtlich der permissive Vergleichspfad: Die äußeren Options werden nicht an ParseValue übergeben.
        using var document = JsonDocument.ParseValue(ref reader);
        return new Proposal(document.RootElement.GetProperty("model").GetString()!);
    }

    public override void Write(Utf8JsonWriter writer, Proposal value, JsonSerializerOptions options) =>
        throw new NotSupportedException();
}
