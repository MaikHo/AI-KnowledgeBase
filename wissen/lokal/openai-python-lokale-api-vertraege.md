---
title: "OpenAI Python SDK: Was bei Ollama und LM Studio wirklich kompatibel ist"
kind: guide
updated: 2027-01-01
tags: [openai, python, ollama, lm-studio, streaming, dotnet]
---

# OpenAI Python SDK: Was bei Ollama und LM Studio wirklich kompatibel ist

**Empfehlung:** Für neue portable Agenten zunächst den kleinsten benötigten Vertrag nutzen, meist Text über `/v1/chat/completions`, und den Verlauf in der Anwendung führen. `/v1/responses` erst für konkret geprüfte Fähigkeiten aktivieren. Eine Bibliothek, die beide Requests bauen kann, garantiert keine Server-Kompatibilität. Für .NET gelten dieselben Vertragsprüfungen, ohne Python in die Produktanwendung einzubauen.

## Erster Check: Antwortet mein lokaler Modellserver?

Du brauchst einen bereits gestarteten Server auf **demselben Rechner** und `curl` (unter Windows PowerShell gegebenenfalls `curl.exe`). Führe nur die Zeile für deinen Server aus. Die angegebenen Ports sind die Standardwerte. `--noproxy 127.0.0.1` sorgt dafür, dass curl dafür keinen konfigurierten HTTP-Proxy verwendet.

```sh
# Ollama
curl --noproxy 127.0.0.1 --max-time 5 -i http://127.0.0.1:11434/v1/models

# LM Studio
curl --noproxy 127.0.0.1 --max-time 5 -i http://127.0.0.1:1234/v1/models
```

- **HTTP 200 mit Modell-IDs unter `data`:** Der Server ist erreichbar und bietet diese Modelle über die Schnittstelle an. Verwende für den ersten Chat-Aufruf die genaue `id`, nicht den Anzeigenamen. Eine leere Liste liefert noch keine verwendbare ID.
- **Verbindung abgelehnt oder Zeitlimit erreicht:** Prüfe zuerst, ob der Modellserver läuft und auf welchem Port er lauscht. LM Studio startet den Server über den Schalter im [Developer-Tab](https://lmstudio.ai/docs/developer/core/server).
- **HTTP 401 oder 403:** Eine Gegenstelle antwortet, aber der Zugriff wurde abgelehnt. Prüfe bei LM Studio die [Token-Einstellungen](https://lmstudio.ai/docs/developer/core/authentication); schalte vorhandene Authentifizierung für den Test nicht ab.

Der Check sendet keinen Prompt und startet keine Inferenz. Die Liste beweist weder, dass ein Modell schon geladen ist, noch dass dessen Inferenz lokal bleibt, noch dass Streaming oder Tool Calling funktionieren. Für den nächsten Schritt nimm ein ausdrücklich lokal installiertes Modell und einen harmlosen Testprompt. Erst danach lohnt sich der Vergleich der SDKs.

Quellen für diesen Einstieg: [Ollama: OpenAI-Kompatibilität](https://docs.ollama.com/api/openai-compatibility#v1models), [LM Studio: List Models](https://lmstudio.ai/docs/developer/openai-compat/models). Die Befehle sind aus der Herstellerdokumentation abgeleitet; kein eigener Lauf gegen beide Modellserver.

## Was aus dem SDK folgt und was nicht

Geprüfter Stand am 09.12.2026: [openai-python v3.66.0](https://github.com/openai/openai-python/releases/tag/v3.66.0) vom 07.12.2026, Commit `bad7d98b0ae4`, [Apache-2.0](https://github.com/openai/openai-python/blob/bad7d98b0ae4702a5ce4c7db48552fca25637095/LICENSE).

- **Adresse absichtlich festlegen.** Im normalen Schlüsselpfad ohne Sonderprovider oder mTLS verwendet das SDK ohne explizite URL zunächst `OPENAI_BASE_URL`, ansonsten den öffentlichen OpenAI-Endpunkt. [Quellcode](https://github.com/openai/openai-python/blob/bad7d98b0ae4702a5ce4c7db48552fca25637095/src/openai/lib/_client_auth.py#L219-L256). Für einen lokalen Adapter URL und zulässigen Host vor der ersten Inferenz prüfen. Proxy-/Netz- und Modellfreigaben getrennt durchsetzen: Ein Loopback-Server kann laut [Ollama-Doku](https://docs.ollama.com/api/openai-compatibility#local-server-usage) auch Cloud-Modelle vermitteln. Der Dummy-Key im lokalen Ollama-Beispiel ist keine Serverauthentifizierung.
- **Retries sind Transportverhalten, kein fachliches Exactly-once.** [SDK-Konstanten](https://github.com/openai/openai-python/blob/bad7d98b0ae4702a5ce4c7db48552fca25637095/src/openai/_constants.py) setzen zwei zusätzliche Versuche und einen großzügigen Timeout (600 s, Connect 5 s). [Retry-Entscheidung](https://github.com/openai/openai-python/blob/bad7d98b0ae4702a5ce4c7db48552fca25637095/src/openai/_base_client.py#L932-L975): u. a. 408, 409, 429 und 5xx, mit Header-Override; [Request-Schleife](https://github.com/openai/openai-python/blob/bad7d98b0ae4702a5ce4c7db48552fca25637095/src/openai/_base_client.py#L1156-L1231) behandelt auch bestimmte Verbindungsfehler. Für Probe und messbare Budgets Retries ausdrücklich abschalten oder nur an einer Stelle verwalten. Eine verlorene Antwort beweist nicht, dass die Gegenstelle nichts getan hat. Externe Tool-Effekte separat autorisieren, korrelieren und bei Unklarheit abgleichen statt den ganzen Agentenlauf automatisch zu wiederholen.
- **Streamlesen und fachlicher Abschluss sind getrennt.** Der [SSE-Iterator](https://github.com/openai/openai-python/blob/bad7d98b0ae4702a5ce4c7db48552fca25637095/src/openai/_streaming.py#L55-L105) kann bei `[DONE]` abbrechen oder bei Ende seiner Eingabe enden. Bei einem lesenden Timeout kann der Iterator einen `APITimeoutError` melden. Eine beendete Schleife allein beweist weder einen beobachteten Terminal-Status noch validierte Ausgabe. Für Chat Completions und Responses getrennte Parser-/Abnahmeregeln definieren; ein `tool_calls`-Finish ist eine Werkzeuganforderung, kein abgeschlossener Auftrag.

**Nachprüfung 01.01.2027:** Die [ausgeführte gemeinsame Python-/C#-SDK-Gegenprobe](../dotnet/openai-dotnet-lokaler-chat-adapter.md#praxisprobe-ein-sdk-aufruf-kann-mehrere-post-versuche-auslösen) zeigt am kontrollierten HTTP-Transport unter anderem unterschiedliche Reaktionen auf 409 und `x-should-retry`; ein dauerhafter 503 löst im Standardpfad drei bzw. vier Requests aus. Kein echter Netzwerk-/Modellserverlauf.

## Zwei lokale Implementierungen, verschiedene Zustandsgarantien

| Server / Quelle | Was in der geprüften Quelle steht | Architekturentscheidung |
| --- | --- | --- |
| [Ollama v0.40.21](https://github.com/ollama/ollama/blob/e0e730131950d51c7a75b4381237212d9d1652e1/docs/api/openai-compatibility.mdx#responses-api) | `/v1/responses` ist vorhanden; der fixierte Markdown-Quelltext markiert zustandsbehaftete Requests, `previous_response_id` und `conversation` als nicht unterstützt. Die gerenderte Aufzählung zeigt diese Zeilen ohne sichtbaren Hakenstatus; der erklärende Absatz und die Quell-Checkboxen sind hier eindeutiger. | Benötigten Kontext explizit mitgeben. Aus der bloßen Existenz einer Response-ID oder einem HTTP 200 keinen Verlauf ableiten. Unterstützung einer konkreten Tool-Folge separat testen. |
| [LM Studio: Responses](https://lmstudio.ai/docs/developer/openai-compat/responses#stateful-followup) | Die Herstellerdoku zeigt einen Follow-up mit `previous_response_id` und Streaming. Kein Nachweis aus einem eigenen Lauf für eine konkrete installierte Version. | Server-ID als Komfortfunktion verwenden, nicht als alleinige Arbeitsakte. Neustart, Lebensdauer, unbekannte IDs und Mandantengrenze im eigenen Client prüfen. |

Weder der Serverzustand noch der SDK-Client ersetzen Task-Status, Tool-Freigaben, Protokolle oder Wiederanlauf. Das gilt auch, wenn der Modellserver einen Gesprächsverlauf speichern kann.

### LM Studio: `store` und Response-ID gehören zum konkreten Endpunkt

Für den **nativen** `POST /api/v1/chat` dokumentiert LM Studio [`store` mit Standardwert `true`](https://lmstudio.ai/docs/developer/rest/chat). Die Antwort liefert dann laut [Stateful Chats](https://lmstudio.ai/docs/developer/rest/stateful-chats) eine `response_id`, die der Client beim nächsten Aufruf als `previous_response_id` übergibt. Mit `store: false` dokumentiert der Hersteller keine `response_id` für diese Antwort. Dieses Feld nicht mit `id` aus der OpenAI-kompatiblen Responses-API vermischen. Der [Herstellerleitfaden für die kompatible Route](https://lmstudio.ai/docs/developer/openai-compat/responses#stateful-followup) ist separat zu lesen.

**Praxischeck für Python und C#:** Adapter separat nach Server und Route konfigurieren. Mit synthetischem Marker einmal Speicherung aus- und einmal eingeschaltet prüfen: Fehlt die ID im ersten Fall, und kann der zweite Fall mit eigener ID tatsächlich anknüpfen? Für Wiederanlauf und Mandantengrenze getrennte Prüfungen vorsehen. `store: false` nicht als Beleg für fehlende Logs, Cache-Dateien oder sichere Löschung verwenden. Quellenprüfung am 13.12.2026; kein Lauf mit installiertem LM Studio, keine Versions- oder Neustartgarantie.

## Ollama: Eine Ausgabegrenze ersetzt kein Kontextfenster

**Geprüft am 10.12.2026, kein Modelllauf.** In der [nativen Ollama-API](https://docs.ollama.com/faq#how-can-i-specify-the-context-window-size) lässt sich das Kontextfenster über `options.num_ctx` anfordern. Für [`/v1/chat/completions`](https://docs.ollama.com/api/openai-compatibility#setting-the-local-context-size) dokumentiert Ollama dagegen ein separat benanntes Modellprofil mit `PARAMETER num_ctx` im Modelfile. Im [geprüften Quellstand v0.15.5](https://github.com/ollama/ollama/blob/v0.15.5/openai/openai.go#L98-L132) führt der kompatible Request kein `num_ctx`; der [Adapter](https://github.com/ollama/ollama/blob/v0.15.5/openai/openai.go#L531-L548) übersetzt `max_tokens` in `num_predict`. Das begrenzt die Ausgabe und vergrößert nicht den Speicher für den Gesprächskontext.

**Konsequenz für Python und C#:** Im Adapter ein Ausgabe-Budget und ein Kontextprofil getrennt modellieren. Nicht annehmen, dass SDK-Zusatzfelder das Kontextfenster erhöhen. Bei einem isolierten Test den verwendeten Ollama-Build und Modell-Digest notieren, zwei Profile oder native Kontextanforderungen separat laden und `context_length` über [`/api/ps`](https://docs.ollama.com/api/ps) zurücklesen. Eine Änderung am Ausgabe-Budget separat prüfen und nicht als Kontextnachweis werten. [Betriebsgrenzen und Laufzeitprüfung](../dotnet/lokale-inferenz-prefill-und-kv-cache.md#ollama-standardwert-anfrage-und-gemeldete-kontextlänge).

## Ollama v0.40.22: Ein abgebrochener nativer Stream ist kein Ergebnis

**Quellenprüfung 13.12.2026.** [Ollama v0.40.22](https://github.com/ollama/ollama/releases/tag/v0.40.22) behandelt einen vorzeitig beendeten Generierungsstream im **nativen Go-Client** als Unterbrechung. Im [gepinnten Quellcode](https://github.com/ollama/ollama/blob/e6d2dbc2842c67bbb5d5c3fa84139e7c226fe694/api/client.go#L292-L343) prüfen `Chat` und `Generate` für Streaming-Anfragen, ob ein Ereignis mit `done: true` kam. Andernfalls liefert ein formal sauberes Ende des Datenstroms `io.ErrUnexpectedEOF`; ein bereits erkannter Fehler oder abgebrochener Kontext wird nicht als Erfolg umgedeutet. Diese zusätzliche Prüfung ist für `stream: false` und `DebugRenderOnly` ausgeschaltet, ohne damit die anderen Fehlerprüfungen auszuschalten.

**Für Python und C#:** Die Korrektur beweist kein entsprechendes Verhalten fremder SDKs und gilt nicht automatisch für Ollamas OpenAI-kompatibles SSE. Prüfe je Adapter und Protokoll separat: (1) Teiltext plus gültiges Abschlussereignis, (2) derselbe Teiltext mit sauber geschlossenem Stream ohne Abschluss, (3) Abbruch durch den Aufrufer. Nur Fall 1 darf als abgeschlossene Antwort gespeichert werden; ein fachlicher Erfolg oder abgeschlossener Tool-Aufruf ist damit noch nicht belegt. Die Fälle hier wurden nicht gegen einen laufenden Modellserver oder externe SDKs ausgeführt.

## Ollama v0.40.26: Responses-Streaming pro Item statt pro Antwort sammeln

**Quellenprüfung 28.12.2026.** [v0.40.26](https://github.com/ollama/ollama/releases/tag/v0.40.26), Commit `e26e8ad74e547a85e3c723c7410cee2ffe87cedf`, enthält [PR #20733](https://github.com/ollama/ollama/pull/20733). Der kompatible Responses-Converter fügte in [v0.40.25](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/openai/responses.go#L1758-L1769) jedes neue Segment an den bisherigen String an. In [v0.40.26](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/responses.go#L1537-L1562) sammelt er Text und Reasoning in getrennten `strings.Builder`-Instanzen. Vor dem Reset wird die fertige Zeichenkette festgehalten. Der [Upstream-Regressionsfall](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/responses_test.go#L3623-L3668) vergleicht frühere `done`-Ereignisse nach weiterer Pufferverwendung mit der finalen Ausgabe, einschließlich Tool-Call und Unicode. Das ist eine Änderung der Response-Aufbereitung, **keine gemessene Beschleunigung der Modellinferenz**. Die im PR genannten Zeit-/Allokationswerte beruhen auf einem lokalen Anbieterexperiment ohne Inferenz und Netzwerk; sie sind keine eigenen Messwerte.

Die [Reasoning-Ereignisse](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/responses.go#L1760-L1817) enthalten `item_id`, `output_index`, `summary_index`; die [Text-Ereignisse](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/responses.go#L2098-L2108) verwenden dagegen `content_index`. `response.output_text.done` meldet einen fertigen Textteil, nicht den Abschluss der Response. Erst [der gesonderte Terminaldatensatz](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/responses.go#L2134-L2199) enthält `response.completed` und die Ausgabe; auch daraus folgt noch keine fachlich geprüfte Aktion. **Datenschutzdetail:** Im gepinnten Ollama-Converter wird `encrypted_content` bei Reasoning mit demselben `thinking`-Text wie die Summary befüllt (Zeilen 1784–1793). Der Feldname ist hier kein Verschlüsselungsnachweis. Solche Daten nicht allein aufgrund des Namens in Logs als unkritisch behandeln; die Beobachtung gilt nur für diesen lokalen Converter-Stand, nicht für andere Anbieter.

**Praktischer Adapter-Vertrag:** Je Response und Item/Teil einen separaten Puffer führen, nicht den gesamten Stream blind zusammenhängen. In Python eignen sich Listen mit abschließendem `''.join(...)`, in C# etwa ein `Dictionary` mit typisiertem Schlüssel aus Item-ID, Output-Index, Kanal und Teilindex sowie ein `StringBuilder` pro offenem Teil. Bei `done` eine eigene unveränderliche Zeichenkette festhalten; Tool-Calls getrennt korrelieren. Bei `response.completed` die finalen Items mit den bereits bestätigten Teilen abgleichen. Eine unbekannte oder unvollständige Folge ist keine geprüfte Antwort. Das ist eine empfohlene Host-Regel, keine Garantie über das Verhalten aller Server oder SDKs.

**Ausgeführte synthetische Probe:** [Python-Prüfsatz](../../beispiele/responses-item-probe/probe.py), Python 3.12.16; aus dem Repository-Stamm `python3 beispiele/responses-item-probe/probe.py` starten. Sechs Fälle: verschachtelte Item-/Kanalfolge mit Unicode und unabhängiger alter Ausgabe; abweichendes `done`; Item-Ende ohne Response-Ende; verspätetes Delta nach `done`; offener Teil beim Terminalereignis; abweichende finale Projektion. Die Probe verarbeitet bereits normalisierte Ereignisse und eine absichtlich vereinfachte finale Projektion, kein SSE, keine vollständige JSON-Schema-Validierung, keine tatsächlichen Tool-Aufrufe und keine Modellinferenz. Die .NET-Übertragung ist ein Architekturvorschlag, kein ausgeführter C#-Test. Der Upstream-Test wurde gelesen, nicht selbst ausgeführt.

## Ollama v0.40.26: Leere Argumente im Verlauf sind kein validierter Tool-Aufruf

**Quellen und ausgeführte Komponentenprobe am 29.12.2026.** [PR #20595](https://github.com/ollama/ollama/pull/20595) korrigiert die Behandlung früherer `tool_calls` im Chat-Completions-Verlauf. Die [0.40.25-ToolCall-Struktur](https://github.com/ollama/ollama/blob/8a71c43b48a2f3adc89651b62d0ee95060f08cea/openai/openai.go#L219-L227) speichert `arguments` als String. In [0.40.26](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/openai.go#L219-L249) wandelt der neue Deserialisierer einen tatsächlich vorhandenen leeren oder ausschließlich aus Leerzeichen bestehenden String in `{}` um. Ein fehlender oder JSON-`null`-Wert wird dagegen nicht auf diesem Weg normalisiert. Der [nachgeschaltete Konverter](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/openai.go#L898-L911) parst die Argumente und übernimmt ID und Namen; er entscheidet nicht, ob die historische Aktion fachlich gültig war. Der [Upstream-Middleware-Test](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/middleware/openai_test.go#L1405-L1466) prüft HTTP 200 bzw. 400 und die korrelierte Tool-Antwort ohne echte Inferenz; er wurde hier gelesen, nicht selbst als HTTP-Middleware-Test ausgeführt.

**Eigener tatsächlicher Check:** Go 1.26.12/Linux x64, zwei frische gepinnte Git-Quellbäume, `FromChatRequest` aus `openai` in beiden Versionen, synthetischer Verlauf und Werkzeugdefinitionen. 12 Fälle je Version dreimal bestanden. Die eigentliche Probe ruft keine Serverroute und kein Modell auf; sie prüft die reale JSON-Deserialisierung und Konvertierung im Originalpaket. In der Tabelle bedeutet „angenommen“ nur, dass der Konverter den Verlauf übernimmt und die synthetische Tool-Antwort dem Tool-Namen und der ID zuordnet.

| Historischer Call | 0.40.25 | 0.40.26 |
| --- | --- | --- |
| `arguments: ""` oder nur Whitespace | Abgewiesen | Als `{}` angenommen |
| `arguments: "{}"` oder gültiges Objekt mit `limit` | Angenommen | Angenommen |
| Fehlendes/JSON-`null`-Arguments, fehlende/`null`-Function, kaputter JSON-String | Alle fünf abgewiesen | Alle fünf abgewiesen |
| `set_status`: blanker String, obwohl `status` Pflichtfeld ist | Abgewiesen | Als `{}` angenommen; Pflichtfeld fehlt |
| `set_status`: explizites `{}` ohne Pflichtfeld | Angenommen; Pflichtfeld fehlt | Angenommen; Pflichtfeld fehlt |
| `set_status`: `{"status":"ready"}` | Angenommen; Feld vorhanden | Angenommen; Feld vorhanden |

Die Gegenprobe mit einem erforderlichen Feld macht den Unterschied sichtbar: 0.40.26 toleriert den historischen leeren String unabhängig davon, ob die Funktion tatsächlich parameterlos ist. Auch 0.40.25 hat das explizite leere JSON-Objekt angenommen. Eine syntaktisch akzeptierte Historie ist damit **kein Beweis für einen gültigen oder ausgeführten Tool Call**. Es wurde keine Mutation versucht und kein fachlicher Status verändert. Der Versuch beantwortet weder, wie ein Modell neue Argumente erzeugt, noch ob LM Studio oder ein anderes SDK dieselbe Normalisierung hat.

**Praktischer Vertrag für Python und C#:** Trenne die Ebene, die historische Nachrichten für den Provider serialisiert, vom Dispatcher neuer Werkzeuganforderungen. Ein Host kann für eine nachweislich parameterlose Leseoperation ein dokumentiertes Kompatibilitätsprofil anwenden; für eine neue Mutation dürfen fehlende Argumente nicht als implizite Defaults, Freigaben oder aktuelle Revisionen eingesetzt werden. In beiden Sprachen nach dem Parser Pflichtfelder, Typen, Scope/Freigabe und eindeutige Call-/Operations-ID prüfen. Aus einem wieder eingespielten Tool-Ergebnis darf der Host keinen zweiten Tool-Aufruf erzeugen. Das ist eine Architekturregel, keine nachgewiesene Eigenschaft einer bestimmten Python- oder C#-Integration.

[Reproduzierbarer Go-Komponententest gegen die zwei Originalversionen](../../beispiele/ollama-history-tool-arguments/README.md). [Weiterführende Host- und Werkzeugverträge](../agentic/tool-calling-kleine-modelle.md).

## Abnahme vor dem Einsatz

1. **Lokales Ziel:** Modell und Endpunkt erlauben; vergessene Konfiguration, fremden Host und unbeabsichtigte Umleitung blockieren. In einem Stub prüfen, dass genau der konfigurierte Pfad getroffen wird.
2. **Antwort und Zustand:** Derselbe Zwei-Turn-Fall einmal mit vollem Verlauf und, wenn dokumentiert, einmal per expliziter Response-ID. Test samt unbekannter ID und simuliertem Neustart durchführen. Ziel ist nachweisbarer Bezug auf eine vorherige, synthetische Information, nicht bloß ein gültiges JSON.
3. **Streams und Fehler:** Für Responses z. B. vollständiges `response.completed`, `response.failed`, `response.incomplete`, EOF nach einem Delta und Cancel getrennt verarbeiten; bei Chat Completions Terminal-Regel für den konkreten Server prüfen. 429, 503 und Timeout mit begrenzter Zahl beobachteter Aufrufe testen. Beim Abbruch Teiltext höchstens als solchen anzeigen; keine Tools aus halben Argumenten ausführen.
4. **Struktur und Wirkung:** Modellseitige Schema-Anforderung durch serverunabhängige Validierung ergänzen. Ein synthetischer Tool-Aufruf muss samt ID und Ergebnis zurückgeführt werden können. Ein Timeout nach einem bestätigten Effekt darf keinen zweiten Effekt auslösen.

**Ausgeführte Mini-Probe:** 7/7 Fälle im reinen JavaScript-Klassifizierer mit bereits normalisierten Ereignissen, keine Netzverbindung. Diese Probe testet **weder** SSE-Parsing **noch** das SDK oder einen Modellserver. Sie macht nur die letzte Abnahme nach dem Parser explizit.

```javascript
function classify(events) {
  const terminal = events.filter(e => ["completed", "failed", "incomplete"].includes(e));
  if (terminal.length !== 1 || terminal[0] !== "completed" ||
      events.at(-1) !== "completed" || events.some(e => ["cancelled", "error"].includes(e))) {
    return "not-complete";
  }
  return events.includes("output-validated") ? "validated" : "output-unverified";
}

const fixtures = [
  [["delta", "output-validated", "completed"], "validated"],
  [["delta"], "not-complete"],
  [["delta", "error"], "not-complete"],
  [["delta", "incomplete"], "not-complete"],
  [["output-validated", "cancelled"], "not-complete"],
  [["output-validated", "failed"], "not-complete"],
  [["completed"], "output-unverified"],
];
const results = fixtures.map(([events, expected]) => classify(events) === expected);
if (!results.every(Boolean)) throw new Error(JSON.stringify(results));
console.table(results);
```

[Handbuch 11.2: Modell-Routing](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/02_Modell-Routing.md) behandelt erlaubte Endpunkte und begrenzte Fallbacks. [Tool Calling mit kleinen Modellen](../agentic/tool-calling-kleine-modelle.md) vertieft die Validierung auf Anwendungsebene. Die ursprüngliche Mini-Probe lief ohne SDK-Installation; die separat verlinkte Retry-Gegenprobe nutzt reale SDK-Pakete, aber keinen Ollama-, LM-Studio- oder Cloud-Aufruf.

[Rapid-MLX auf Apple Silicon](rapid-mlx-agenten-benchmark-mac.md) vertieft den Vergleich von Tokenrate, Agentenabschluss und verschiedenen Tool-Nachweisen.

[Localhost garantiert weder lokale Inferenz noch einen flüchtigen Chat](localhost-ist-keine-inferenzgrenze.md) trennt den Verbindungstest von Ausführungsort und serverseitiger Chat-Speicherung.

Für Ollamas **native API** siehe [NDJSON: Streaming-Abschluss und Abbruch](ollama-streaming-abschluss-und-abbruch.md). Dort haben Fehler nach HTTP 200 und EOF eine eigene Bedeutung.
