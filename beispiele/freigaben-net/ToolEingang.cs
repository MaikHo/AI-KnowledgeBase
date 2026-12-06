using System.Text;
using System.Text.Json;

sealed record ToolAufruf(string Name, string Argumente);
enum HostPhase { Recherche, Vormerken }

static class ToolEingang
{
    private static readonly JsonSerializerOptions Strikt =
        new(JsonSerializerOptions.Strict) { MaxDepth = 4 };

    // Phase, dargestellter Umfang und Freigabe-ID kommen aus dem Host,
    // nicht aus dem Tool-Payload. Die Identität stammt hier aus der Fixture.
    public static string Verarbeiten(ToolAufruf modell, HostPhase phase, Umfang dargestellt,
        string? freigabeVomHost, Akte akte)
    {
        if (phase != HostPhase.Vormerken || modell.Name != "notiz_vormerken")
            return "tool_nicht_erlaubt";
        if (Encoding.UTF8.GetByteCount(modell.Argumente) > 512)
            return "zu_gross";

        Auswahl? wahl;
        try { wahl = JsonSerializer.Deserialize<Auswahl>(modell.Argumente, Strikt); }
        catch (JsonException) { return "ungueltiges_json"; }

        if (wahl is null) return "ungueltiges_json";
        if (wahl.auftrag != dargestellt.Auftrag || wahl.revision != dargestellt.Revision)
            return "andere_auswahl";
        if (freigabeVomHost is null) return "keine_freigabe";

        // Der Host gibt das dargestellte Original weiter, keine vom Modell
        // neu erzeugte Operation. Akte bestätigt die aktuelle Fassung atomar.
        return akte.Vormerken(freigabeVomHost, dargestellt, Akte.Worker)
            ? "vorgemerkt"
            : "nicht_vorgemerkt";
    }

    private sealed record Auswahl(string auftrag, int revision);
}
