using System.Globalization;
using System.Text.Json;
using Microsoft.ML.OnnxRuntime;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
using var session = new InferenceSession(args.Length == 0 ? "fixture.onnx" : args[0]);
var input = session.InputMetadata["features"];
var output = session.OutputMetadata["score"];
Require(input.ElementType == typeof(float) && input.Dimensions.SequenceEqual(new[] { 1, 2 }), "Inputschema");
Require(output.ElementType == typeof(float) && output.Dimensions.SequenceEqual(new[] { 1, 1 }), "Outputschema");

var metadata = session.ModelMetadata.CustomMetadataMap;
Require(metadata["fixture.schema"] == "1", "Metadatenversion");
var expected = new (string Name, string Unit)[] { ("vibration", "mm/s"), ("temperaturdifferenz", "degC") };
var order = JsonSerializer.Deserialize<string[][]>(metadata["fixture.features"]);
Require(order is not null && order.Length == expected.Length &&
        order.Zip(expected).All(pair => pair.First.SequenceEqual(new[] { pair.Second.Name, pair.Second.Unit })),
        "Fachlicher Modellvertrag");

const float threshold = 2;
var flips = 0;
foreach (var (a, b) in new (float A, float B)[] { (2,1), (1,2), (3,1), (1,3), (2,2) })
{
    var proper = Predict(Bind(new() { ["temperaturdifferenz"] = new(b,"degC"), ["vibration"] = new(a,"mm/s") }, expected));
    var unguarded = Predict([b, a]); // dieselbe gültige Form und derselbe Elementtyp
    Require(proper == 2*a - .5f*b, $"C#-Referenzabweichung bei {a},{b}: {proper}");
    Require(unguarded == 2*b - .5f*a, "Vertauschung nicht tatsächlich ausgeführt");
    var flipped = (proper >= threshold) != (unguarded >= threshold);
    if (flipped) flips++;
    Console.WriteLine($"{a} {b}: score={proper}; vertauscht={unguarded}; Alarmwechsel={flipped}");
}
Require(flips == 4, "Vier asymmetrische Kontrollfälle müssen den Alarm wechseln.");
Expect<OnnxRuntimeException>("Falsche Form", () => Predict([1]));
Expect<ArgumentException>("Fehlendes Merkmal", () => Bind(new() {
    ["vibration"] = new(1,"mm/s") }, expected));
Expect<ArgumentException>("Unbekanntes Merkmal", () => Bind(new() {
    ["vibration"] = new(1,"mm/s"), ["temperatur"] = new(2,"degC") }, expected));
Expect<ArgumentException>("Falsche Einheit", () => Bind(new() {
    ["vibration"] = new(1,"m/s"), ["temperaturdifferenz"] = new(2,"degC") }, expected));
Expect<ArgumentException>("Nicht-endlicher Wert", () => Bind(new() {
    ["vibration"] = new(float.NaN,"mm/s"), ["temperaturdifferenz"] = new(2,"degC") }, expected));
Console.WriteLine($"Alarmwechsel: {flips}/5; Merkmalsbindung und Formgrenzen geprüft.");

float Predict(float[] values)
{
    using var tensor = OrtValue.CreateTensorValueFromMemory(values, [1L, values.LongLength]);
    using var options = new RunOptions();
    using var scores = session.Run(options, new Dictionary<string, OrtValue> { ["features"] = tensor }, session.OutputNames);
    return scores[0].GetTensorDataAsSpan<float>()[0];
}

static float[] Bind(Dictionary<string, Feature> values, (string Name, string Unit)[] contract)
{
    if (values.Count != contract.Length)
        throw new ArgumentException("Merkmalsanzahl");
    return contract.Select(feature =>
        values.TryGetValue(feature.Name, out var item) &&
        StringComparer.Ordinal.Equals(feature.Unit, item.Unit) && float.IsFinite(item.Value)
            ? item.Value : throw new ArgumentException("Name, Einheit oder Wert nicht im Vertrag")).ToArray();
}

static void Require(bool result, string description)
{
    if (!result) throw new InvalidOperationException(description);
}

static void Expect<T>(string description, Action action) where T : Exception
{
    try { action(); }
    catch (T) { Console.WriteLine(description + ": abgelehnt"); return; }
    throw new InvalidOperationException(description + " wurde nicht abgelehnt.");
}

readonly record struct Feature(float Value, string Unit);
