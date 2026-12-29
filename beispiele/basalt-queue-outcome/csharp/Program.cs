using System.Text.Json;
using System.Text.Json.Serialization;

// Normalized synthetic observations; no SSE parser and no retry execution.
var cases = JsonSerializer.Deserialize<Case[]>(File.ReadAllText(args.Single()),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? throw new InvalidOperationException();
foreach (var c in cases)
{
    var result = Classify(c);
    if (result != c.Expected) throw new InvalidOperationException(c.Id);
    Console.WriteLine($"{c.Id}: {result}");
}
Console.WriteLine($"{cases.Length}/{cases.Length}");

static string Classify(Case c)
{
    var failed = c.Http != 200 || c.EventError || c.Error is not null;
    if (failed && c.EffectPossible) return "review-required";
    if (c.Provider == "basalt" && failed)
    {
        if (c.Http == 429 && c.Error == "rate_limit_exceeded") return "queue-full";
        if (c.Error == "queue_timeout" && (c.Http == 503 || c.EventError)) return "queue-timeout";
        if (c.Error == "overloaded_error") return "overload-unclassified";
    }
    if (failed) return "failure-unclassified";
    return c.Terminal ? "protocol-complete" : "incomplete";
}
record Case(string Id, string Provider, int Http, string? Error, bool EventError, bool Terminal, bool EffectPossible, string Expected);
