---
title: "Die .NET-MCP-Servervorlage richtig absichern"
kind: guide
updated: 2027-01-02
tags: [mcp, dotnet, security, authorization]
description: "Die Servervorlage erleichtert das Anlegen eines MCP-Projekts, ersetzt aber keine Endpunkt- und Fachrechteprüfung."
---

# Die .NET-MCP-Servervorlage richtig absichern

## .NET 11: Eine Servervorlage ist keine Zugriffskontrolle

**Quellenstand: 09.12.2026.** [Microsofts .NET-11-Ankündigung vom 10.11.2026](https://devblogs.microsoft.com/dotnet/announcing-dotnet-11/) bestätigt, dass das SDK die Vorlage `mcpserver` bündelt. `dotnet new mcpserver -o MyMcpServer` benötigt damit kein separat installiertes Template-Paket. Das erzeugte Projekt nutzt weiterhin das MCP-C#-SDK. Der [ältere Quickstart](https://learn.microsoft.com/dotnet/ai/quickstarts/build-mcp-server) beschreibt den separaten Installationsweg mit `Microsoft.McpServer.ProjectTemplates`; beide Anleitungen beziehen sich auf unterschiedliche Ausgangslagen. Die Bündelung allein ist kein Grund, eine .NET-10-LTS-Anwendung für einen MCP-Adapter zu migrieren.

| Ebene | Aufgabe | Was sie nicht ersetzt |
|---|---|---|
| SDK-Vorlage | Projekt und Beispiel-Tool erzeugen; per `[McpServerTool]` registrierte Methoden können vorhandene Anwendungsdienste aufrufen. | Auswahl, Eingabeprüfung und fachliche Wirkung des Tools. |
| Streamable HTTP | `MapMcp().RequireAuthorization()` bindet eine ASP.NET-Core-Policy an den MCP-Endpunkt. Ein JWT-Bearer-Handler passt zu JWT Access Tokens; der Server prüft insbesondere, ob das Token für diese Ressource ausgestellt wurde. | OAuth-Discovery und eine Entscheidung pro Tool und Datensatz. |
| OAuth-Discovery | Protected Resource Metadata nennt den zuständigen Autorisierungsserver; der Client holt das Token dort. Die MCP-Spezifikation schreibt keinen Anbieter wie Entra ID vor. | Die Policy des MCP-Servers oder die Rechte im Fachservice. |
| Tool und Daten | Das [C#-SDK dokumentiert Autorisierungsfilter](https://github.com/modelcontextprotocol/csharp-sdk/blob/main/docs/concepts/filters.md) für Tool-Metadaten. Der Anwendungsdienst prüft zusätzlich anhand der authentifizierten Identität, ob die angefragten Daten und die Operation für sie freigegeben sind. | Eine Freigabe allein aus dem vom Modell gelieferten Argument. |

**Einordnung:** Bei einer bestehenden Anwendung kann MCP eine dünne Adapterschicht bleiben: Ein Tool ruft etwa den vorhandenen lesenden Lieferstatus-Dienst auf. Die Fachlogik und Datenberechtigungen bleiben dort; ein gültiges Token allein garantiert noch keinen Zugriff auf die konkrete Bestellung. Belege: [Offizielles ASP.NET-Core-Beispiel für geschütztes MCP](https://github.com/modelcontextprotocol/modelcontextprotocol/blob/main/docs/docs/2026-07-28/tutorials/security/authorization.mdx), [MCP-Autorisierung der Revision 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization). Dieser Nachtrag ist eine Quellenprüfung, kein eigener .NET-11-Build oder OAuth-Interoperabilitätstest. Er ändert nichts an bestehenden STDIO-Proben oder deren Grenzen. [Nachverfolgung](https://github.com/MaikHo/AI-KnowledgeBase/issues/25).

[Zur Übersicht über MCP 2026-07-28](protokoll-2026-07-28.md).

## Mandantenrechte: Das Tool-Argument ist keine Identität

**Quellenstand: 12.12.2026.** Eine vom Modell übergebene Seriennummer ist die Kennung einer angefragten Anlage, keine Berechtigung und keine Mandantenzuordnung. Der HTTP-MCP-Server nimmt die Identität aus der validierten Anfrage. Den zulässigen Mandantenkontext leitet er aus vertrauenswürdigen Claims oder einer serverseitig geprüften Mitgliedschaft ab. Ein Benutzer kann mehrere Mitgliedschaften haben; ein gewünschter Mandant aus der Oberfläche wäre dann eine Auswahl, die der Server erst gegen diese Mitgliedschaften prüft. Tool-Recht und Recht auf die konkrete Anlage sind zwei Prüfungen. Siehe [ressourcenbasierte Autorisierung in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resource-based?view=aspnetcore-10.0).

**Für Freigabe und Tests:** Zugriff auf eine erlaubte Anlage muss funktionieren; unbekannte und fremde Anlagen sollen für den Aufrufer bei Bedarf gleich aussehen und keine geschützten Daten zurückgeben. Gleicher Fehlertext allein reicht nicht: auch Status bzw. MCP-Fehlerobjekt und Antwortinhalt prüfen. Intern kann ein geschütztes Auditprotokoll Gründe unterscheiden. Ein Token mit falscher Audience wird abgelehnt; das eingehende MCP-Token nicht als pauschale Berechtigung an eine andere API weitergeben. Der nachgelagerte Dienst braucht eigene, für ihn ausgestellte und angemessen beschränkte Zugangsdaten. Siehe [MCP Security Best Practices](https://modelcontextprotocol.io/docs/2026-07-28/tutorials/security/security_best_practices#token-passthrough).

Anstoß: [Florian Baders LinkedIn-Beitrag](https://lnkd.in/p/ejcsku5D), dessen Vorschau das Anlagenbeispiel beschreibt. Belegt sind hier die referenzierten Sicherheitsprinzipien, nicht die Implementierung des dort genannten Serviceportals. Keine eigenen Interoperabilitäts- oder Laufzeittests.

Ein [Praxisbeispiel für die Trennung von Entwurf und Aktivierung](relationflow-entwurf-und-aktivierung.md) veranschaulicht, warum der Transport selbst keine fachliche Freigabe belegt.


## Praxisprobe: SQLite-Leseschutz ist keine wirkungsfreie Tool-Ausführung

Ein lesendes MCP-Tool kann seine Daten aus SQLite beziehen. Der Datenbank-Schutz ist sinnvoll, aber er beantwortet eine andere Frage als die Freigabe des Tools oder die Wirkung einer vom Host registrierten Funktion. Ein SQL-SELECT kann eine solche Funktion ausführen, auch wenn der vorbereitete Befehl als read-only klassifiziert ist.

**Ausgeführt am 02.01.2027:** Python 3.12.16/SQLite 3.55.0 und .NET 10/Microsoft.Data.Sqlite 10.0.15/SQLite 3.53.3 unter Linux x64. Drei getrennte temporäre Datenbanken mit den Werten 1 und 2; eine harmlose SQL-Funktion protokolliert ausschließlich ihre Aufrufe in einer In-Memory-Liste. Dieselbe direkte SELECT-Abfrage sowie der SELECT mit Funktion liefern beide Zeilen. Danach versucht der Test ein UPDATE von 2 auf 3. Abschließend werden die Daten aus einer wieder geöffneten Verbindung kontrolliert.

| Profil | Native Datenbankklassifikation (.NET) | Funktionsaufrufe | UPDATE und wieder geöffnete Daten |
| --- | --- | --- | --- |
| ReadWrite | 0 (read/write) | 2 | Erfolg, 1 und 3 |
| ReadWrite + query_only | 0 (read/write) | 2 | SQLITE_READONLY (8), 1 und 2 |
| ReadOnly | 1 (read-only) | 2 | SQLITE_READONLY (8), 1 und 2 |

In .NET liefert die echte native Statement-Prüfung für den SELECT mit registrierter Funktion in allen drei Profilen 1. Das alleinige Vorbereiten führt die Funktion hier noch nicht aus (0 Aufrufe); nach Ausführung sind es 2. Die gemeinsame Python/.NET-Ausgabe war in je drei Wiederholungen byteidentisch; Restore im Locked Mode und .NET-Release-Build ohne Fehler oder Warnungen.

**Quellen und Geltungsbereich:** [SQLite query_only](https://www.sqlite.org/pragma.html#pragma_query_only) schützt vor Datenänderungen, ist aber keine tatsächlich schreibgeschützt geöffnete Datenbank. [sqlite3_db_readonly](https://www.sqlite.org/c3ref/db_readonly.html) prüft den Datenbankmodus; [sqlite3_stmt_readonly](https://sqlite.org/c3ref/stmt_readonly.html) erfasst direkte Änderungen an Datenbankinhalten, nicht beliebige indirekte Wirkungen einer registrierten Funktion. Die Implementierungen der Statement-Prüfung in [3.53.3](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/src/vdbeapi.c#L2029-L2031) und [3.55.0](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/src/vdbeapi.c#L2145-L2147) lesen das vorbereitete readOnly-Flag. Die Öffnungsmodi sind in der [SQLite-URI-Referenz](https://sqlite.org/uri.html) und [Microsoft.Data.Sqlite-Verbindungszeichenfolgen](https://learn.microsoft.com/de-de/dotnet/standard/data/sqlite/connection-strings) beschrieben.

**Empfehlung für einen lesenden Tool-Dienst:** Einen fest ausgewählten, parametrisierten Lesevorgang auf einer gezielt geöffneten Verbindung ausführen. Die vom Host angebotenen SQL-Funktionen auf die benötigten, wirkungsfreien Funktionen beschränken; Nutzereingaben nicht als SQL-Text übernehmen. Die Identität, die erlaubten Datensätze und den fachlichen Wirkungsspielraum unabhängig prüfen. Der [SQLite Authorizer](https://www.sqlite.org/c3ref/set_authorizer.html) kann eine zusätzliche Schranke für SQL-Operationen sein, ersetzt aber keine Fachrechteprüfung. Bei der Abnahme Datenwerte, tatsächlich aufgerufene Funktionen und ausgegebene Referenzen jeweils getrennt beobachten.

[Python- und C#-Reproduktion](../../beispiele/sqlite-readonly-tool-grenze/README.md) mit Sollausgabe. Handbuch [6.2 MCP](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/02_MCP.md) fordert bereits gezielt registrierte Operationen; keine Änderung erforderlich. Keine externe Nebenwirkung, kein Produkt-/MCP-/Modelllauf, keine Aussage über OS-Dateirechte, SQL-Erweiterungen, echte Mandantenisolation, Last oder vollständige SQL-Sandbox.

## Praxisprobe: Ein vorbereitetes Statement ist keine erneute Fachfreigabe

**Befund am 02.01.2027:** Ein SQLite-Authorizer kann die bei der SQL-Vorbereitung angeforderten Operationen zulassen oder verweigern. Er ist jedoch keine erneute Host-Autorisierung bei jeder Ausführung. Wenn der Callback seine Entscheidung aus veränderlichem Anwendungszustand bezieht, kann ein bereits kompiliertes, später erneut genutztes Statement weiterhin lesen, ohne dass derselbe Callback den geänderten Zustand sieht.

Die [kleine Reproduktion](../../beispiele/sqlite-authorizer-prepare/README.md) verwendet nur eine In-Memory-Tabelle t mit einer Zeile id=41. Beim ersten SELECT ist die künstliche Policy erlaubt. Nach vollständigem Lesen setzen wir den vom Authorizer gelesenen Zustand auf abgelehnt, registrieren den Callback aber zunächst nicht neu. Gezählt werden nur SQLITE_READ-Callbacks für t.id. In Python wird der Statement-Cache auf 16 bzw. 0 gesetzt; in C# verwenden wir denselben Microsoft.Data.Sqlite-Command erneut bzw. erstellen einen neuen Command. Beide Programme prüfen nicht nur Status, sondern auch tatsächlichen Datenwert und Callback-Zählung.

| Schritt | Beide tatsächlich beobachteten Profile | Neue Lese-Callbacks |
|---|---|---:|
| Erstes SELECT bei erlaubter Policy | Zeile 41 | 1 |
| Ablehnungszustand, Wiederverwendung des Statements | Zeile 41 | 0 |
| Ablehnungszustand, neue SQL-Zeichenfolge | SQLITE_AUTH (23) | 1 |
| Erneute Registrierung nach abgeschlossener Ausführung, ursprüngliches SELECT | SQLITE_AUTH (23) | 1 |
| Separates Profil ohne Wiederverwendung, identische Abfrage nach Änderung | SQLITE_AUTH (23) | 1 |

**Warum:** Laut [SQLite-API zum Authorizer](https://www.sqlite.org/c3ref/set_authorizer.html) findet diese Prüfung bei der Vorbereitung statt; ein Reprepare innerhalb von sqlite3_step kann erneut Callbacks auslösen. In beiden gepinnten SQLite-Versionen setzt `sqlite3_set_authorizer` die Callback-Referenz und markiert vorbereitete Statements über `sqlite3ExpirePreparedStatements(db, 1)` für erneute Vorbereitung ([3.53.3 auth.c](https://github.com/sqlite/sqlite/blob/92a6c5c3636faa021ecc3be5403a00f50f65eda7/src/auth.c#L70-L84), [3.55.0 auth.c](https://github.com/sqlite/sqlite/blob/65ceee7c97b1ec3db2c2e76a78f3c254abc1d473/src/auth.c#L70-L84)). Das Ändern der eigenen booleschen Variable allein ruft diese Funktion nicht auf. CPython 3.12.16 holt Statements aus einem [Verbindungscache](https://github.com/python/cpython/blob/v3.12.16/Modules/_sqlite/cursor.c#L505-L511); [set_authorizer](https://github.com/python/cpython/blob/v3.12.16/Modules/_sqlite/connection.c#L1511-L1540) ruft hingegen die native Registrierung auf. Die [sqlite3-Dokumentation](https://docs.python.org/3.12/library/sqlite3.html#sqlite3.connect) beschreibt cached_statements. Microsoft.Data.Sqlite 10.0.15 unterscheidet in [GetStatements](https://github.com/dotnet/efcore/blob/v10.0.15/src/Microsoft.Data.Sqlite.Core/SqliteCommand.cs#L314-L320) zwischen neu vorbereiteten und bereits gespeicherten Statements; der verwendete SQLitePCLRaw-Aufruf registriert den Authorizer in dieser Probe auf dem konkreten Handle.

**Konsequenz für den Host:** Eine fachliche Freigabe muss pro Ausführung mit Identität, Operation, erlaubter Ressource und aktuellem Geltungsbereich geprüft werden; auch die Ausgabe benötigt ihren eigenen kontrollierten Übergabepunkt. Verbindungen bzw. vorbereitete Statements nicht ohne definierte Policy-Grenze zwischen unterschiedlich berechtigten Anfragen wiederverwenden. Der beobachtete erneute Registrierungsaufruf nach beendetem Reader ist eine technische Kontrolle für diese Versionen und kein Ersatz für die Fachprüfung oder ein hinreichendes Widerrufsprotokoll. Ein laufender Reader oder bereits übergebene Daten sind andere Lebenszyklusgrenzen.

**Nachweis:** Python 3.12.16 / SQLite 3.55.0 sowie Microsoft.Data.Sqlite 10.0.15 / SQLitePCLRaw 2.1.13 / SQLite 3.53.3, .NET SDK 10.0.404 und Laufzeit 10.0.15, Linux x64. Je drei tatsächliche Läufe mit identischer Sollausgabe, Locked Restore und Release-Build. Handbuch [6.5 Datenbanken](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/05_Datenbanken.md) und [6.6 Berechtigungen](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/06_Berechtigungen.md) verlangen bereits gezielte Abfragen und aktions-/ressourcenbezogene Policy-Prüfung; kein Widerspruch. Nicht untersucht: nebenläufiger Widerruf, bereits laufender Cursor, Pooling, Schemaänderungen, andere Datenbankversionen, externe Wirkungen, Produkt-, Mandanten-, Modell- oder MCP-Abnahme. [Issue #161](https://github.com/MaikHo/AI-KnowledgeBase/issues/161).
