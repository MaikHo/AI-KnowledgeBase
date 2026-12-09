using System.Text.Json;
using System.Text.RegularExpressions;

// Die Probe prüft nur lokale DTO-Bindung und eine fachliche Formatrestriktion.
var cases = new (string Name, string Json, bool Binds, bool Admits)[]
{
    ("gültig", """{"taskId":"T-017"}""", true, true),
    ("unbekanntes Feld", """{"taskId":"T-017","note":"Entwurf"}""", false, false),
    ("doppeltes Feld", """{"taskId":"T-017","taskId":"T-018"}""", false, false),
    ("Pflichtfeld fehlt", """{}""", false, false),
    ("null statt String", """{"taskId":null}""", false, false),
    ("Zahl statt String", """{"taskId":17}""", false, false),
    ("andere Großschreibung", """{"TaskId":"T-017"}""", false, false),
    ("leerer String", """{"taskId":""}""", true, false),
    ("falsches ID-Format", """{"taskId":"Aufgabe 17"}""", true, false),
};
foreach (var c in cases)
{
    GetStatusArgs? dto;
    try { dto = JsonSerializer.Deserialize<GetStatusArgs>(c.Json, JsonSerializerOptions.Strict); }
    catch (JsonException) { dto = null; }
    var binds = dto is not null;
    var admits = dto is not null && Regex.IsMatch(dto.taskId, @"\AT-[0-9]{3}\z", RegexOptions.CultureInvariant);
    if ((binds, admits) != (c.Binds, c.Admits))
        throw new InvalidOperationException(c.Name);
    Console.WriteLine($"{c.Name}: DTO={binds}, Format={admits}");
}
Console.WriteLine($"{cases.Length}/{cases.Length} Sollwerte erfüllt.");
internal sealed record GetStatusArgs(string taskId);
