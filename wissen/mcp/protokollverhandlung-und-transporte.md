---
title: "MCP-Protokollverhandlung über STDIO und HTTP"
kind: guide
updated: 2026-12-29
tags: [mcp, transport, dotnet, testing]
description: "Zwei reproduzierte Matrizen prüfen MCP-Revisionspins über STDIO sowie HTTP-Session-Modi."
---

# MCP-Protokollverhandlung über STDIO und HTTP

Ein funktionierender Transport ist noch kein Beleg für die gewünschte MCP-Protokollrevision. Die STDIO- und HTTP-Proben messen bewusst verschiedene Mechanismen.

## Praxisprobe: Dasselbe Tool in zwei Protokollgenerationen

**Frage:** Kann eine Host-Migration das fachliche Tool unverändert lassen und die Protokollpolicy bewusst setzen? [MCP 2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/basic/lifecycle) startet mit `initialize` und `notifications/initialized`, [MCP 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/versioning) sendet Versionsmetadaten pro Anfrage. Im [C# SDK 2.4.1](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.4.1/src/ModelContextProtocol.Core/Server/McpServerOptions.cs#L33-L55) ist eine gesetzte `ProtocolVersion` ein Pin; `null` unterstützt beide Generationen. Der Begriff „modern“ bezeichnet hier die gewählte Protokollrevision 2026-07-28, keine Aussage über spätere Versionen.

**Ausgeführt:** Linux x64, .NET SDK 10.0.404, Python 3.12.16, `ModelContextProtocol.Core` 2.4.1, gleiche C#-Toolimplementierung und derselbe Raw-JSON-RPC-Treiber auf echten STDIO-Pipes. Jeder Fall startet einen neuen Kindprozess in einem leeren temporären Verzeichnis. Der neuere Client beginnt direkt mit `tools/list` inklusive `_meta`; der Legacy-Client führt den Handshake aus und verwendet anschließend denselben fachlichen Auftrag. Kein Port, Modell oder externes Ziel.

| Serverpolicy | Client 2025-11-25 | Client 2026-07-28 |
| --- | --- | --- |
| Gepinnt auf 2025-11-25 | Handshake und Tool erfolgreich | Protokollfehler `-32022` beim ersten Request |
| Gepinnt auf 2026-07-28 | Protokollfehler `-32022` bei `initialize` | Tool ohne Handshake erfolgreich |
| Dual-era explizit aktiviert (`null`) | Handshake und Tool erfolgreich | Tool ohne Handshake erfolgreich |

In allen **vier kompatiblen Paaren** war das angekündigte Tool-Schema strukturell identisch; gültiger Aufruf lieferte `fixture-ok`, ein zusätzlicher Schlüssel ergab `isError: true`. Beide inkompatiblen Paare scheiterten vor dem Tool. Beide finalen Läufe waren bytegleich, [Messdaten](../../beispiele/mcp-werkzeugvertrag/protokollmatrix-erwartet.json), SHA-256 `9c8d179816540c584013ed896efda4e228fa075079695d112ecbf164cfd93ac5`. **Rote Kontrolle:** Modernen Pin im lokalen Labor auf `null` setzen. Der Legacy-Handshake kam dann durch und die Matrix scheiterte am erwarteten Protokollfehler. Nach sauberem Neubau blieb auch die ursprüngliche Modern-only-Werkzeugprobe bytegleich.

**Konsequenz:** Protokollpolicy ausdrücklich konfigurieren und die beabsichtigte Ablehnung **ebenso** testen wie die kompatiblen Paare. Ein vom Client gewünschter Fallback darf nicht unbemerkt die Hostpolicy aufweichen. Wenn ältere Clients unterstützt werden sollen, denselben fachlichen Test in beiden Modi ausführen, statt Fachlogik oder Rechte zu duplizieren. Das Labor prüft getrennte neue Verbindungen mit einer SDK-Version, keinen Generationswechsel auf derselben Pipe, kein HTTP/SSO und keine Interoperabilität mit realen Fremdclients. Es ergänzt die Diagnose in [Handbuch Kap. 6.2](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/02_MCP.md); keine Handbuchänderung erforderlich.

```sh
cd beispiele/mcp-werkzeugvertrag
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
python3 protokollmatrix.py "$(command -v dotnet)" > matrix.json
diff -u protokollmatrix-erwartet.json matrix.json
```

## STDIO im Wetterbeispiel: Lokal ist der erste Verbindungsabschnitt

**Quellenprüfung, 12.12.2026:** Das [MCP-Servertutorial 2026-07-28](https://modelcontextprotocol.io/docs/2026-07-28/develop/build-server) startet den MCP-Server lokal über Standard-Ein- und -Ausgabe. Das gezeigte Fachwerkzeug fragt seinerseits die öffentliche Wetter-API unter `api.weather.gov` ab. Das [separate Clienttutorial](https://modelcontextprotocol.io/docs/2026-07-28/develop/build-client) sendet Anfrage und Werkzeugbeschreibungen an Claude; nach einem Toolaufruf gehen auch dessen Ergebnisse zurück an Claude. Das ist der konkrete Datenweg dieses Tutorials, keine MCP-Anforderung an den Modellanbieter.

| Verbindungsabschnitt | Was im Beispiel passiert |
| --- | --- |
| Host mit MCP-Client → lokaler MCP-Server | MCP-Anfragen und Antworten über die Pipes eines Kindprozesses. |
| Lokaler MCP-Server → Wetterdienst | Das Werkzeug stellt eigene HTTPS-Anfragen. Sie laufen nicht über die MCP-Pipes. |
| Host → Modellanbieter | Der Host sendet Modellanfragen und bindet bei Bedarf Toolantworten ein. |

Python wählt im Servertutorial den Transport mit `mcp.run(transport="stdio")`; C# mit `WithStdioServerTransport()`. In beiden Fassungen gilt: Aus einem lokalen Prozess folgt weder Offlinebetrieb noch lokale Modellverarbeitung. Für die Abnahme jeden Abschnitt getrennt mit Ziel, Daten und zulässiger Verarbeitung dokumentieren. Die lokalen Laborproben oben und unten verwenden weder den Wetterdienst noch Claude; der Tutorial-Ablauf wurde hier nur anhand der Quellen geprüft.

### Ein Lesezugriff vom Host bis zur Fach-API

Das vereinfachte Beispiel zeigt einen Wetterabruf. Der Host prüft, ob der Aufruf und der Datenweg zulässig sind. Der MCP-Client führt den zugelassenen Werkzeugaufruf aus. Der Server liest die Wetter-API über HTTPS; die Ergebnisse gehen über den MCP-Client an den Host zurück. Nur wenn die Anwendung das Ergebnis für eine Modellantwort verwenden soll und die Weitergabe erlaubt ist, sendet der Host es ans Modell. Die Ablehnung am Host verhindert in diesem Pfad den Toolaufruf.

```mermaid
---
config:
  sequence:
    mirrorActors: false
    diagramMarginX: 6
    actorMargin: 3
    boxMargin: 5
    width: 43
---
sequenceDiagram
    participant H as Host
    participant C as Client
    participant S as Server
    participant A as API
    participant M as Modell
    alt Erlaubt
        H->>C: Auftrag
        C->>S: STDIO
        S->>A: HTTPS
        A-->>S: Daten
        S-->>C: Daten
        C-->>H: Daten
        opt Modell erlaubt
            H->>M: Daten
            M-->>H: Antwort
        end
    else Abgelehnt
        H->>H: Stopp
    end
```

Der MCP-Client gehört zum Host; der Server greift separat auf die Fach-API zu. Der Host zeigt das Werkzeugergebnis direkt an oder lässt es als Modellantwort aufbereiten, wenn die Weitergabe erlaubt ist.

Der [TypeScript-v2-Client](https://ts.sdk.modelcontextprotocol.io/v2/get-started/first-client.html#call-a-tool) demonstriert einen direkten Toolaufruf ohne Modell. Der eingezeichnete Modellpfad ist eine zusätzliche Hostfunktion, wie im oben verlinkten Clienttutorial. Der Ablauf lässt Protokollaufbau und optionale Modellauswahl vor dem Toolaufruf weg. Die [Tool-Spezifikation](https://modelcontextprotocol.io/specification/2026-07-28/server/tools#user-interaction-model) empfiehlt menschliche Eingriffsmöglichkeiten, legt aber kein bestimmtes UI-Muster fest. Unser Beispiel platziert die Freigabe deshalb als Host-Entscheidung, nicht als MCP-Nachricht.

**Wann lohnt MCP?** Wenn nur eine Anwendung dieselbe Fach-API nutzt, ist ein direkter, typisierter API-Client oft der kürzere Weg. Wenn mehrere geeignete Hosts dieselbe begrenzte Fachfunktion nutzen sollen, kann ein MCP-Adapter einen gemeinsamen Tool-Vertrag bereitstellen. In beiden Fällen muss der Zugriff auf die Daten am zuständigen System abgegrenzt werden; der Host prüft separat Aufruf und Weitergabe. Ein MCP-Schema beschreibt Eingaben, vergibt aber keine Rechte. Für den Einstieg genügt ein lesendes Werkzeug ohne neue Dienste.

**Hinweis aus der Spezifikation (geprüft 13.12.2026):** `readOnlyHint` ist eine Werkzeugannotation, keine Zugriffsbeschränkung. Die [Schema-Referenz der Revision 2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/schema#toolannotations) beschreibt ihn als Hinweis auf lesendes Verhalten; die [Werkzeug-Spezifikation 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/server/tools#tool) verlangt, Annotationen nicht vertrauenswürdiger Server als unvertrauenswürdig zu behandeln. Für den Wetter-Lesezugriff sind daher der erlaubte Aufruf, der externe API-Zugriff und die Weitergabe des Ergebnisses getrennt zu prüfen. Aus dem Hinweis allein folgt keine Freigabe.

**Ein Werkzeug in der Liste ist keine Freigabe für einen konkreten Datensatz.** [Anand Singhs Vergleich mit USB-C](https://www.linkedin.com/posts/anandsinghciso_everyone-is-talking-about-mcp-very-few-people-share-7537465463979622400-xtVG/) erklärt den gemeinsamen Anschluss. Die [MCP-Tool-Spezifikation vom 28.07.2026](https://modelcontextprotocol.io/specification/2026-07-28/server/tools) trennt dabei Erkundung (`tools/list`) und Ausführung (`tools/call`); die Liste darf bereits nach den Berechtigungen der Anfrage eingeschränkt sein. Trotzdem muss beim Aufruf die konkrete Datenfreigabe geprüft werden. Beispiel: Ein Host sieht das Werkzeug „Projektnotiz lesen“. Bei einem erlaubten Projekt liefert es die Notiz, bei einem fremden Projekt muss der Zugriff auf die Daten scheitern, auch wenn Werkzeugname und Eingabeschema unverändert sind. Dieselbe Gegenprobe gilt für den direkten API-Aufruf. Die Schnittstelle beschreibt, wie der Aufruf aussieht, nicht wer welche Notiz lesen darf. Quellenprüfung und Prüfvorschlag, kein Laufzeittest.

## Sampling: Ein lokaler MCP-Transport sagt nichts über den Modellort

Beim optionalen **MCP-Sampling** bittet ein Server den Client um eine Modellantwort. Im Wetterbeispiel oben ist das anders: Dort verwendet der Host das Wetterergebnis für seine eigene Modellantwort. Für beide Varianten gilt: Ein `stdio`-Server kann lokal laufen, während die Modellverarbeitung woanders stattfindet. Für den Datenschutz zählt der tatsächlich konfigurierte Datenweg, nicht der Ort des MCP-Prozesses.

- [Revision 2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/client/sampling): Der Client meldet Sampling bei der Initialisierung an; Werkzeugnutzung im Sampling benötigt die separate Fähigkeit `sampling.tools`. Der Server stellt die Anfrage `sampling/createMessage`, die Modellauswahl bleibt auf Clientseite.
- [Revision 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/client/sampling): Die Fähigkeit wird pro Anfrage in den Client-Metadaten angegeben. Benötigt der Server Sampling, liefert er dazu ein `InputRequiredResult`; der Client kann das Ergebnis bei der Wiederholung der ursprünglichen Anfrage mitsenden. Sampling ist in dieser Revision **deprecated**, nicht entfernt. Die Spezifikation rät neuen Implementierungen davon ab.

**Entwurfsregel:** Wenn der Host nur Wetterdaten braucht, reicht ein lesendes Tool ohne Sampling. Braucht eine ältere Integration Sampling, dokumentiere separat, welche Daten zum Modell gelangen dürfen und wer das entscheidet. Wird stattdessen eine Modell-API direkt eingebunden, muss dieselbe Datenfreigabe am neuen Aufrufort geregelt werden. Ein möglicher Abnahmetest: Ein lokaler Fake-Server liefert einen synthetischen Wetterwert. Einmal erlaubt der Host nur lokale Verarbeitung, einmal auch einen ausdrücklich freigegebenen Modellweg. Der Test zählt die Modellaufrufe und prüft das übergebene Feldset, nicht bloß den MCP-Transport.

Quellenprüfung am 14.12.2026 für [#95](https://github.com/MaikHo/AI-KnowledgeBase/issues/95); kein SDK- oder Laufzeittest.

## HTTP-Praxisprobe: Automatische Verbindung kann die Revision wechseln

**Frage:** Dieselbe URL und ein erfolgreicher Toolaufruf beweisen nicht, dass die beabsichtigte MCP-Revision benutzt wird. Wie wirken sich die HTTP-Session-Policy des Servers und der Versionspin des Clients gemeinsam aus?

**Gemessen am 08.12.2026:** [Ausführbare Matrix](../../beispiele/mcp-http-session-matrix/Program.cs) mit SDK 10.0.404, Linux x64, gelocktem `ModelContextProtocol.AspNetCore` 2.4.1 (auch überprüfter stabiler [Upstream-Stand](https://github.com/modelcontextprotocol/csharp-sdk/releases/tag/v2.4.1)). Echter Kestrel-Loopback ohne TLS, Proxy, Weiterleitungen oder externen Dienst. Alle Zeilen verwenden dasselbe feste, lesende Tool. Pro Modus drei SDK-Clientprofile, ohne expliziten Protokollpin am Server. In erfolgreichen Fällen prüfen wir verhandelte Version, sichtbare Client-Session-ID und exakte Toolantwort `fixture-ok`.

| C#-SDK-Servermodus | Client fest 2025-11-25 | Client fest 2026-07-28 | Client ohne Versionspin |
| --- | --- | --- | --- |
| `Stateless` | 2025-11-25, keine Session-ID | 2026-07-28, keine Session-ID | 2026-07-28, keine Session-ID |
| `Stateful` | 2025-11-25, Session-ID vorhanden | vom SDK abgelehnt | 2025-11-25, Session-ID vorhanden |
| `StatefulForInitializeClients` | 2025-11-25, Session-ID vorhanden | 2026-07-28, keine Session-ID | 2026-07-28, keine Session-ID |

**Nachweis:** Strenger Locked Restore mit transitivem Audit und Release Build ohne Warnungen; zwei Läufe und Kontrolllauf nach sauberem Neuaufbau bytegleich zu [`erwartet.txt`](../../beispiele/mcp-http-session-matrix/erwartet.txt) (SHA-256 `89008c355b136818e19f48ba8a866c1f0db9e65cce93c1ae1d65fad04432e85a`). Negativkontrolle: Hybrid-Modus testweise durch `Stateful` ersetzen; der gepinnte moderne Client scheitert. Wir beobachten die SDK-Ablehnung, nicht den rohen HTTP-Fehlercode. Dies ist ein Test beider Seiten **desselben** SDKs, keine Fremdclient-Interoperabilität und kein Nachweis zu Authentisierung, SSE-Abbruch, Proxybetrieb oder Durchsatz.

```sh
cd beispiele/mcp-http-session-matrix
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet bin/Release/net10.0/Probe.dll > beobachtet.txt
diff -u erwartet.txt beobachtet.txt
```

**Konsequenz:** Verhandelte Revision und Session-Policy als sichtbares Integrationsergebnis erfassen. Bei verbindlicher moderner Revision den Client pinnen und eine Ablehnung als Konfigurationsfehler behandeln; automatischen Fallback nur bewusst erlauben. Wenn genau die ältere Session-Funktionalität und zugleich moderne Anfragen nötig sind, den Hybridmodus separat prüfen. Auch dann dürfen Projektzustand, Rechte und Freigaben nicht in einer Http-Session aufgehen. Der fehlende GET-Stream und die neue Rolle von POST für moderne Anfragen stehen in der [Transportspezifikation 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/streamable-http); das konkrete Modusverhalten im [C# SDK 2.4.1](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.4.1/src/ModelContextProtocol.AspNetCore/HttpServerSessionMode.cs). Das ergänzt [Handbuch Kap. 6.2](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/02_MCP.md) um die gemessene Betriebsoption für Alt- und Neuanfragen auf demselben Endpunkt.

### Praxisprobe: Ein gecachter Versionsheader kann den Legacy-Handshake stören

**Befund, 29.12.2026:** Die HTTP-Matrix oben zeigt, dass eine automatische Auswahl die Revision wechseln kann. Beim Wechsel muss aber auch der Transportzustand passen. Der [Legacy-HTTP-Vertrag 2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports#protocol-version-header) fordert den ausgehandelten Versionsheader für nachfolgende HTTP-Requests. Der [moderne Vertrag 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/versioning) verwendet die Versionsmetadaten pro Anfrage und auf HTTP den entsprechenden Header.

Im C# SDK [2.4.1 am Commit 668a3f81](https://github.com/modelcontextprotocol/csharp-sdk/blob/668a3f817e379f3b74353328ea75b9ac476c56eb/src/ModelContextProtocol.Core/Client/StreamableHttpClientSessionTransport.cs#L148-L163) kann ein vorheriger `server/discover` die moderne Revision im Transport speichern. Meldet dieser Server nur die frühere Revision zurück und der Client wechselt zu `initialize`, bleibt der alte Header möglich, obwohl der JSON-Body die Legacy-Revision enthält. [2.5.0 am Commit 4e4544d1](https://github.com/modelcontextprotocol/csharp-sdk/blob/4e4544d127659e0966aeaa404c12932cc0e1572f/src/ModelContextProtocol.Core/Client/StreamableHttpClientSessionTransport.cs#L149-L165) verwirft den Cache vor `initialize`. Die [Originalregression zu #2050](https://github.com/modelcontextprotocol/csharp-sdk/blob/4e4544d127659e0966aeaa404c12932cc0e1572f/tests/ModelContextProtocol.Tests/Client/July2026ProtocolFallbackTests.cs#L552-L629) akzeptiert im Handshake einen fehlenden oder übereinstimmenden Header.

**Eigene SDK-Laufzeitprobe:** Linux x64, .NET SDK 10.0.404, zwei separat gelockte `ModelContextProtocol.Core`-Pakete 2.4.1 und 2.5.0. Ein eigener `HttpMessageHandler` fängt die tatsächlich vom SDK erzeugten HTTP-Requests im Speicher ab, antwortet auf Discovery mit ausschließlich 2025-11-25 und prüft beim Initialize den Header gegen den Body. Er hat zwei bewusst unterschiedliche Testpolicies: strikt lehnt einen vorhandenen widersprüchlichen Header mit 400 und JSON-RPC-Fehler ab; tolerant akzeptiert ihn. Je Fall ein neuer Client. Das ist keine Behauptung, dass alle Server die strikte Testpolicy implementieren.

| SDK / Clientprofil | Discovery | Initialize Header | Initialize Body | Verbindungsresultat |
| --- | --- | --- | --- | --- |
| 2.4.1, automatisch, strikt | 1 | 2026-07-28 | 2025-11-25 | abgelehnt (McpProtocolException) |
| 2.4.1, automatisch, tolerant | 1 | 2026-07-28 | 2025-11-25 | 2025-11-25 |
| 2.4.1, Legacy-Pin, strikt | 0 | fehlt | 2025-11-25 | 2025-11-25 |
| 2.5.0, automatisch, strikt | 1 | fehlt | 2025-11-25 | 2025-11-25 |
| 2.5.0, automatisch, tolerant | 1 | fehlt | 2025-11-25 | 2025-11-25 |
| 2.5.0, Legacy-Pin, strikt | 0 | fehlt | 2025-11-25 | 2025-11-25 |

Alle sechs erwarteten Abläufe wurden zweimal geprüft; die alte strikte Ablehnung ist eine absichtliche Negativkontrolle. Gelockter Restore mit transitivem Audit und Release-Build ohne Warnungen. [Code, Lockfiles, Sollausgabe und Startbefehle](../../beispiele/mcp-fallback-versionheader/README.md).

**Konsequenz:** Erfolgreiches Verbinden mit einem toleranten Testserver reicht nicht als Transportabnahme. Bei einer Migration die tatsächliche Abfolge (Discovery, Handshake, ausgehandelte Revision), Header und Body sowie die Reaktion auf einen Widerspruch prüfen. Der explizite Legacy-Pin ist eine geprüfte alternative Konfiguration, keine Empfehlung, eine vorgeschriebene moderne Revision stillschweigend herabzusetzen. Der Versuch nutzt echte SDK-Logik mit künstlichem HTTP-Gegenüber ohne TCP, TLS, Proxy, Modell, Fachwerkzeug oder produktive Daten. Die echte Kestrel-Matrix oben ist ein anderer Nachweis; aus diesem Versuch folgt keine Interoperabilitätsgarantie für Fremdserver.

## Praxisprobe: Ein Read ist kein STDIO-Frame

**Quellenprüfung, 23.12.2026:** Die [MCP-Transportübersicht 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports) verlangt UTF-8 für JSON-RPC, der [STDIO-Transport](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/stdio) grenzt Nachrichten durch Zeilenwechsel ab. Auch der [ältere STDIO-Vertrag 2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports#stdio) trennt Nachrichten und Logausgabe. Die Grenzen eines Reads aus einer Pipe sind dagegen nicht Teil des Nachrichtenformats. Sowohl [Python 3.12 Binary I/O](https://docs.python.org/3.12/library/io.html#io.BufferedIOBase.read) als auch [.NET 10 Stream.Read](https://learn.microsoft.com/en-us/dotnet/api/system.io.stream.read?view=net-10.0) erlauben unterschiedlich große gelesene Blöcke. Ein mehrbytekodiertes Zeichen kann zwischen zwei Reads liegen; ein anderer Read kann mehrere Nachrichten enthalten.

Eine fehlerhafte Implementierung decodiert den ganzen Read als Text, bevor sie irgendeinen darin enthaltenen Frame weitergibt. Ist lediglich der zweite Frame ungültig, kann dadurch auch der erste, vollständige und gültige Frame verloren gehen. Eine andere Grenze: Decodiert sie einen einzelnen, mitten im Zeichen endenden Read, kann sie eine gültige Nachricht falsch ablehnen.

**Eigene synthetische Probe:** CPython 3.12.16, [ausführbares Skript](../../beispiele/mcp-stdio-framing/frame_probe.py), acht Unittest-Fälle zweimal erfolgreich. Der Treiber zerlegt feste JSON-RPC-Bytes deterministisch an jeder möglichen Zweiblockgrenze sowie einzeln byteweise. Er nutzt keine OS-Pipe, keinen SDK-Parser, kein Modell und keine Fachaktion. Die Schlechtimplementierung dient ausschließlich als Negativkontrolle.

| Prüffall | Beobachtetes Ergebnis |
| --- | --- |
| Ein gültiger und ein ungültiger Frame im selben gelesenen Block, Negativkontrolle | Strikte Blockdecodierung wirft vor der Übergabe des gültigen Präfixes eine Ausnahme. |
| Gültiger Frame vor ungültigem Frame, jede mögliche Blocktrennung | Der vollständige gültige Frame wird zuerst an den Aufrufer übergeben; der ungültige scheitert, der Iterator endet. |
| Ungültiger Frame vor gültigem Frame im selben Block | Der Beispieliterator beendet sich beim Fehler; keine spätere Nachricht übergeben. |
| UTF-8-Zeichen über Blockgrenzen, gültiges U+FFFD | Vollständige Frames erhalten mehrbyteige Zeichen und absichtlich gültiges U+FFFD. Blockdecodierung kann dagegen an einer geteilten Sequenz scheitern. |
| Frame-Limit inklusive optionalem CR vor LF, unvollständiges Ende und defekte UTF-8-Sequenz vor LF | Exakt zulässige Bytes akzeptiert; Überlimit und unvollständiger Frame abgelehnt. |

Das Labor setzt ausdrücklich eine lokale Fail-fast-Policy und ein Byte-Limit, das den abschließenden LF-Trenner nicht zählt (optionales CR wird mitgezählt und anschließend entfernt). Es testet die UTF-8-/Framing-Grenze, nicht die Vollständigkeit des JSON-RPC-Vertrags. Nach der Decodierung muss ein eigener Parser Form, Größe, Schema und Berechtigung prüfen. Python kann vollständige Framebytes mit `payload.decode("utf-8", errors="strict")` prüfen. Entsprechend stellt .NET eine explizit strikte Decodierung bereit:

```csharp
using System.Text;

var strictUtf8 = new UTF8Encoding(
    encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

// Erst wenn der LF-Frame vollständig und bytebegrenzt vorliegt:
string jsonText = strictUtf8.GetString(completeFrameBytes);
```

**.NET-Quellenvergleich, nicht ausgeführt:** [UTF8Encoding-Konstruktor](https://learn.microsoft.com/en-us/dotnet/api/system.text.utf8encoding.-ctor?view=net-10.0) unterscheidet den strikten Fehlerpfad vom Standardkonstruktor ohne Exception bei ungültigen Bytes. Für .NET denselben Prüfsatz gegen einen begrenzten Byte-Framer und den echten SDK-Kindprozess ausführen; kein .NET-SDK war in der Umgebung dieser Probe verfügbar.

**Abnahme und Grenze:** Frameweise Verarbeitung darf nicht von zufälliger Read-Aufteilung abhängen. Eine lokal übergebene gültige Nachricht ist allerdings noch keine Antwort oder bestätigte fachliche Wirkung. Ein nachfolgender Transportfehler kann die laufende gültige Operation oder ihre Antwort unterbrechen. Niemand darf allein aus der Zustellung an den Parser auf Erfolg, Cancellation oder Exactly-once schließen. End-to-End deshalb separat prüfen: Bytes am Eingang, vollständige validierte Frames, tatsächliche Handler-Aufrufe, vollständig empfangene Antworten und gegebenenfalls Zielzustand. Die Abbruchgrenzen im nächsten Abschnitt gelten nur für die dort jeweils bezeichneten HTTP-Revisionen.

```bash
python3 beispiele/mcp-stdio-framing/frame_probe.py
```

Die Probe berührt keine Berechtigungsentscheidung aus dem Handbuch; siehe [Kap. 6.2: MCP](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/02_MCP.md). Dort sind Tool- und Transportgrenzen konzeptionell getrennt; der oben ausgeführte Prüfsatz konkretisiert ausschließlich die Framing-Abnahme.

## Transportabbruch ist versionsabhängig (11.12.2026)

| Gepinnte Revision, Streamable HTTP | Bedeutung eines geschlossenen SSE-Stroms | Wiederaufnahme |
| --- | --- | --- |
| [2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports#sending-messages) | Eine unterbrochene Verbindung gilt nicht als Stornierung eines Auftrags. Der Client signalisiert den Abbruch ausdrücklich mit `CancelledNotification`. | Wenn der Server Wiederaufnahme unterstützt und Ereignis-IDs liefert, kann der Client den Strom über `Last-Event-ID` fortsetzen. |
| [2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/streamable-http#cancellation) | Der Server behandelt die Schließung des SSE-Antwortstroms als Abbruch der betreffenden Anfrage und soll die Arbeit so früh wie praktisch möglich stoppen. Über diesen HTTP-Transport wird dafür keine separate `notifications/cancelled` erwartet. | Der [neue Transport](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/streamable-http#receiving-messages) unterstützt keine SSE-Wiederaufnahme über `Last-Event-ID`. |

**Ein SSE-Cursor gehört zum ursprünglichen Stream (geprüft 13.12.2026).** Wenn der Server in [MCP 2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports#resumability-and-redelivery) Ereignis-IDs vergibt, müssen sie im Geltungsbereich der Sitzung (ohne Sitzungsverwaltung: für den jeweiligen Client) eindeutig sein. Wiederaufnahme erfolgt über GET, selbst wenn der ursprüngliche Stream als Antwort auf POST begann. Der Server darf nur Nachrichten desselben unterbrochenen Streams erneut liefern. Beispiel: Ein Client hat zwei Streams offen; beim Wiederverbinden von A dürfen keine Meldungen aus B nachgeliefert werden. Der Cursor ist daher weder ein globaler Auftragscheckpoint noch ein Beleg dafür, dass ein Werkzeug nur einmal ausgeführt wurde. Die [Revision 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/streamable-http#receiving-messages) unterstützt diesen SSE-Wiederaufnahmeweg nicht. Quellenprüfung, kein zusätzlicher Transporttest.

**Betriebsfolge:** Ist nach dem Verbindungsende unklar, ob eine externe Aktion bereits wirksam war, darf der Client sie nicht blind als neue Aktion starten. Wenn vorgesehen, zuerst den fachlichen Auftrags- oder Zielzustand lesen. Transportabbruch und Rückgängigmachen bereits ausgeführter Aktionen sind verschiedene Dinge. **Nur Quellenprüfung:** Der oben beschriebene Kestrel-Loopback hat diese Abbruchpfade nicht ausgeführt; die Tabelle beschreibt die Spezifikation, nicht einen gemessenen SDK- oder Proxyvertrag.

### Python-SDK 2.4.0: JSON-Antwort und Stream-Abbruch getrennt prüfen

Die Aussage über das Schließen des Antwortstroms in der Revision 2026-07-28 bedeutet nicht, dass jeder HTTP-Abbruch bei jeder Antwortart denselben Worker-Stopp auslöst. Im [gepinnten Python-SDK 2.4.0](https://github.com/modelcontextprotocol/python-sdk/blob/4e6c17e5f16069c97778cdffe673e6fe2fafcaf7/src/mcp/server/streamable_http_manager.py#L84-L113) ist `json_cancel_on_disconnect` standardmäßig deaktiviert. Bei einer reinen JSON-Antwort läuft der Handler dann bis zum Ende. Die [moderne Dispatch-Route](https://github.com/modelcontextprotocol/python-sdk/blob/4e6c17e5f16069c97778cdffe673e6fe2fafcaf7/src/mcp/server/_streamable_http_modern.py#L488-L522) überwacht im anderen Fall das ASGI-Ereignis `http.disconnect` und bricht den zugehörigen Task-Group-Scope ab. Der Sonderfall `subscriptions/listen` verwendet unabhängig von der JSON-Einstellung den Stream-Pfad.

**Praxisprobe, 23.12.2026:** Das tatsächlich installierte Paket `mcp==2.4.0` (Python 3.12.16, AnyIO 4.16.0) stimmt in diesen beiden Quelldateien bytegenau mit dem verlinkten Commit überein. Vier synthetische ASGI-Fälle liefen dreimal erfolgreich. Ein harmloser `tools/list`-Handler schreibt zuerst eine Markierung in eine Liste und wartet dann an einem Event. Der Test erzeugt den Disconnect nach Eintritt des Handlers.

| JSON-Antwort | json_cancel_on_disconnect | Markierungen im Handler | Abbruch empfangen |
| --- | --- | --- | --- |
| false | false | before | ja |
| true | false | before, after | nein |
| true | true | before | ja |
| false | true | before | ja |

Im JSON-Defaultfall wird nur der Request-Body gelesen; kein zweiter ASGI-Receive wartet auf den Disconnect. Der Test gibt den Handler danach frei. In den übrigen Fällen beendet die empfangene Cancellation die wartende Operation; die vorherige Markierung bleibt bestehen. Das ist eine Ausführung der SDK-Route an der ASGI-Grenze, keine Messung eines TCP-Clients, TLS-Proxys, realen Datenbankeffekts oder nicht kooperativen Tools. Ein von der Route gesendeter Antwortstatus beweist nicht, dass der getrennte Client ihn erhalten hat.

**Reproduzieren:** In einer isolierten Python-3.12-Umgebung `python -m pip install mcp==2.4.0 anyio==4.16.0` und anschließend [probe.py](../../beispiele/mcp-http-disconnect/probe.py) mit Python ausführen. Die Probe enthält vier Prüffälle zu den Markierungen und zum Abbruch; sie greift weder auf einen Modellserver noch auf echte Daten zu. Für C# dieselbe fachliche Gegenprobe am tatsächlich eingesetzten ASP.NET-Core-/MCP-SDK-Host durchführen und den Vertrag der betreffenden Version prüfen. Kein .NET-Lauf oder Nachweis, dass dessen Verhalten mit dem Python-SDK identisch ist.

### HTTP 404: Die Transportsitzung neu aufbauen, nicht die Fachaktion wiederholen

**Quellenprüfung, 11.12.2026:** Erhält ein Client unter [MCP 2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports#session-management) HTTP 404 auf eine Anfrage **mit** `Mcp-Session-Id`, verlangt der Standard ein neues `InitializeRequest` **ohne** die alte ID. Das baut die Transportsitzung neu auf. Es sagt nicht, ob eine vorher angestoßene Fachaktion wirksam war, und rechtfertigt keinen automatischen erneuten Schreibaufruf. [MCP 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/streamable-http#earlier-streamable-http-revisions) sieht diesen Sitzungspfad nicht vor: Ein Server, der nur diese Revision unterstützt, soll den Legacy-Header ignorieren. Ein HTTP 404 ohne alte Sitzungs-ID ist deshalb nicht über diese Wiederanlaufregel zu erklären.

**Gegenprobe: fehlende ID ist nicht abgelaufene ID.** Unter [MCP 2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports#session-management) soll ein Server, der eine Session-ID verlangt, Anfragen ohne diese ID außerhalb der Initialisierung mit HTTP 400 beantworten. Eine bereits beendete Session mit mitgesendeter alter ID muss dagegen HTTP 404 liefern. In der Integration beide Fälle getrennt erfassen: einmal fehlt der Header, einmal ist die Sitzung abgelaufen. Das ist eine Quellenprüfung vom 13.12.2026, kein Beleg für das HTTP-Verhalten eines konkreten SDKs; das Soll gilt nicht als Sitzungsvertrag der Revision 2026-07-28.

**Abnahmevorschlag, nicht ausgeführt:** Eine synthetische Legacy-Sitzung beenden, auf den nächsten Request mit alter ID 404 liefern und prüfen, dass der Client erneut initialisiert, ohne die alte ID oder den offenen Schreibauftrag ungeprüft erneut zu senden. Die vorhandene HTTP-Matrix prüft die Anwesenheit der Session-ID und die Toolausgabe, nicht den Ablauf einer Sitzung.

[Zur Übersicht über MCP 2026-07-28](protokoll-2026-07-28.md).

[OpenCode 2.5.0: Remote-MCP-Verbindungen können Arbeitsordner übergreifen](opencode-remote-pooling.md) erläutert, wie sich trotz gültiger alter Konfiguration das Verbindungsverhalten ändert.
