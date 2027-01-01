using System.Globalization;
using System.Text.Json;

if (args.Length != 1)
    throw new ArgumentException("Pass the path to norm-cases.json.");

using var fixture = JsonDocument.Parse(File.ReadAllText(args[0]));
foreach (var entry in fixture.RootElement.EnumerateArray())
{
    var a = Unit(entry.GetProperty("a"));
    var b = Unit(entry.GetProperty("b"));
    string result;
    if (a is null || b is null)
        result = "undefined";
    else
    {
        double dot = a.Zip(b, (x, y) => x * y).Sum();
        double distance = 1 - Math.Clamp(dot, -1.0, 1.0);
        double expected = double.Parse(entry.GetProperty("reference").GetString()!, CultureInfo.InvariantCulture);
        if (!double.IsFinite(distance) || Math.Abs(distance - expected) > 1e-12)
            throw new InvalidOperationException("Reference distance mismatch");
        result = Math.Round(distance).ToString(CultureInfo.InvariantCulture);
    }
    var id = entry.GetProperty("id").GetString();
    if (result != entry.GetProperty("reference").GetString())
        throw new InvalidOperationException($"Unexpected reference: {id}");
    Console.WriteLine($"{id} reference={result}");
}

static double[]? Unit(JsonElement input)
{
    // Round at the Float32 transport boundary before the double-precision calculation.
    double[] values = input.EnumerateArray().Select(v => (double)v.GetSingle()).ToArray();
    double norm = Math.Sqrt(values.Sum(v => v * v));
    return norm == 0 ? null : values.Select(v => v / norm).ToArray();
}
