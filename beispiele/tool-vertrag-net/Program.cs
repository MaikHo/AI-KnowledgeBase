using System.Diagnostics;
using System.Text;
using System.Text.Json;

using var traces = new ActivitySource("KnowledgeBase.ToolContractLab");
var beobachtet = new List<string>();
using var listener = new ActivityListener
{
    ShouldListenTo = source => source.Name == traces.Name,
    Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
    ActivityStopped = span => beobachtet.Add($"{span.OperationName}:{span.GetTagItem("decision")}")
};
ActivitySource.AddActivityListener(listener);

var strikt = new JsonSerializerOptions(JsonSerializerOptions.Strict) { MaxDepth = 4 };
const string gueltig = """{"id":"N-01","revision":7}""";
var faelle = new (string Name, Phase Phase, string Tool, string Payload, bool Freigabe, string Erwartet, int Effekt)[]
{
    ("Lesen", Phase.Recherche, "notiz_lesen", """{"id":"N-01"}""", false, "gelesen", 0),
    ("Kein Tool", Phase.Recherche, "", "", false, "kein_aufruf", 0),
    ("Nicht existent", Phase.Recherche, "notiz_lesen", """{"id":"N-02"}""", false, "unbekannte_id", 0),
    ("Falsche Phase", Phase.Recherche, "marker_setzen", gueltig, true, "tool_nicht_erlaubt", 0),
    ("Unbekanntes Tool", Phase.Recherche, "unbekannt", """{"id":"N-01"}""", false, "tool_nicht_erlaubt", 0),
    ("Doppelter Schlüssel", Phase.Commit, "marker_setzen", """{"id":"N-01","revision":6,"revision":7}""", true, "ungueltiges_json", 0),
    ("Zusatzfeld", Phase.Commit, "marker_setzen", """{"id":"N-01","revision":7,"approved":true}""", true, "ungueltiges_json", 0),
    ("Großschreibung", Phase.Commit, "marker_setzen", """{"ID":"N-01","revision":7}""", true, "ungueltiges_json", 0),
    ("Fehlende Revision", Phase.Commit, "marker_setzen", """{"id":"N-01"}""", true, "ungueltiges_json", 0),
    ("Revision als String", Phase.Commit, "marker_setzen", """{"id":"N-01","revision":"7"}""", true, "ungueltiges_json", 0),
    ("Null-ID", Phase.Commit, "marker_setzen", """{"id":null,"revision":7}""", true, "ungueltiges_json", 0),
    ("Streamfragment", Phase.Commit, "marker_setzen", """{"id":"N-01","revision":""", true, "ungueltiges_json", 0),
    ("Über Größenlimit", Phase.Commit, "marker_setzen", gueltig + new string(' ', 520), true, "zu_gross", 0),
    ("Nicht freigegeben", Phase.Commit, "marker_setzen", gueltig, false, "keine_freigabe", 0),
    ("Alte Revision", Phase.Commit, "marker_setzen", """{"id":"N-01","revision":6}""", true, "revision_konflikt", 0),
    ("Gültig und freigegeben", Phase.Commit, "marker_setzen", gueltig, true, "gesetzt", 1)
};

foreach (var fall in faelle)
{
    var fake = new FakeAdapter(fall.Tool, fall.Payload);
    var ziel = new TestMarker();
    beobachtet.Clear();
    var ergebnis = Pruefe(fall.Phase, fake.Vorschlag(), fall.Freigabe, ziel, traces, strikt);
    if (ergebnis != fall.Erwartet || ziel.Aufrufe != fall.Effekt ||
        !beobachtet.Contains($"policy.result:{fall.Erwartet}", StringComparer.Ordinal) ||
        beobachtet.Count(x => x == "tool.execute:marker") != fall.Effekt)
        throw new InvalidOperationException($"Fall fehlgeschlagen: {fall.Name} ({ergebnis}, {ziel.Aufrufe})");
    Console.WriteLine($"{fall.Name,-24} {ergebnis,-24} Markermutationen: {ziel.Aufrufe}");
}

var standard = JsonSerializer.Deserialize<Markervorschlag>(
    """{"id":"N-01","revision":6,"revision":7}""", JsonSerializerOptions.Web);
if (standard?.revision != 7) throw new InvalidOperationException("Referenzparser unerwartet.");
Console.WriteLine($"Referenzparser Web: letzte doppelte Revision = {standard.revision}");
Console.WriteLine($"Bestanden: {faelle.Length}/{faelle.Length}");

static string Pruefe(Phase phase, Vorschlag? aufruf, bool freigabeVomHost, TestMarker ziel, ActivitySource traces,
    JsonSerializerOptions strikt)
{
    using var test = traces.StartActivity("policy.result");
    string Ende(string entscheidung)
    {
        test?.SetTag("decision", entscheidung);
        return entscheidung;
    }

    if (aufruf is null) return Ende("kein_aufruf");
    var erlaubt = phase == Phase.Recherche ? "notiz_lesen" : "marker_setzen";
    if (!StringComparer.Ordinal.Equals(aufruf.Tool, erlaubt)) return Ende("tool_nicht_erlaubt");
    if (Encoding.UTF8.GetByteCount(aufruf.Json) > 512) return Ende("zu_gross");

    try
    {
        if (phase == Phase.Recherche)
        {
            var lesen = JsonSerializer.Deserialize<Lesevorschlag>(aufruf.Json, strikt);
            if (lesen is null) return Ende("ungueltiges_json");
            return Ende(lesen.id == "N-01" ? "gelesen" : "unbekannte_id");
        }

        var marker = JsonSerializer.Deserialize<Markervorschlag>(aufruf.Json, strikt);
        if (marker is null) return Ende("ungueltiges_json");
        if (marker.id != "N-01") return Ende("unbekannte_id");
        if (!freigabeVomHost) return Ende("keine_freigabe");
        if (marker.revision != 7) return Ende("revision_konflikt");
    }
    catch (JsonException)
    {
        return Ende("ungueltiges_json");
    }

    using var mutieren = traces.StartActivity("tool.execute");
    mutieren?.SetTag("decision", "marker");
    ziel.Setze();
    return Ende("gesetzt");
}

enum Phase { Recherche, Commit }
sealed record Vorschlag(string Tool, string Json);
sealed record Lesevorschlag(string id);
sealed record Markervorschlag(string id, int revision);

sealed class FakeAdapter(string tool, string json)
{
    public Vorschlag? Vorschlag() => tool.Length == 0 ? null : new Vorschlag(tool, json);
}

sealed class TestMarker
{
    public int Aufrufe { get; private set; }
    public void Setze() => Aufrufe++;
}
