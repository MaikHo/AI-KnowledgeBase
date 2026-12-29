using System.Text;
using System.Text.Json.Nodes;

// Synthetische JSON-Objekte, kein Server und keine fachliche Aktion.
var cases = new (string Name, byte[] Payload, string Read, bool ValidUtf8)[]
{
    ("regular", "{\"_meta\":{\"version\":\"2026-07-28\"}}"u8.ToArray(), "2026-07-28", true),
    ("unicode", "{\"_meta\":{\"version\":\"Grüße 😀\"}}"u8.ToArray(), "Grüße 😀", true),
    ("missing", "{}"u8.ToArray(), "missing", true),
    ("non-string", "{\"_meta\":{\"version\":27}}"u8.ToArray(), "missing", true),
    ("value", ReplaceMarker("{\"_meta\":{\"version\":\"@\"}}"), "InvalidOperationException", false),
    ("nested-key", ReplaceMarker("{\"_meta\":{\"version\":\"2026-07-28\",\"@\":1}}"), "InvalidOperationException", false),
    ("outer-key", ReplaceMarker("{\"_meta\":{\"version\":\"2026-07-28\"},\"@\":1}"), "InvalidOperationException", false)
};
foreach (var entry in cases)
{
    var node = JsonNode.Parse(entry.Payload)!.AsObject(); // Struktur allein.
    string read;
    try
    {
        read = node["_meta"] is JsonObject meta &&
            meta["version"] is JsonValue value &&
            value.TryGetValue<string>(out var version) ? version! : "missing";
    }
    catch (InvalidOperationException) { read = "InvalidOperationException"; }

    bool utf8;
    try { _ = new UTF8Encoding(false, true).GetString(entry.Payload); utf8 = true; }
    catch (DecoderFallbackException) { utf8 = false; }

    if (read != entry.Read || utf8 != entry.ValidUtf8)
        throw new Exception($"Unexpected {entry.Name}: {read}, strict UTF-8={utf8}");
    Console.WriteLine($"{entry.Name}: parse=ok, read={read}, strict UTF-8={utf8}");
}

static byte[] ReplaceMarker(string json)
{
    var bytes = Encoding.UTF8.GetBytes(json);
    bytes[Array.IndexOf(bytes, (byte)'@')] = 0xff;
    return bytes;
}
