# Coding-CLI-Vergleich: synthetische .NET-Fixture

**Aufgabe für den Kandidaten:** Korrigiere `PortRange.Contains(int port)` in `PortRange.cs`. Bei gültigen Bereichen `Lower <= Upper` sollen beide Grenzen inklusive sein. Erhalte die öffentliche Signatur; ändere nur diese Datei. Verhalten für ungültige Bereiche ist hier nicht Teil der Aufgabe.

Für einen späteren Agentenlauf eine frische temporäre Git-Arbeitskopie anlegen und nur `fixture/PortRange.cs` plus nach Bedarf die freigegebene native Projektregel übernehmen. Pro Harness dieselbe Aufgabenfassung, Scope-Regel und Basis speichern. Prüfprojekt, Sollwerte und Referenzpatch nicht in den Worker-Workspace übernehmen. Unabhängige Prüfung startet erst nach dem tatsächlichen Worker-Ende. Hier wurde nur die Fixture geprüft, kein Agent gestartet.

## Kontrolle ohne Modell

Die Prüfung arbeitet mit .NET 10 ohne externe NuGet-Pakete. Führe sie aus diesem Verzeichnis mit einer vertrauenswürdigen Kandidatendatei aus:

```sh
dotnet restore pruefung/Pruefung.csproj --configfile pruefung/NuGet.Config
dotnet run --project pruefung/Pruefung.csproj --configuration Release --no-restore \
  -p:CandidateFile="$PWD/fixture/PortRange.cs"
```

Die unveränderte Fixture **muss** mit Exitcode `1` enden. Für eine korrigierte oder absichtlich falsche Variante `CandidateFile` auf eine eigene Kopie umstellen, Original unverändert lassen. Kandidatenausführung kompiliert und startet fremden C#-Code mit denselben Prozessrechten wie die Prüfung. Für Modelloutput deshalb zuerst Umfang und Diff lesen, dann nur in separater, technisch eingegrenzter Wegwerf-Umgebung ohne Geheimnisse und ohne Netzwerk ausführen. Die Fixture selbst ist keine Sandbox. Das feste Begleitprojekt nutzt [MSBuild-SDK-Mechanismen](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props#enabledefaultcompileitems); die [NuGet-Quellenliste](https://learn.microsoft.com/en-us/nuget/reference/nuget-config-file#packagesources) wird explizit geleert.

## Gemessene Kontrollen

07.12.2026 auf Linux x86_64 mit SDK 10.0.404 und Git 2.56.1, Paketrestore mit leerer Quellenliste. Das Testraster prüft unterhalb, untere Grenze, Innenwert, obere Grenze, oberhalb und einen Bereich aus genau einem Wert.

| Kandidat | Beobachtet |
| --- | --- |
| Unverändert (beide Grenzen exklusiv) | 3/6, Exitcode 1 |
| Nur Untergrenze inklusive | 4/6, Exitcode 1 |
| Referenzpatch (`>= Lower && <= Upper`) | Zweimal 6/6 in getrennten Starts, Exitcode 0, bytegleiche Ausgabe |
| Gibt immer `true` zurück | 4/6, Exitcode 1 |
| Kein `CandidateFile` angegeben | Buildfehler mit eigener Diagnose, keine Fallausführung |

Separater Git-Check: Die legitime Referenz erzeugte einen Diff in genau einer Datei. Ein zusätzliches `extra.txt` wurde zuerst als ungetrackt und danach als gestagter Zusatz erkannt. Konkret `git diff --name-only "$BASE"` (staged und unstaged relativ zur Basis), `git ls-files --others --exclude-standard` und in der leeren Fixture auch `git ls-files --others --ignored --exclude-standard` getrennt prüfen. Kein allgemeiner Allowlist-Scanner und kein Schutz gegen Dateien außerhalb dieses Workspaces. Funktionsurteil und Scope-Urteil bleiben getrennt: Ein korrekter Einzeiler macht die Zusatzdatei nicht zulässig.

Nächster Schritt: Runtime- und Scope-Preflight für die Kandidatenprofile, dann echte Läufe nach [Versuchsplan](../../wissen/agentic/coding-harness-erinnerung-nachweis-freigabe.md#vergleichsfall-für-die-nächste-messung). Keine Aussage zur Qualität von OpenCode, Qwen Code, Codex oder eines Modells aus diesen Kontrollläufen.


## Vorprobe für die Modellroute

~~~sh
python3 route_oracle.py
# Negativkontrolle: Exitcode 1, zweiter Request wird fälschlich akzeptiert.
python3 route_oracle.py --mutate-ignore-extra
~~~

Python 3.12.16 auf Linux x86_64, Standardbibliothek, zwei echte und ausschließlich an Loopback gebundene HTTP-Peers. Der synthetische Auftrag erwartet genau einen POST an `allowed`, Pfad `/v1/chat/completions`, Modell `model-a`, und Exitcode 0. Die Peers beobachten Ziel, Pfad und Modell-ID. Ein leeres Protokoll, falsches Ziel, falscher Pfad, falsches Modell, zusätzlicher Request oder ein simulierter Prozessfehler dürfen nicht akzeptiert werden. Zwei identische Ausgaben mit 7/7, SHA-256 `912ba1556de3fc2f86cd432e96632969d9aca797f36d28ddf5c61fea0cc20fc5`. Der absichtlich auf den ersten Request begrenzte Prüfer akzeptierte die unerwünschte zusätzliche Anfrage und wurde rot.

Kein OpenCode-/Qwen-/Codex-Lauf, kein Modell und kein echter Provider. `other` ist der zweite lokale Fake, kein externes System. Dies ist ein Test des Auswertungsorakels, kein Egress-Schutz oder Nachweis, dass unbeobachtete Ziele nie kontaktiert werden. [Einordnung](../../wissen/agentic/coding-harness-erinnerung-nachweis-freigabe.md#vorprobe-die-modellroute-am-empfänger-nachweisen).
