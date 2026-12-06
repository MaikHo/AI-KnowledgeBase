/// <summary>Zeigt den Unterschied zwischen Ereigniszeit und Verfügbarkeit am Entscheidungszeitpunkt.</summary>
internal static class ZeitSplit
{
    private sealed record Signal(bool Warnung, DateTimeOffset EventTime, DateTimeOffset Verfuegbar);
    private sealed record Fall(DateTimeOffset Entscheidung, bool Stoerung, IReadOnlyList<Signal> Historie);
    private sealed record Ergebnis(int Treffer, int Fehlalarm, int Uebersehen, int RichtigNegativ);

    /// <summary>Vergleicht drei Regeln auf demselben chronologischen Holdout. Trainiert kein Modell.</summary>
    internal static int Ausfuehren()
    {
        var beginn = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var faelle = Enumerable.Range(0, 60).Select(tag =>
        {
            var entscheidung = beginn.AddDays(tag);
            var stoerung = tag % 4 == 0;
            return new Fall(entscheidung, stoerung,
            [
                new Signal(tag % 8 == 0 || tag % 10 == 3,
                    entscheidung.AddMinutes(-60), entscheidung.AddMinutes(-59)),
                // Die Korrektur trägt eine alte Ereigniszeit, wird aber erst nach der Entscheidung veröffentlicht.
                new Signal(stoerung, entscheidung.AddMinutes(-5), entscheidung.AddMinutes(70))
            ]);
        }).ToArray();

        var stichtag = beginn.AddDays(40);
        var entwicklungsfenster = faelle.Where(f => f.Entscheidung < stichtag).ToArray();
        var holdout = faelle.Where(f => f.Entscheidung >= stichtag).ToArray();
        if (entwicklungsfenster.Max(f => f.Entscheidung) >= holdout.Min(f => f.Entscheidung))
            throw new InvalidOperationException("Zeitfenster überlappen.");
        Console.WriteLine($"UTC-Stichtag: {stichtag:yyyy-MM-dd HH:mm}; davor={entwicklungsfenster.Length}; Holdout={holdout.Length}");

        var nieWarnen = Messen(holdout, _ => false);
        var nurEventTime = Messen(holdout, f => SignalBei(f, verfuegbarkeitPruefen: false));
        var asOf = Messen(holdout, f => SignalBei(f, verfuegbarkeitPruefen: true));
        Console.WriteLine($"Nie warnen: {nieWarnen}");
        Console.WriteLine($"Nur Ereigniszeit: {nurEventTime}");
        Console.WriteLine($"Ereigniszeit UND Verfügbarkeit: {asOf}");
        return (nieWarnen, nurEventTime, asOf) ==
               (new Ergebnis(0, 0, 5, 15), new Ergebnis(5, 0, 0, 15), new Ergebnis(3, 2, 2, 13)) ? 0 : 1;
    }

    private static bool SignalBei(Fall fall, bool verfuegbarkeitPruefen) =>
        fall.Historie.Where(s => s.EventTime <= fall.Entscheidung &&
                                 (!verfuegbarkeitPruefen || s.Verfuegbar <= fall.Entscheidung))
            .OrderByDescending(s => s.EventTime)
            .Select(s => s.Warnung)
            .FirstOrDefault();

    private static Ergebnis Messen(IEnumerable<Fall> faelle, Func<Fall, bool> vorhersage)
    {
        int tp = 0, fp = 0, fn = 0, tn = 0;
        foreach (var fall in faelle)
        {
            switch (vorhersage(fall), fall.Stoerung)
            {
                case (true, true): tp++; break;
                case (true, false): fp++; break;
                case (false, true): fn++; break;
                default: tn++; break;
            }
        }
        return new Ergebnis(tp, fp, fn, tn);
    }
}
