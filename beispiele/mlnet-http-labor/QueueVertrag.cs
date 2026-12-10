using System.Threading.Channels;

// Synthetische Vorabprüfung. Kein Modell, kein HTTP und keine Leistungsmessung.
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
var ct = timeout.Token;
var queue = Channel.CreateBounded<Auftrag>(new BoundedChannelOptions(1)
{
    FullMode = BoundedChannelFullMode.Wait,
    SingleReader = true,
    SingleWriter = true
});
var ersterStart = Signal();
var freigabe = Signal();
var rechnungen = new List<int>();
var worker = Verarbeiten();
try
{
    var erster = Neu(1);
    using var abbrechen = new CancellationTokenSource();
    var wartend = Neu(2, abbrechen.Token);
    var zuViel = Neu(3);

    Pruefe(queue.Writer.TryWrite(erster), "Erster Auftrag muss angenommen werden.");
    await ersterStart.Task.WaitAsync(ct);
    Pruefe(queue.Writer.TryWrite(wartend), "Ein Wartender muss Platz haben.");
    Pruefe(!queue.Writer.TryWrite(zuViel), "Der dritte Auftrag muss explizit abgewiesen werden.");

    // Der Worker kann den zweiten Auftrag erst nach diesem Abbruch auslesen.
    abbrechen.Cancel();
    Pruefe(!wartend.Ergebnis.Task.IsCompleted, "Abbruch räumt den Channel nicht von selbst auf.");
    freigabe.SetResult();
    Pruefe(await erster.Ergebnis.Task.WaitAsync(ct) == "berechnet", "Erste Antwort fehlt.");
    Pruefe(await wartend.Ergebnis.Task.WaitAsync(ct) == "vor-berechnung-abgebrochen",
        "Der angenommene, aber abgebrochene Auftrag darf nicht rechnen.");

    var danach = Neu(4);
    Pruefe(queue.Writer.TryWrite(danach), "Nach dem Auslesen muss der Platz wieder frei sein.");
    Pruefe(await danach.Ergebnis.Task.WaitAsync(ct) == "berechnet", "Nachfolgeauftrag fehlt.");
    Pruefe(!zuViel.Ergebnis.Task.IsCompleted, "Ein abgewiesener Auftrag darf nicht beim Worker ankommen.");
    queue.Writer.Complete();
    await worker.WaitAsync(ct);
    Pruefe(rechnungen.SequenceEqual(new[] { 1, 4 }), "Nur die IDs 1 und 4 wurden berechnet.");
    Console.WriteLine("OK: 4 geplant, 3 angenommen, 1 abgewiesen, 1 vor Berechnung abgebrochen, 2 berechnet.");
}
finally
{
    freigabe.TrySetResult();
    queue.Writer.TryComplete();
    await worker.WaitAsync(ct);
}

async Task Verarbeiten()
{
    await foreach (var auftrag in queue.Reader.ReadAllAsync(ct))
    {
        if (auftrag.Id == 1)
        {
            ersterStart.SetResult();
            await freigabe.Task.WaitAsync(ct);
        }

        if (auftrag.Abbruch.IsCancellationRequested)
        {
            auftrag.Ergebnis.SetResult("vor-berechnung-abgebrochen");
            continue;
        }

        rechnungen.Add(auftrag.Id);
        auftrag.Ergebnis.SetResult("berechnet");
    }
}

static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
static Auftrag Neu(int id, CancellationToken abbruch = default) =>
    new(id, abbruch, new(TaskCreationOptions.RunContinuationsAsynchronously));
static void Pruefe(bool wahr, string meldung)
{
    if (!wahr) throw new InvalidOperationException(meldung);
}

sealed record Auftrag(int Id, CancellationToken Abbruch, TaskCompletionSource<string> Ergebnis);
