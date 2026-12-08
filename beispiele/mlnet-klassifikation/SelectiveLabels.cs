// Deterministische Auswertung bereits feststehender Regel- und Modellentscheidungen.
var bekannteGruppen = new List<Fall>();
var neueGruppen = new List<Fall>();
foreach (var kohorte in new[] { bekannteGruppen, neueGruppen })
{
    Add(kohorte, 8, true, true, true, true);
    Add(kohorte, 12, true, true, false, true);
    Add(kohorte, 2, false, false, true, true);
    Add(kohorte, 10, false, false, false, true);
    Add(kohorte, 3, false, false, true, false);
}
Add(bekannteGruppen, 2, true, false, true, true);
Add(bekannteGruppen, 4, true, false, false, true);
Add(bekannteGruppen, 1, true, false, true, false);
Add(bekannteGruppen, 1, true, false, false, false);
Add(bekannteGruppen, 5, false, true, true, true);
Add(bekannteGruppen, 3, false, true, false, true);
Add(bekannteGruppen, 1, false, true, true, false);
Add(bekannteGruppen, 1, false, true, false, false);
Add(neueGruppen, 1, true, false, true, true);
Add(neueGruppen, 2, true, false, false, true);
Add(neueGruppen, 7, true, false, true, false);
Add(neueGruppen, 3, true, false, false, false);
Add(neueGruppen, 5, false, true, true, true);
Add(neueGruppen, 3, false, true, false, true);
Add(neueGruppen, 2, false, true, false, false);

Pruefe("bekannt", bekannteGruppen, (3, 1, 5, 3));
Pruefe("neu", neueGruppen, (4, -6, 6, -3));

// Vorab festgelegtes Test-Gate: Vorteil nur, wenn selbst das Minimum positiv ist.
static void Pruefe(string name, List<Fall> faelle, (int, int, int, int) erwartet)
{
    var auswertbar = faelle.Where(f => f.Beobachtet).ToArray();
    var unbekannt = faelle.Where(f => !f.Beobachtet && f.Regel != f.Modell).ToArray();
    var beobachtet = auswertbar.Where(f => f.Stoerung).Sum(Differenz);
    var untergrenze = beobachtet - unbekannt.Count(f => f.Regel);
    var obergrenze = beobachtet + unbekannt.Count(f => f.Modell);
    var fixtureWahrheit = faelle.Where(f => f.Stoerung).Sum(Differenz);

    // Kontrollorakel: alle Label-Zuweisungen der unbekannten Konfliktfaelle.
    // Gleichentscheidungen haben Differenz 0 und veraendern die Extreme nicht.
    var moeglicheWerte = Enumerable.Range(0, 1 << unbekannt.Length)
        .Select(maske => auswertbar.Count(f => f.Stoerung && f.Modell)
            + unbekannt.Where((f, index) => f.Modell && (maske & (1 << index)) != 0).Count()
            - auswertbar.Count(f => f.Stoerung && f.Regel)
            - unbekannt.Where((f, index) => f.Regel && (maske & (1 << index)) != 0).Count())
        .ToArray();

    if ((beobachtet, untergrenze, obergrenze, fixtureWahrheit) != erwartet
        || untergrenze != moeglicheWerte.Min() || obergrenze != moeglicheWerte.Max())
        throw new InvalidOperationException($"Schranken-Orakel fehlgeschlagen: {name}");

    Console.WriteLine($"{name}: Labels={auswertbar.Length}/{faelle.Count}; "
        + $"Alarme Regel/Modell={faelle.Count(f => f.Regel)}/{faelle.Count(f => f.Modell)}; "
        + $"beobachtet={beobachtet}; Grenzen=[{untergrenze},{obergrenze}]; "
        + $"Fixture-Wahrheit={fixtureWahrheit}; garantierter Treffergewinn={untergrenze > 0}");
}

static int Differenz(Fall f) => (f.Modell ? 1 : 0) - (f.Regel ? 1 : 0);

static void Add(List<Fall> faelle, int anzahl, bool regel, bool modell, bool stoerung, bool beobachtet)
    => faelle.AddRange(Enumerable.Repeat(new Fall(regel, modell, stoerung, beobachtet), anzahl));

readonly record struct Fall(bool Regel, bool Modell, bool Stoerung, bool Beobachtet);
