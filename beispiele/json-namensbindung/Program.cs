using System.Text.Json;
using System.Text.Json.Serialization;

var strict = new JsonSerializerOptions(JsonSerializerOptions.Strict);
var strictCaseInsensitive = new JsonSerializerOptions(strict) { PropertyNameCaseInsensitive = true };
var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
var strictWeb = new JsonSerializerOptions(web)
{
    AllowDuplicateProperties = false,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
};
var cases = new (string Name, string Raw, string Dom, string Strict, string CaseInsensitive, string Web, string StrictWeb)[] {
    ("exact", """{"Model":"wanted"}""", "ok", "wanted", "wanted", "wanted", "wanted"),
    ("camel", """{"model":"wanted"}""", "ok", "reject", "wanted", "wanted", "wanted"),
    ("alias-forward", """{"Model":"other","model":"wanted"}""", "ok", "reject", "reject", "wanted", "reject"),
    ("alias-reverse", """{"model":"other","Model":"wanted"}""", "ok", "reject", "reject", "wanted", "reject"),
    ("escaped-exact", """{"Model":"other","M\u006fdel":"wanted"}""", "reject", "reject", "reject", "wanted", "reject"),
    ("unknown", """{"Model":"wanted","extra":1}""", "ok", "reject", "reject", "wanted", "reject"),
};
foreach (var test in cases)
{
    string Read(JsonSerializerOptions options)
    {
        try { return JsonSerializer.Deserialize<Payload>(test.Raw, options)?.Model ?? "null"; }
        catch (JsonException) { return "reject"; }
    }
    string dom;
    try
    {
        using var document = JsonDocument.Parse(test.Raw, new JsonDocumentOptions { AllowDuplicateProperties = false });
        dom = "ok";
    }
    catch (JsonException) { dom = "reject"; }
    var actual = new[] { dom, Read(strict), Read(strictCaseInsensitive), Read(web), Read(strictWeb) };
    var expected = new[] { test.Dom, test.Strict, test.CaseInsensitive, test.Web, test.StrictWeb };
    if (!actual.SequenceEqual(expected)) throw new InvalidOperationException(test.Name + ": " + string.Join(", ", actual));
    Console.WriteLine(test.Name + ": " + string.Join(" | ", actual));
}
Console.WriteLine($"{cases.Length}/{cases.Length} Sollfälle.");
public sealed record Payload(string Model);
