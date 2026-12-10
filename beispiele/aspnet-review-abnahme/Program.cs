using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder();
builder.Logging.ClearProviders();
builder.WebHost.UseTestServer(); // Nur im Testprozess; kein TCP-Listener.
builder.Services.AddAuthentication("Labor").AddScheme<AuthenticationSchemeOptions, LaborIdentitaet>("Labor", null);
builder.Services.AddAuthorizationBuilder().AddPolicy("Lesen", p => p.RequireRole("Leser"));
await using var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

var rows = new[] { new Notiz("blau", 1, "Blau eins"), new Notiz("blau", 2, "Blau zwei"), new Notiz("rot", 1, "Rot eins") };
app.MapGet("/sammlung/{bereich}", (string bereich, int? limit, ClaimsPrincipal user) =>
{
    if (!StringComparer.Ordinal.Equals(user.FindFirstValue("bereich"), bereich))
        return Results.Forbid();
    if (limit is not null and (< 1 or > 2))
        return Results.BadRequest();
    return Results.Ok(rows.Where(row => row.Bereich == bereich).OrderBy(row => row.Nummer)
        .Take(limit ?? 2).Select(row => new Ausgabe(row.Nummer, row.Text)).ToArray());
}).RequireAuthorization("Lesen");

await app.StartAsync();
using var client = app.GetTestClient();
await Pruefen("Berechtigter Erfolgsfall", "blau-leser", "/sammlung/blau", HttpStatusCode.OK, ["Blau eins", "Blau zwei"]);
if (args is ["guter-fall"])
    return;
await Pruefen("Kein Nutzer", null, "/sammlung/blau", HttpStatusCode.Unauthorized);
await Pruefen("Rolle fehlt", "blau-gast", "/sammlung/blau", HttpStatusCode.Forbidden);
await Pruefen("Anderer Bereich", "rot-leser", "/sammlung/blau", HttpStatusCode.Forbidden);
await Pruefen("Zulässiger Ausschnitt", "blau-leser", "/sammlung/blau?limit=1", HttpStatusCode.OK, ["Blau eins"]);
await Pruefen("Obergrenze", "blau-leser", "/sammlung/blau?limit=3", HttpStatusCode.BadRequest);
await Pruefen("Untergrenze", "blau-leser", "/sammlung/blau?limit=0", HttpStatusCode.BadRequest);
await Pruefen("Ungültiges Format", "blau-leser", "/sammlung/blau?limit=unbekannt", HttpStatusCode.BadRequest);
await Pruefen("Zweiter eigener Bereich", "rot-leser", "/sammlung/rot", HttpStatusCode.OK, ["Rot eins"]);

async Task Pruefen(string name, string? persona, string path, HttpStatusCode status, string[]? expected = null)
{
    using var req = new HttpRequestMessage(HttpMethod.Get, path);
    if (persona is not null)
        req.Headers.Add("X-Labor-Persona", persona);
    using var response = await client.SendAsync(req);
    if (response.StatusCode != status)
        throw new InvalidOperationException($"{name}: erwartete {status}, erhielt {response.StatusCode}");
    if (expected is not null)
    {
        var actual = await response.Content.ReadFromJsonAsync<Ausgabe[]>();
        if (actual is null || !actual.Select(x => x.Text).SequenceEqual(expected))
            throw new InvalidOperationException($"{name}: falsche oder zusätzliche Ergebnisse.");
    }
    else if ((await response.Content.ReadAsStringAsync()).Length != 0)
        throw new InvalidOperationException($"{name}: Fehlerantwort enthält unerwartete Daten.");
    Console.WriteLine($"PASS {name}: {(int)status}");
}

internal sealed record Notiz(string Bereich, int Nummer, string Text);
internal sealed record Ausgabe(int Nummer, string Text);

// Feste Personas nur für diesen in-memory Test. Kein Produktions-Authentifizierungsschema.
internal sealed class LaborIdentitaet(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var (bereich, rolle) = Request.Headers["X-Labor-Persona"].ToString() switch
        {
            "blau-leser" => ("blau", "Leser"),
            "rot-leser" => ("rot", "Leser"),
            "blau-gast" => ("blau", "Gast"),
            _ => ("", "")
        };
        if (bereich.Length == 0)
            return Task.FromResult(AuthenticateResult.NoResult());
        var identity = new ClaimsIdentity([new Claim("bereich", bereich), new Claim(ClaimTypes.Role, rolle)], Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}
