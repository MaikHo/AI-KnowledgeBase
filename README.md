# AI-KnowledgeBase

![Technische Werkbank für Agenten und lokale KI: Bauen. Messen. Widersprechen.](.github/assets/werkbank.svg)

**Was passiert, wenn ein Agent weitermacht, obwohl er längst hätte aufhören sollen?**

Genau solche Fragen landen hier auf der Werkbank. Eine offene Wissensbasis für Softwareentwickler, die Agenten bauen, lokale Modelle einsetzen und wissen wollen, was auch im Fehlerfall noch funktioniert.

[**Wissensplattform mit Suche öffnen ↗**](https://maikho.github.io/AI-KnowledgeBase/) · [**OpenCode-Rubrik**](wissen/opencode/einstieg.md) · [**Drei Einstiege zum Ausprobieren**](wissen/agentic/einstieg-zum-ausprobieren.md) · [Themenübersicht](#wo-möchtest-du-einsteigen) · [Experimente nachbauen](beispiele/) · [Offene Fragen](BACKLOG.md)

Neu: [API- und HTTP-Diagnose mit Postman, Bruno und HTTP Toolkit](wissen/http/einstieg.md) mit einem gemeinsamen Offline-Labor.

## Direkt ausprobieren: Hat der Agent das richtige Tool aufgerufen?

Ein Agent meldet „fertig“. Aber hat er das richtige Werkzeug mit den richtigen Argumenten aufgerufen? Dieses kleine **Tool-Eval** prüft neun aufgezeichnete Beispielabläufe. Es braucht keinen Modellserver, keinen API-Key und keine Python-Pakete.

Mit Git und Python 3.12:

```sh
git clone https://github.com/MaikHo/AI-KnowledgeBase.git
cd AI-KnowledgeBase/beispiele/cookbook-tool-eval
python3 grade.py
```

Du solltest neun Zeilen sehen. `ambiguous 2/2 true` heißt: Zwei echte Aufrufe lassen sich den zwei Erwartungen zuordnen. `wrong-arg 0/1 false` ist **absichtlich negativ**: Der Prüfer erkennt das falsche Argument. Das Skript meldet erst dann einen Fehler, wenn die Ausgabe vom erwarteten Ergebnis abweicht. Es bewertet die aufgezeichneten Aufrufe, nicht die Qualität eines Sprachmodells.

[Versuch verstehen](wissen/agentic/openai-cookbook-tool-eval-python-und-csharp.md) · [Denselben Test in C# ausführen](beispiele/cookbook-tool-eval/README.md)

## Ein Versuch, der hängen bleibt

> **Die Freigabe ist weg. Der Inhalt kommt trotzdem an.**

Wir lassen zwei Gateways denselben Widerruf sehen. Eines fragt die Freigabe frisch ab und blockiert die nächste Ausgabe. Der Testproxy kann dem Client aber noch einen Inhalt zustellen, den er **vor** dem Widerruf übernommen hat. Das sind zwei verschiedene Grenzen, die eine Anwendung getrennt prüfen muss.

![Ablauf im RAG-Labor: Der Proxy übernimmt Inhalt vor dem Widerruf. Danach wird ein neuer Ausgabeversuch blockiert; der bereits gepufferte Inhalt erreicht den Client.](.github/assets/rag-widerruf.svg)

**Nachgebaut mit Python und C#** · je 6 Prüffälle, dreimal ausgeführt · echter HTTP-Verkehr auf Loopback, kontrollierter Testproxy

[**Versuch und Ergebnisse lesen →**](wissen/rag/widerruf-mehrere-gateways-und-proxy.md) · [Code und Startbefehle](beispiele/rag-widerruf-zwei-gateways/README.md) · [Was bei PostgreSQL und nginx noch zu prüfen ist](wissen/rag/widerruf-postgresql-und-nginx.md)

## Drei Wege in die Werkbank

![Entwurfsmuster: Das Modell schlägt ein Tool vor. Die Anwendung prüft Schema und Rechte. Sie führt es aus und prüft das Ergebnis oder stoppt und fragt bei Bedarf nach.](.github/assets/tool-freigabe.svg)

### 01 · Einen Agenten bauen, der sich steuern lässt

Wie viel darf das Modell entscheiden, und was prüft besser die Anwendung? Fang mit [Tool Calling bei kleinen Modellen](wissen/agentic/tool-calling-kleine-modelle.md) an. Dann bau das [Tool-Eval mit demselben Prüfsatz in Python und C#](wissen/agentic/openai-cookbook-tool-eval-python-und-csharp.md) nach oder kläre, [wie ein Workflow nach einem Abbruch wieder anläuft](wissen/agentic/workflow-checkpoints.md).

### 02 · KI lokal betreiben, ohne im Modellmenü zu versinken

Ein kompatibler Endpoint ist noch kein kompatibles Verhalten. Vergleiche [Ollama und LM Studio in Python](wissen/lokal/openai-python-lokale-api-vertraege.md) mit dem [.NET-Chat-Adapter](wissen/dotnet/openai-dotnet-lokaler-chat-adapter.md). Wenn die Antwort erst spät anfängt: [Prefill und KV-Cache](wissen/dotnet/lokale-inferenz-prefill-und-kv-cache.md) · [Inkling 2 Mini und Schleifen im Agentenlauf](wissen/lokal/inkling-2-mini-schichtschleife-und-agentenlauf.md).

### 03 · Wissen abrufen, dem du trauen kannst

Kannst du beim Treffer auf die richtige PDF-Seite zeigen? Und was bleibt von der Trefferquote übrig, wenn nur erlaubte Dokumente zählen? Starte mit [PDF-Suche samt Seitenherkunft](wissen/rag/dotnet-pdf-inhaltssuche.md), [gefilterter Vektorsuche](wissen/rag/lokale-embeddings.md) oder [nachvollziehbarem Projektgedächtnis](wissen/rag/projektgedaechtnis-entscheidungen-relore.md).

## Wo möchtest du einsteigen?

| Wenn du … | Fang hier an |
| --- | --- |
| **Agenten entwerfen** willst | [Vibe Coding oder Agentic Software Engineering?](wissen/agentic/vibe-coding-agentic-engineering.md) · [Agent Loop, Workflow und Wiederanlauf](wissen/agentic/workflow-checkpoints.md) · [n8n als Workflow-Adapter](wissen/agentic/n8n-workflows-kein-agent-host.md) · [AG-UI: Anzeige und Workflow-Zustand](wissen/agentic/ag-ui-workflow-und-anzeigezustand.md) |
| **Kontext und Werkzeugaufrufe begrenzen** willst | [Kontext- und Run-Budgets](wissen/agentic/kontext-und-run-budgets.md) · [Freehand im Vergleich](wissen/agentic/freehand-harness-vorgaben-und-sicherheit.md) · [Autonomer OpenCode-Langlauf](wissen/agentic/opencode-autonomer-langlauf.md) · [Tool Calling mit kleinen Modellen](wissen/agentic/tool-calling-kleine-modelle.md) · [Gemeinsames Tool-Eval für Python und C#](wissen/agentic/openai-cookbook-tool-eval-python-und-csharp.md) |
| **RAG und Projektgedächtnis** bauen willst | [Embeddings und gefilterte Vektorsuche](wissen/rag/lokale-embeddings.md) · [PDF-Suche mit Seitenherkunft](wissen/rag/dotnet-pdf-inhaltssuche.md) · [Architekturentscheidungen wiederfinden](wissen/rag/projektgedaechtnis-entscheidungen-relore.md) |
| **Modelle lokal betreiben** willst | [Ollama und LM Studio mit Python](wissen/lokal/openai-python-lokale-api-vertraege.md) · [Lokaler Chat-Adapter mit .NET](wissen/dotnet/openai-dotnet-lokaler-chat-adapter.md) · [Prefill und KV-Cache](wissen/dotnet/lokale-inferenz-prefill-und-kv-cache.md) |
| **MCP, Skills und Coding-Agenten** einordnen willst | [MCP-Transporte und Versionswahl](wissen/mcp/protokollverhandlung-und-transporte.md) · [Kuratierte Skill-Sammlungen](wissen/skills/kuratierte-skill-sammlungen.md) · [OpenCode, Qwen Code und Codex im Vergleich](wissen/agentic/coding-harness-erinnerung-nachweis-freigabe.md) |
| **Mit .NET, Avalonia oder ML arbeiten** willst | [Themenlandkarte zu C#/.NET](wissen/agentic/themenlandkarte-dotnet.md) · [Avalonia-Headless-Tests](wissen/dotnet/avalonia-headless.md) · [ML.NET-Klassifikator](wissen/dotnet/mlnet-klassifikation.md) · [ONNX-Provider nachweisen](wissen/dotnet/onnx-runtime-execution-provider-nachweis.md) |

<details>
<summary><strong>Mehr Themen: MCP, Skills, Coding-Agenten, .NET und ML</strong></summary>

- **Methodik:** [Vibe Coding oder Agentic Software Engineering?](wissen/agentic/vibe-coding-agentic-engineering.md) · [Kontext- und Run-Budgets](wissen/agentic/kontext-und-run-budgets.md) · [n8n als Workflow-Adapter](wissen/agentic/n8n-workflows-kein-agent-host.md)
- **Werkzeuge:** [MCP-Transporte](wissen/mcp/protokollverhandlung-und-transporte.md) · [Skill-Sammlungen](wissen/skills/kuratierte-skill-sammlungen.md) · [OpenCode, Qwen Code und Codex](wissen/agentic/coding-harness-erinnerung-nachweis-freigabe.md)
- **.NET und ML:** [C#/.NET-Themenlandkarte](wissen/agentic/themenlandkarte-dotnet.md) · [Avalonia-Headless-Tests](wissen/dotnet/avalonia-headless.md) · [ML.NET-Klassifikator](wissen/dotnet/mlnet-klassifikation.md) · [ONNX-Provider nachweisen](wissen/dotnet/onnx-runtime-execution-provider-nachweis.md)
- **Zum Stöbern:** [Hugging-Face-Werkzeuglandkarte](wissen/lokal/hugging-face-werkzeuglandkarte.md) · [Discord-Bot mit lokalem Ollama](wissen/dotnet/discord-werkbank-lokaler-ollama-bot.md) · [Deutsche Transkription](wissen/dotnet/whisper-deutsche-transkription-abnehmen.md)

</details>

## Woran du erkennst, was belegt ist

**Quelle** heißt: am Original nachgeschlagen. **Versuch** heißt: tatsächlich ausgeführt, gegebenenfalls mit einer Gegenprobe, die scheitern soll. **Offen** heißt: noch nicht nachgewiesen. Gerade die Gegenbeispiele sind interessant: [Warum Cancellation in Avalonia und asyncio nicht vor alten Ergebnissen schützt](wissen/dotnet/dispatcher-abbruch-und-veraltete-ergebnisse.md).

Die Markdown-Originale unter [`wissen/`](wissen/) sind die Quelle der Website. [Aktueller Wochenbericht (2026-W50)](wochenberichte/2026-W50.md) · [Archiv](wochenberichte/) und [Handbuch-Quellenreview](wissen/agentic/handbuch-quellenreview.md) verweisen darauf, statt Inhalte zu kopieren.

[Redaktionsregeln](AGENTS.md) · [Website-Build](site/README.md) · [MIT-Lizenz](LICENSE) für dieses Repository. Für besprochene Projekte, Modelle und Datensätze gelten deren eigene Lizenzen.
