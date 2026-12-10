# Laufprotokoll: Eine verlorene Antwort ist noch kein Erfolg

Dieses Labor prüft die [Zähler aus der Ausführungsnotiz](../../wissen/agentic/workflow-checkpoints.md#quellenprobe-ausführungsprotokoll-vom-zeitplan-trennen) mit synthetischen Kandidaten und einer echten temporären SQLite-Datei. Ein provozierter Fehler nach dem Commit lässt den Ergebniszähler zunächst offen. Ein frischer Lesezugriff prüft den fachlichen Schlüssel und den Ursprung der Quittung, ohne noch einmal zu schreiben.

```sh
python3 beispiele/laufprotokoll-abnahme/probe.py
```

Keine Zusatzpakete, kein Modell und kein Netzwerk. Am 09.12.2026 unter Linux mit Python 3.12.16 und SQLite 3.53.1 in zwei frischen Läufen geprüft, einmal mit `-I`, einmal mit `-I -O`. Beide Ausgaben waren identisch; ein falsch zugeordneter Lauf bleibt ungeklärt, ein wiederholtes Abgleichen erhöht den bestätigten Wert nicht.

| Synthetisches Zustandsbild | Quellen geprüft | Quellfehler | Erkannt | Vorhanden | Übernommen | Ungeklärt |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Zwei erreichbare Quellen mit einem Duplikat, eine Quelle ausgefallen | 2 | 1 | 3 | 2 | 1 | 0 |
| Bereits bestätigter Schlüssel wird erneut geliefert | 1 | 0 | 1 | 1 | 0 | 0 |
| Antwort nach dem Commit fehlt | 1 | 0 | 1 | 0 | 0 | 1 |
| Derselbe Lauf nach unabhängiger Rücklesung | 1 | 0 | 1 | 0 | 1 | 0 |
| Nur die Quelle ist ausgefallen | 0 | 1 | 0 | 0 | 0 | 0 |
| Die Quelle ist erreichbar, aber leer | 1 | 0 | 0 | 0 | 0 | 0 |

**Für die eigene Implementierung:** Eine Wiederzustellung bekommt nicht automatisch den Status eines neuen fachlichen Auftrags. Bewahre die stabile Auftrags-ID getrennt von der ID des Versuchs auf. Wie die Rücklesung dem ursprünglichen Versuch zugeordnet wird, muss das Zielsystem selbst belegen können; die Protokollzeile allein reicht nicht. Eine getrennte [C#-Folgeprobe](#gegenprobe-in-c-kestrel-und-httpclient) prüft den HTTP-Fall.

**Grenze:** Der Versuch benutzt getrennte SQLite-Verbindungen, aber keine parallelen Worker, keine echte HTTP-Störung und keinen Prozessabsturz. Die Quellen sind Testdaten, die Zähler keine Verfügbarkeits- oder Durchsatzmessung. Das Labor prüft weder eine produktive Idempotenzgarantie noch die Persistenz des Ausführungsprotokolls selbst.

Quellen: [SQLite UPSERT](https://www.sqlite.org/lang_upsert.html), [OpenTelemetry-Logdatenmodell v1.63.0](https://github.com/open-telemetry/opentelemetry-specification/blob/v1.63.0/specification/logs/data-model.md), [Technisches Handbuch, Kapitel 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md). Die Spezifikation trennt Zeitpunkte; sie bestätigt keine fachliche Wirkung. Das Handbuch trennt Checkpoint und Zielabgleich, seine SQLite-Demo prüft keine externen Aufrufe.

## Folgeprobe: Ein echter HTTP-Verbindungsabbruch

```sh
python3 -I beispiele/laufprotokoll-abnahme/probe_http.py
```

Der zweite Versuch nutzt einen lokalen HTTP-Server auf `127.0.0.1`, separate HTTP-Anfragen und SQLite. Er beendet einmal die Antwortverbindung **vor** dem SQLite-Schreiben und einmal **nach** dem Commit, jeweils bevor ein HTTP-Status beim Client ankommt. Der Client beobachtet in beiden Fällen dieselbe Ausnahme (`RemoteDisconnected`) und lässt die Zielwirkung zunächst ungeklärt.

| Situation | Was zählt? |
| --- | --- |
| Erstes Schreiben mit bestätigter Neuanlage | Übernommen. |
| Derselbe Schlüssel aus einem zweiten Lauf | Bereits vorhanden; Ursprung bleibt der erste Lauf. |
| Verbindungsabbruch nach Commit | Ungeklärt, bis eine getrennte Leseanfrage genau den Schlüssel und den ursprünglichen Lauf nachweist. |
| Verbindungsabbruch vor Commit | Beim Abgleich fehlt die Quittung. Dieser Adapter schreibt nicht auf Verdacht erneut. |
| Quittung existiert, gehört aber zu einem anderen Lauf | Keine Bestätigung für den betroffenen Lauf. |

Am 10.12.2026 unter Linux mit Python 3.12.16 und SQLite 3.53.1 zweimal in getrennten Prozessen ausgeführt (`-I` und `-I -O`): je zehn Prüfungen, gleiche Ausgabe. Vier beabsichtigte POST-Anfragen führten zu zwei Datenbankzeilen; die Rücklesung erzeugte keinen weiteren POST. Der [HTTP-Standard zu Idempotenz](https://www.rfc-editor.org/rfc/rfc9110#section-9.2.2) unterscheidet automatische Wiederholungen von bekannt idempotenten Operationen. In dieser Probe stammt die Entduplizierung ausdrücklich vom fachlichen Datenbankschlüssel, nicht von POST.

**Grenze:** Ein absichtlich geschlossener Loopback-Socket ist kein Produktionsproxy, kein Read-Timeout und kein Prozessabsturz. Ein 404 beweist bei fremden Diensten nicht allgemein, dass eine Wirkung ausblieb: Autorisierung, Replikationsverzug und Antwortvertrag sind gesondert zu prüfen. Keine Parallel-Worker und keine Erhebung gegen Drittanbieter. Die .NET-Variante ist separat beschrieben. Für PostgreSQL trennt der [Standby-Abnahmeplan](../../wissen/dotnet/postgresql-quittung-primary-replikat.md) einen fehlenden Treffer bei Replikationsverzug vom bestätigten Zielzustand; dieser Plan wurde hier nicht ausgeführt.

## Gegenprobe in C#: Kestrel und HttpClient

```sh
dotnet restore beispiele/laufprotokoll-abnahme/csharp-http --locked-mode
dotnet build beispiele/laufprotokoll-abnahme/csharp-http -c Release --no-restore
dotnet beispiele/laufprotokoll-abnahme/csharp-http/bin/Release/net10.0/HttpReceiptProbe.dll
```

[Quellcode](csharp-http/Program.cs) und [NuGet-Lockdatei](csharp-http/packages.lock.json). Ausgeführt am 10.12.2026 auf Linux x64 mit SDK 10.0.404, `Microsoft.Data.Sqlite` 10.0.15 und SQLite 3.53.3. Locked Restore, Release-Build und zwei getrennte Programmläufe waren erfolgreich. Beide Läufe meldeten je zehn bestandene Prüfungen, dieselbe Ausgabe, vier empfangene POSTs und genau zwei Datenbankzeilen. Dieselben fachlichen Fälle wie in Python, aber **kein identischer Transport**: Kestrel bricht ab, nachdem es ein synthetisches Request-Byte gelesen hat; Python schließt die Ausgabehälfte der Verbindung bei leerem Request.

- **Fehlgeschlagener Ansatz:** Nur die äußeren Kategorien `ResponseEnded` und `ConnectionError` zu behandeln, reichte auf diesem Linux-Setup nicht. Der erste Lauf brach bei `HttpRequestException` mit einem verschachtelten Socketfehler ab. Der enge Testadapter erkennt zusätzlich `IOException → SocketException(ConnectionReset)`, ohne unbekannte Fehler pauschal zu verschlucken.
- **Gemessene Unterscheidbarkeit:** Vor und nach Commit beobachtete der Client jeweils `HttpRequestError.Unknown / SocketError.ConnectionReset`. Der Fehlercode verrät den fachlichen Zustand nicht. Erst eine getrennte Leseanfrage entscheidet, ob die Quittung für genau diesen Lauf vorhanden ist. Die Leseprobe löste keinen neuen POST aus; dieser Befund gilt für diesen Prüfsatz, nicht als allgemeines Versprechen von HttpClient über Retries.
- **Nicht geprüft:** HTTP/2 oder HTTP/3, Makro-Retries, Lesen über Replikate, Last, Drittanbieter, Prozessabsturz, Nicht-Linux und produktive Wiederholgarantien. Ein fehlender Eintrag ist nur in diesem lokal festgelegten Vertrag aussagekräftig. Modellentscheidungen sind an diesem Vorgang nicht beteiligt.

Technische Primärquellen: [Microsoft: Kategorien von HttpRequestError](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httprequesterror?view=net-10.0), [RFC 9110 §9.2.2](https://www.rfc-editor.org/rfc/rfc9110#section-9.2.2), [SQLite UPSERT](https://www.sqlite.org/lang_upsert.html).
