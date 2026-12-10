using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.ML;

internal static class InferenzLatenz
{
    internal static int Ausfuehren(string ordner)
    {
        var stand = JsonSerializer.Deserialize<Modellstand>(File.ReadAllText(Path.Combine(ordner, "entscheidung.json")))
                    ?? throw new InvalidDataException("Modellstand fehlt.");
        using var datei = File.OpenRead(Path.Combine(ordner, "modell.zip"));
        if (stand.Schema != 1 || Convert.ToHexString(SHA256.HashData(datei)) != stand.Sha256)
            throw new InvalidDataException("Das Modell passt nicht zur Laborentscheidung.");
        datei.Position = 0;
        var ml = new MLContext(seed: 2301);
        using var predictor = ml.Model.CreatePredictionEngine<Zeile, Score>(ml.Model.Load(datei, out _));

        var eingaben = Enumerable.Range(0, 100).Select(i => new Zeile
        {
            Dateien = 10 + i % 17, ErneuteVersuche = i % 3, QueueMinuten = i % 11
        }).ToArray();
        foreach (var eingabe in eingaben)
            _ = predictor.Predict(eingabe);

        var messungen = new List<Messung>();
        foreach (var taktMs in new[] { 20, 2 })
        foreach (var pause in new[] { false, true })
        {
            var nullpunkt = Stopwatch.GetTimestamp();
            for (var i = 0; i < eingaben.Length; i++)
            {
                var soll = (double)i * taktMs;
                var rest = soll - Stopwatch.GetElapsedTime(nullpunkt).TotalMilliseconds;
                while (rest > 0)
                {
                    if (rest > 2)
                        Thread.Sleep(TimeSpan.FromMilliseconds(Math.Max(1, rest - 1)));
                    else
                        Thread.SpinWait(32);
                    rest = soll - Stopwatch.GetElapsedTime(nullpunkt).TotalMilliseconds;
                }
                var vorPause = Stopwatch.GetTimestamp();
                if (pause && i == 40)
                    Thread.Sleep(80); // Absichtlich simulierter Stillstand des einzigen Workers.
                var vorPredict = Stopwatch.GetTimestamp();
                var ergebnis = predictor.Predict(eingaben[i]);
                var nachPredict = Stopwatch.GetTimestamp();
                if (!float.IsFinite(ergebnis.Probability))
                    throw new InvalidDataException("Nicht endliche Vorhersage.");
                messungen.Add(new(taktMs, pause, i, soll,
                    Stopwatch.GetElapsedTime(nullpunkt, vorPause).TotalMilliseconds,
                    Stopwatch.GetElapsedTime(nullpunkt, vorPredict).TotalMilliseconds,
                    Stopwatch.GetElapsedTime(nullpunkt, nachPredict).TotalMilliseconds));
            }
        }
        foreach (var messung in messungen)
            Console.WriteLine(JsonSerializer.Serialize(messung));
        return 0;
    }

    private sealed record Messung(int TaktMs, bool Pause, int Id, double SollMs,
        double WorkerMs, double PredictMs, double EndeMs);
}
