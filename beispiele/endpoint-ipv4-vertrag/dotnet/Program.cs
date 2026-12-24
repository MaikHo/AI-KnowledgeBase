using System.Net;
using System.Net.Sockets;

var cases = new (string Raw, string? Canonical, bool Strict)[]
{
    ("127.0.0.1", "127.0.0.1", true),
    ("127.1", "127.0.0.1", false),
    ("2130706433", "127.0.0.1", false),
    ("0x7f000001", "127.0.0.1", false),
    ("0177.0.0.1", "127.0.0.1", false),
    ("127.0.00.1", "127.0.0.1", false),
    ("192.168.1.1", "192.168.1.1", true),
    ("192.168.01.1", "192.168.1.1", false),
    ("localhost", null, false),
    ("[::1]", null, false),
    ("[::ffff:127.0.0.1]", null, false)
};

foreach (var (raw, expected, strict) in cases)
{
    var ipv4 = IPAddress.TryParse(raw.Trim('[', ']'), out var address)
        && address.AddressFamily == AddressFamily.InterNetwork ? address.ToString() : null;
    // The raw profile field is intentionally IPv4-only; compare ordinally before URI normalization.
    var accepted = ipv4 is not null && string.Equals(raw, ipv4, StringComparison.Ordinal);
    var uri = new Uri($"http://{raw}:11434/");
    if (ipv4 != expected || accepted != strict || (ipv4 is not null && uri.IdnHost != expected))
        throw new InvalidOperationException($"Unexpected parser behavior: {raw}");
    Console.WriteLine($"{raw} | {ipv4 ?? "not IPv4"} | strict={accepted}");
}
Console.WriteLine($"{cases.Length}/{cases.Length} passed; no network.");
