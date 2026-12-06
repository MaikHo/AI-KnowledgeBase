using System.Diagnostics;
using System.Reflection;

var beginn = new DateTimeOffset(2026, 12, 05, 0, 0, 0, TimeSpan.Zero);
var umfang = new Umfang("T-001", 1, "stage_note", "draft-1", "Synthetische Notiz");
if (args.Length == 3 && args[0] is "abbruch" or "wiederholen")
{
    var kind = new Akte(args[1], new FesteUhr(beginn));
    if (args[0] == "abbruch")
        return kind.Vormerken(args[2], umfang, Akte.Worker, () => Environment.Exit(73)) ? 5 : 6;
    return kind.Vormerken(args[2], umfang, Akte.Worker) ? 5 : 0;
}
if (args.Length != 0)
    return 2;

var ordner = Directory.CreateTempSubdirectory("freigaben-labor-");
try
{
    var (a, _, token) = Vorbereiten("scope");
    Prüfe(a.Freigeben(umfang, Akte.Worker, 60) is null, "Worker kann keine Freigabe erteilen");
    foreach (var anders in new[] {
        umfang with { Text = "anderer Text" }, umfang with { Ressource = "draft-2" },
        umfang with { Auftrag = "T-002" }, umfang with { Operation = "publish" } })
        Prüfe(!a.Vormerken(token, anders, Akte.Worker), "veränderter Umfang blockiert");
    Prüfe(!a.Vormerken(token, umfang, Akte.Pruefer), "andere ausführende Identität blockiert");
    Prüfe(a.Befund() == (0, 0), "kein Verbrauch bei falschem Umfang oder falscher Identität");
    Console.WriteLine("PASS Umfang, Ersteller- und Worker-Rollen");

    var (b, _, alt) = Vorbereiten("revision");
    Prüfe(b.Vorschlagen(umfang with { Revision = 2 }), "neue Revision gespeichert");
    Prüfe(!b.Vorschlagen(umfang), "Revision kann nicht zurückfallen");
    Prüfe(b.Freigeben(umfang, Akte.Pruefer, 60) is null, "veraltete Vorschau nicht freigeben");
    Prüfe(!b.Vormerken(alt, umfang, Akte.Worker) && b.Befund() == (0, 0), "alte Freigabe gesperrt");
    Console.WriteLine("PASS veraltete Vorschau und Revisionswechsel");

    var (c, cDatei, ablaufend) = Vorbereiten("ablauf");
    Prüfe(!new Akte(cDatei, new FesteUhr(beginn.AddSeconds(60)))
        .Vormerken(ablaufend, umfang, Akte.Worker), "am Fristende abgelaufen");
    Prüfe(c.Befund() == (0, 0), "abgelaufen ohne Mutation");
    var (d, _, widerruf) = Vorbereiten("widerruf");
    Prüfe(d.Widerrufen(widerruf, Akte.Pruefer) && !d.Vormerken(widerruf, umfang, Akte.Worker)
          && d.Befund() == (0, 0), "Widerruf wirksam");
    Console.WriteLine("PASS Ablaufgrenze und Widerruf");

    var (e, eDatei, gleichzeitig) = Vorbereiten("parallel");
    using (var barrier = new Barrier(2))
    {
        var jobs = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
        {
            if (!barrier.SignalAndWait(TimeSpan.FromSeconds(10)))
                throw new TimeoutException("Testpartner fehlt.");
            return new Akte(eDatei, new FesteUhr(beginn)).Vormerken(gleichzeitig, umfang, Akte.Worker);
        })).ToArray();
        Prüfe((await Task.WhenAll(jobs)).Count(x => x) == 1 && e.Befund() == (1, 1),
              "genau ein konkurrierender Gewinner");
    }
    var zweiteFreigabe = e.Freigeben(umfang, Akte.Pruefer, 60) ?? throw new Exception("Testaufbau");
    Prüfe(!e.Vormerken(zweiteFreigabe, umfang, Akte.Worker) && e.Befund() == (1, 1),
          "gleiches Operations-ID auch mit anderer Freigabe nicht duplizieren");
    Console.WriteLine("PASS konkurrierende Aufrufe und zweite Freigabe für dieselbe Operation");

    var (f, fDatei, einmal) = Vorbereiten("crash");
    Prüfe(Kind("abbruch", fDatei, einmal) == 73 && f.Befund() == (0, 0),
          "Abbruch nach UPDATE rollt Freigabeverbrauch zurück");
    Prüfe(f.Vormerken(einmal, umfang, Akte.Worker) && f.Befund() == (1, 1), "sauberer Wiederanlauf");
    Prüfe(Kind("wiederholen", fDatei, einmal) == 0 && f.Befund() == (1, 1),
          "frischer Prozess kann dieselbe bestätigte Freigabe nicht erneut verbrauchen");
    Console.WriteLine("PASS Prozessabbruch vor Commit, sichere Wiederholung und Sperre nach Commit");

    ToolGrenzePrüfen();
    Console.WriteLine($"Laufzeit {Environment.Version}; SQLite {a.SqliteVersion()}");
    return 0;
}
finally
{
    ordner.Delete(recursive: true);
}

(Akte, string, string) Vorbereiten(string name)
{
    var datei = Path.Combine(ordner.FullName, name + ".sqlite");
    var akte = new Akte(datei, new FesteUhr(beginn));
    akte.Init();
    Prüfe(akte.Vorschlagen(umfang), "Testauftrag vorhanden");
    return (akte, datei, akte.Freigeben(umfang, Akte.Pruefer, 60) ?? throw new Exception("Testfreigabe fehlt"));
}

void ToolGrenzePrüfen()
{
    const string passend = """{"auftrag":"T-001","revision":1}""";
    var tool = new ToolAufruf("notiz_vormerken", passend);
    var (g, datei, freigabe) = Vorbereiten("tool-eingang");
    var abgewiesen = new (ToolAufruf Tool, HostPhase Phase, string? Freigabe, string Erwartet)[]
    {
        (tool, HostPhase.Recherche, freigabe, "tool_nicht_erlaubt"),
        (tool with { Name = "freigeben" }, HostPhase.Vormerken, freigabe, "tool_nicht_erlaubt"),
        (tool with { Argumente = passend + new string(' ', 513) }, HostPhase.Vormerken, freigabe, "zu_gross"),
        (tool with { Argumente = """{"auftrag":"T-001","revision":0,"revision":1}""" },
            HostPhase.Vormerken, freigabe, "ungueltiges_json"),
        (tool with { Argumente = """{"auftrag":"T-001","revision":1,"freigabe":"erfunden"}""" },
            HostPhase.Vormerken, freigabe, "ungueltiges_json"),
        (tool with { Argumente = """{"auftrag":"T-002","revision":1}""" },
            HostPhase.Vormerken, freigabe, "andere_auswahl"),
        (tool with { Argumente = """{"auftrag":"T-001","revision":2}""" },
            HostPhase.Vormerken, freigabe, "andere_auswahl"),
        (tool, HostPhase.Vormerken, null, "keine_freigabe"),
        (tool, HostPhase.Vormerken, "falscher-nachweis", "nicht_vorgemerkt")
    };
    foreach (var fall in abgewiesen)
        Prüfe(ToolEingang.Verarbeiten(fall.Tool, fall.Phase, umfang, fall.Freigabe, g) == fall.Erwartet
              && g.Befund() == (0, 0), $"Tool-Grenze: {fall.Erwartet}");

    var (h, _, alt) = Vorbereiten("tool-veraltete-ansicht");
    Prüfe(h.Vorschlagen(umfang with { Revision = 2 }), "zweite Revision gespeichert");
    Prüfe(ToolEingang.Verarbeiten(tool, HostPhase.Vormerken, umfang, alt, h) == "nicht_vorgemerkt"
          && h.Befund() == (0, 0), "lokal passende args, veraltete Aktenrevision");
    Prüfe(ToolEingang.Verarbeiten(tool, HostPhase.Vormerken, umfang, freigabe, g) == "vorgemerkt",
          "bestätigter Umfang wird vorgemerkt");
    var wiederGeöffnet = new Akte(datei, new FesteUhr(beginn));
    Prüfe(ToolEingang.Verarbeiten(tool, HostPhase.Vormerken, umfang, freigabe, wiederGeöffnet) == "nicht_vorgemerkt"
          && wiederGeöffnet.Befund() == (1, 1)
          && wiederGeöffnet.GespeicherterUmfang(umfang) is { } bytes
          && bytes.AsSpan().SequenceEqual(umfang.Bytes()), "Wiederholung ändert keinen bestätigten Umfang");
    Console.WriteLine($"PASS Tool-Grenze {abgewiesen.Length + 3}/{abgewiesen.Length + 3}: Auswahl, Freigabe und persistente Wirkung");
}

static int Kind(string modus, string datei, string id)
{
    var exe = Environment.ProcessPath ?? throw new InvalidOperationException("Prozesspfad fehlt.");
    var info = new ProcessStartInfo(exe) { UseShellExecute = false };
    if (Path.GetFileNameWithoutExtension(exe) == "dotnet")
        info.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
    foreach (var arg in new[] { modus, datei, id })
        info.ArgumentList.Add(arg);
    using var p = Process.Start(info) ?? throw new InvalidOperationException("Kindprozess fehlt.");
    if (!p.WaitForExit(15000))
    {
        p.Kill(entireProcessTree: true);
        p.WaitForExit();
        throw new TimeoutException("Kindprozess beendet sich nicht.");
    }
    return p.ExitCode;
}

static void Prüfe(bool bedingung, string meldung)
{
    if (!bedingung)
        throw new InvalidOperationException(meldung);
}

sealed class FesteUhr(DateTimeOffset jetzt) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => jetzt;
}
