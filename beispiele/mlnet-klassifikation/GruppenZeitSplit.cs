/// <summary>Trennt Zukunft für bekannte und unbekannte Gruppen. Nur synthetische Daten.</summary>
internal static class GruppenZeitSplit
{
    private sealed record Fall(string Gruppe, DateTimeOffset Entscheidung,
        DateTimeOffset LabelVerfuegbar, bool Stoerung, bool Fruehsignal);
    private sealed record Metrik(int Treffer, int Fehlalarm, int Uebersehen, int RichtigNegativ);

    /// <summary>Prüft Kohorten, Label-Reife und eine deterministische Lookup-Baseline.</summary>
    internal static int Ausfuehren()
    {
        var start = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var stichtag = start.AddDays(40);
        var reserviert = new HashSet<string>(["C", "D"], StringComparer.Ordinal);
        var faelle = (from tag in Enumerable.Range(0, 60)
                      from gruppe in new[] { "A", "B", "C", "D" }
                      let entscheidung = start.AddDays(tag)
                      select new Fall(gruppe, entscheidung, entscheidung.AddDays(2).AddHours(1),
                          gruppe is "A" or "C", Fruehsignal: tag % 2 == 0)).ToArray();
        var vorStichtag = faelle.Where(f => f.Entscheidung < stichtag).ToArray();
        var reif = vorStichtag.Where(f => f.LabelVerfuegbar <= stichtag).ToArray();
        var training = reif.Where(f => !reserviert.Contains(f.Gruppe)).ToArray();
        var zukunft = faelle.Where(f => f.Entscheidung >= stichtag).ToArray();
        var warm = zukunft.Where(f => !reserviert.Contains(f.Gruppe)).ToArray();
        var kalt = zukunft.Where(f => reserviert.Contains(f.Gruppe)).ToArray();
        var trainingsGruppen = training.Select(f => f.Gruppe).ToHashSet(StringComparer.Ordinal);

        if (training.Length != 76 || vorStichtag.Length - reif.Length != 8 ||
            training.Any(f => f.Entscheidung >= stichtag || f.LabelVerfuegbar > stichtag) ||
            warm.Length != 40 || kalt.Length != 40 ||
            warm.Any(f => !trainingsGruppen.Contains(f.Gruppe)) ||
            kalt.Any(f => trainingsGruppen.Contains(f.Gruppe)))
            throw new InvalidOperationException("Zeit-, Gruppen- oder Label-Vertrag verletzt.");

        var sauber = Lernen(training);
        var nurZeit = Lernen(reif); // Negativkontrolle: reservierte Gruppen gelangen in das Training.
        var warmTreffer = Messen(warm, f => sauber.GetValueOrDefault(f.Gruppe));
        var kaltTreffer = Messen(kalt, f => sauber.GetValueOrDefault(f.Gruppe));
        var kaltMitZeitSplit = Messen(kalt, f => nurZeit.GetValueOrDefault(f.Gruppe));
        var kaltFruehsignal = Messen(kalt, f => f.Fruehsignal);
        Console.WriteLine($"UTC-Stichtag: {stichtag:yyyy-MM-dd HH:mm}; Training={training.Length}; noch nicht bekannte Labels, alle Gruppen={vorStichtag.Length - reif.Length}");
        Console.WriteLine($"Warme Gruppen, sauberer Lookup: {warmTreffer}");
        Console.WriteLine($"Kalte Gruppen, sauberer Lookup: {kaltTreffer}");
        Console.WriteLine($"Kalte Gruppen, nur Zeit-Split (kein Kaltstart): {kaltMitZeitSplit}");
        Console.WriteLine($"Kalte Gruppen, vorhandenes Fruehsignal: {kaltFruehsignal}");
        return (warmTreffer, kaltTreffer, kaltMitZeitSplit, kaltFruehsignal) ==
               (new Metrik(20, 0, 0, 20), new Metrik(0, 0, 20, 20),
                new Metrik(20, 0, 0, 20), new Metrik(10, 10, 10, 10)) ? 0 : 1;
    }

    private static Dictionary<string, bool> Lernen(IEnumerable<Fall> training) =>
        training.GroupBy(f => f.Gruppe, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Count(f => f.Stoerung) > g.Count(f => !f.Stoerung),
                StringComparer.Ordinal);

    private static Metrik Messen(IEnumerable<Fall> faelle, Func<Fall, bool> vorhersage)
    {
        int tp = 0, fp = 0, fn = 0, tn = 0;
        foreach (var fall in faelle)
        {
            switch (vorhersage(fall), fall.Stoerung)
            {
                case (true, true): tp++; break;
                case (true, false): fp++; break;
                case (false, true): fn++; break;
                case (false, false): tn++; break;
            }
        }
        return new Metrik(tp, fp, fn, tn);
    }
}
