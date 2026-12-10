// Synthetisches Labor: kein Fremdziel, keine Zugangsdaten, nur Loopback.
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;

var verzeichnis = Directory.CreateTempSubdirectory("quittungsprobe-");
try
{
    var datenbank = new SqliteConnectionStringBuilder
    {
        DataSource = Path.Combine(verzeichnis.FullName, "probe.sqlite"),
        Pooling = false
    }.ToString();
    var versuche = new ConcurrentQueue<string>();
    var fehler = new List<string>();
    var erlaubteSchluessel = new HashSet<string>(StringComparer.Ordinal) { "normal", "danach", "davor" };
    using (var db = Oeffnen())
    using (var cmd = db.CreateCommand())
    {
        cmd.CommandText = "CREATE TABLE quittung (schluessel TEXT PRIMARY KEY NOT NULL, lauf TEXT NOT NULL)";
        cmd.ExecuteNonQuery();
    }

    var builder = WebApplication.CreateSlimBuilder([]);
    builder.Logging.ClearProviders();
    builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
    await using var app = builder.Build();
    app.MapPost("/quittungen/{key}", async (HttpContext ctx, string key) =>
    {
        if (!erlaubteSchluessel.Contains(key) ||
            !ctx.Request.Headers.TryGetValue("X-Probe-Lauf", out var lauf) ||
            lauf.Count != 1 || string.IsNullOrEmpty(lauf[0]))
        {
            ctx.Response.StatusCode = 400;
            return;
        }

        // Ein festes Byte macht den vollständig empfangenen POST beobachtbar.
        if (ctx.Request.ContentLength != 1)
        {
            ctx.Response.StatusCode = 400;
            return;
        }
        var body = new byte[1];
        await ctx.Request.Body.ReadExactlyAsync(body, ctx.RequestAborted);
        if (body[0] != 1)
        {
            ctx.Response.StatusCode = 400;
            return;
        }

        versuche.Enqueue(key);
        if (key == "davor")
        {
            ctx.Abort();
            return;
        }

        bool neu;
        using (var db = Oeffnen())
        using (var tx = db.BeginTransaction())
        using (var cmd = db.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO quittung VALUES ($key, $lauf) ON CONFLICT DO NOTHING";
            cmd.Parameters.AddWithValue("$key", key);
            cmd.Parameters.AddWithValue("$lauf", lauf[0]!);
            neu = cmd.ExecuteNonQuery() == 1;
            tx.Commit();
        }
        if (key == "danach")
        {
            ctx.Abort();
            return;
        }

        ctx.Response.StatusCode = neu ? 201 : 200;
        await ctx.Response.WriteAsJsonAsync(new Antwort(neu));
    });
    app.MapGet("/quittungen/{key}", (string key) =>
    {
        using var db = Oeffnen();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT lauf FROM quittung WHERE schluessel = $key";
        cmd.Parameters.AddWithValue("$key", key);
        return cmd.ExecuteScalar() is string lauf ? Results.Json(new Quittung(lauf)) : Results.NotFound();
    });

    await app.StartAsync();
    try
    {
        var address = new Uri(app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.Single());
        if (address.Host != "127.0.0.1" || address.Scheme != "http")
            throw new InvalidOperationException("Nur eine lokale Loopback-Adresse ist erlaubt.");
        using var handler = new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false };
        using var client = new HttpClient(handler) { BaseAddress = address, Timeout = TimeSpan.FromSeconds(5) };

        Pruefe(await Schreiben("normal", "lauf-1"), "übernommen");
        Pruefe(await Schreiben("normal", "lauf-2"), "vorhanden");
        Pruefe(await Abgleichen("normal", "lauf-2"), "ungeklärt");
        Pruefe(await Schreiben("danach", "lauf-3"), "ungeklärt");
        Pruefe(await Schreiben("davor", "lauf-4"), "ungeklärt");
        Pruefe(await Abgleichen("danach", "lauf-9"), "ungeklärt");
        Pruefe(await Abgleichen("danach", "lauf-3"), "übernommen");
        Pruefe(await Abgleichen("davor", "lauf-4"), "ungeklärt");
        Pruefe(string.Join(",", versuche), "normal,normal,danach,davor");
        using (var db = Oeffnen())
        using (var cmd = db.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*) FROM quittung";
            Pruefe(Convert.ToInt32(cmd.ExecuteScalar()), 2);
            Console.WriteLine($"OK: 10 Prüfungen; HTTP-Fehler: {string.Join(", ", fehler)}; SQLite {db.ServerVersion}");
        }

        async Task<string> Schreiben(string key, string lauf)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, $"/quittungen/{key}");
            req.Headers.ConnectionClose = true;
            req.Headers.Add("X-Probe-Lauf", lauf);
            req.Content = new ByteArrayContent([1]);
            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead);
            }
            catch (HttpRequestException e) when (e.HttpRequestError == HttpRequestError.ResponseEnded ||
                e.InnerException is IOException { InnerException: SocketException { SocketErrorCode: SocketError.ConnectionReset } })
            {
                var socket = (e.InnerException as IOException)?.InnerException as SocketException;
                fehler.Add(socket is null ? e.HttpRequestError.ToString() : $"{e.HttpRequestError}/{socket.SocketErrorCode}");
                return "ungeklärt";
            }

            using (response)
            {
                var ergebnis = await response.Content.ReadFromJsonAsync<Antwort>();
                return (response.StatusCode, ergebnis?.Neu) switch
                {
                    (HttpStatusCode.Created, true) => "übernommen",
                    (HttpStatusCode.OK, false) => "vorhanden",
                    _ => throw new InvalidOperationException($"Unerwartete Antwort: {response.StatusCode}")
                };
            }
        }

        async Task<string> Abgleichen(string key, string lauf)
        {
            using var response = await client.GetAsync($"/quittungen/{key}");
            if (response.StatusCode == HttpStatusCode.NotFound) return "ungeklärt";
            if (response.StatusCode != HttpStatusCode.OK)
                throw new InvalidOperationException($"Unerwartete Rücklesung: {response.StatusCode}");
            var quittung = await response.Content.ReadFromJsonAsync<Quittung>();
            return quittung?.Lauf == lauf ? "übernommen" : "ungeklärt";
        }
    }
    finally
    {
        await app.StopAsync();
    }

    SqliteConnection Oeffnen()
    {
        var connection = new SqliteConnection(datenbank);
        connection.Open();
        return connection;
    }
}
finally
{
    verzeichnis.Delete(recursive: true);
}

static void Pruefe<T>(T ist, T soll)
{
    if (!EqualityComparer<T>.Default.Equals(ist, soll))
        throw new InvalidOperationException($"Soll {soll}; Ist {ist}");
}

record Antwort(bool Neu);
record Quittung(string Lauf);
