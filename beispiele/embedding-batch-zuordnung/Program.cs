using System.Buffers.Binary;
using System.Globalization;
using System.Text.Json;

string[] ids = ["A", "B"];
const int dimension = 2;
using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "cases.json")));
foreach (var fixture in doc.RootElement.EnumerateArray())
{
    var name = fixture.GetProperty("name").GetString();
    var expected = fixture.GetProperty("expected").GetString();
    string actual;
    try
    {
        var mapped = Associate(fixture.GetProperty("mode").GetString()!, fixture.GetProperty("data"));
        actual = string.Join(";", mapped.Select(pair =>
            pair.Key + "=" + string.Join(",", pair.Value.Select(x => x.ToString("G", CultureInfo.InvariantCulture)))));
    }
    catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or
        KeyNotFoundException or FormatException or OverflowException)
    {
        actual = "reject";
    }
    if (actual != expected)
        throw new Exception($"{name}: expected {expected}, got {actual}");
    Console.WriteLine($"{name} {actual}");
    if (name == "indexed-reversed-mixed-format")
    {
        // Deliberately wrong control: zip IDs with response order.
        var naive = fixture.GetProperty("data").EnumerateArray()
            .Select(row => Decode(row.GetProperty("embedding"))).ToArray();
        if (!naive[0].SequenceEqual(new float[] { 0, 1 }) ||
            !naive[1].SequenceEqual(new float[] { 1, 0 }))
            throw new Exception("negative-zip did not reproduce the swapped mapping");
        Console.WriteLine("negative-zip A=0,1;B=1,0");
    }
}

Dictionary<string, float[]> Associate(string mode, JsonElement data)
{
    if (data.GetArrayLength() != ids.Length)
        throw new InvalidDataException("count");

    var slots = new Dictionary<int, float[]>();
    var position = 0;
    foreach (var row in data.EnumerateArray())
    {
        int index;
        JsonElement value;
        if (mode == "indexed")
        {
            if (!row.GetProperty("index").TryGetInt32(out index))
                throw new InvalidDataException("index type");
            value = row.GetProperty("embedding");
        }
        else
        {
            index = position;
            value = row;
        }
        if (index < 0 || index >= ids.Length || slots.ContainsKey(index))
            throw new InvalidDataException("index");
        slots.Add(index, Decode(value));
        position++;
    }
    // Return a complete batch only after checking every slot.
    return ids.Select((id, i) => (id, vector: slots[i])).ToDictionary(x => x.id, x => x.vector);
}

float[] Decode(JsonElement value)
{
    float[] vector;
    if (value.ValueKind == JsonValueKind.String)
    {
        byte[] bytes = Convert.FromBase64String(value.GetString()!);
        if (bytes.Length != dimension * sizeof(float))
            throw new InvalidDataException("width");
        vector = Enumerable.Range(0, dimension)
            .Select(i => BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(i * sizeof(float), sizeof(float))))
            .ToArray();
    }
    else if (value.ValueKind == JsonValueKind.Array && value.GetArrayLength() == dimension)
    {
        vector = value.EnumerateArray().Select(x => x.GetSingle()).ToArray();
    }
    else
        throw new InvalidDataException("dimension");
    if (vector.Any(x => !float.IsFinite(x)) || vector.All(x => x == 0))
        throw new InvalidDataException("invalid vector");
    return vector;
}
