using System.Text;
using System.Text.Json;

var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
var cases = new[] {
    ("BMP", "Grüße", "\"Grüße\"", true),
    ("Pair", "\U0001F680", "\"\\uD83D\\uDE80\"", true),
    ("High", new string((char)0xd800, 1), "\"\\uD800\"", false),
    ("Low", new string((char)0xdc00, 1), "\"\\uDC00\"", false),
    ("Literal replacement", "\uFFFD", "\"\\uFFFD\"", true),
};
int passed = 0;
foreach (var (name, value, raw, expected) in cases)
{
    // Serialization is not validation. Compare exact values after round-trip.
    var serialized = JsonSerializer.Serialize(value, JsonSerializerOptions.Strict);
    var roundTrip = JsonSerializer.Deserialize<string>(serialized, JsonSerializerOptions.Strict);
    bool roundTripEqual = StringComparer.Ordinal.Equals(value, roundTrip);
    bool writingAccepted;
    try { _ = strictUtf8.GetByteCount(value); writingAccepted = true; }
    catch (EncoderFallbackException) { writingAccepted = false; }

    bool rawParse = false, rawRead = false;
    try
    {
        using var document = JsonDocument.Parse(raw, new JsonDocumentOptions { AllowDuplicateProperties = false });
        rawParse = true;
        var decoded = document.RootElement.GetString()!;
        _ = strictUtf8.GetByteCount(decoded);
        rawRead = StringComparer.Ordinal.Equals(value, decoded);
    }
    catch (Exception ex) when (ex is JsonException or InvalidOperationException or EncoderFallbackException) { }
    var pass = rawParse && writingAccepted == expected && rawRead == expected && roundTripEqual == expected;
    Console.WriteLine($"{name}: DOM parse={rawParse}; strict serialize={serialized}; equal={roundTripEqual}; read + text gate={rawRead}; write gate={writingAccepted}");
    if (pass) passed++;
}
Console.WriteLine($"{passed}/{cases.Length}");
return passed == cases.Length ? 0 : 1;
