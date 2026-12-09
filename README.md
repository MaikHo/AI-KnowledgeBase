# AI-KnowledgeBase

**Technische Werkbank für Agenten, lokale KI und Softwareentwicklung.**

Hier sammeln wir keine Toolnamen um ihrer selbst willen. Die Notizen beantworten konkrete Fragen: Wie setzt ein Agent unterbrochene Arbeit fort? Wann sind lokale Modelle für Tool Calling zuverlässig genug? Und was passiert, wenn eine RAG-Freigabe mitten in einer Ausgabe widerrufen wird?

[Wissensplattform mit Suche öffnen](https://maikho.github.io/AI-KnowledgeBase/) · [Artikel auf GitHub](wissen/) · [Versuche nachbauen](beispiele/) · [Offene Forschungsfragen](BACKLOG.md)

## Wo möchtest du einsteigen?

| Wenn du … | Fang hier an |
| --- | --- |
| **Agenten entwerfen** willst | [Vibe Coding oder Agentic Software Engineering?](wissen/agentic/vibe-coding-agentic-engineering.md) · [Agent Loop, Workflow und Wiederanlauf](wissen/agentic/workflow-checkpoints.md) · [n8n als Workflow-Adapter](wissen/agentic/n8n-workflows-kein-agent-host.md) |
| **Kontext und Werkzeugaufrufe begrenzen** willst | [Kontext- und Run-Budgets](wissen/agentic/kontext-und-run-budgets.md) · [Tool Calling mit kleinen Modellen](wissen/agentic/tool-calling-kleine-modelle.md) · [Gemeinsames Tool-Eval für Python und C#](wissen/agentic/openai-cookbook-tool-eval-python-und-csharp.md) |
| **RAG und Projektgedächtnis** bauen willst | [Embeddings und gefilterte Vektorsuche](wissen/rag/lokale-embeddings.md) · [PDF-Suche mit Seitenherkunft](wissen/rag/dotnet-pdf-inhaltssuche.md) · [Architekturentscheidungen wiederfinden](wissen/rag/projektgedaechtnis-entscheidungen-relore.md) |
| **Modelle lokal betreiben** willst | [Ollama und LM Studio mit Python](wissen/lokal/openai-python-lokale-api-vertraege.md) · [Lokaler Chat-Adapter mit .NET](wissen/dotnet/openai-dotnet-lokaler-chat-adapter.md) · [Prefill und KV-Cache](wissen/dotnet/lokale-inferenz-prefill-und-kv-cache.md) |
| **MCP, Skills und Coding-Agenten** einordnen willst | [MCP-Transporte und Versionswahl](wissen/mcp/protokollverhandlung-und-transporte.md) · [Kuratierte Skill-Sammlungen](wissen/skills/kuratierte-skill-sammlungen.md) · [OpenCode, Qwen Code und Codex im Vergleich](wissen/agentic/coding-harness-erinnerung-nachweis-freigabe.md) |
| **Mit .NET, Avalonia oder ML arbeiten** willst | [Themenlandkarte zu C#/.NET](wissen/agentic/themenlandkarte-dotnet.md) · [Avalonia-Headless-Tests](wissen/dotnet/avalonia-headless.md) · [ML.NET-Klassifikator](wissen/dotnet/mlnet-klassifikation.md) · [ONNX-Provider nachweisen](wissen/dotnet/onnx-runtime-execution-provider-nachweis.md) |

Mehr zum Stöbern: [Hugging-Face-Werkzeuglandkarte](wissen/lokal/hugging-face-werkzeuglandkarte.md) · [Discord-Bot mit lokalem Ollama](wissen/dotnet/discord-werkbank-lokaler-ollama-bot.md) · [Lokale deutsche Transkription](wissen/dotnet/whisper-deutsche-transkription-abnehmen.md)

## Aus der Werkbank

- **RAG-Widerruf über zwei Gateways.** In [diesem Python- und C#-Labor](wissen/rag/widerruf-mehrere-gateways-und-proxy.md) blockiert eine frische Prüfung neue Ausgaben. Was der Testproxy bereits gelesen hat, kann trotzdem beim Client ankommen. Die [Quellenvertiefung zu PostgreSQL und nginx](wissen/rag/widerruf-postgresql-und-nginx.md) zeigt, welche Annahmen als Nächstes zu prüfen sind.
- **Abbruch schützt nicht vor veralteten UI-Ergebnissen.** [Tests mit Avalonia und asyncio](wissen/dotnet/dispatcher-abbruch-und-veraltete-ergebnisse.md) zeigen, warum auch der empfangende Kontext die Gültigkeit eines Ergebnisses prüfen sollte.
- **Mehr Parallelität ist nicht automatisch besser.** Die [.NET-Probe zum Admission-Limiter](wissen/dotnet/dotnet-inferenz-admission-limiter.md) zeigt gewichtete Wartelimits, Abbruch und Verdrängung in der Warteschlange.

## So liest du die Nachweise

- **Quellenbefund:** Was eine Spezifikation, Originaldokumentation oder eine konkrete Codeversion tatsächlich belegt.
- **Praxischeck:** Was wir selbst ausgeführt haben, mit Umgebung, Prüffällen und bekannten Grenzen. Synthetische Versuche sind keine Produktionsfreigabe.
- **Offen oder empfohlen:** Was noch geprüft werden muss oder eine begründete Architekturentscheidung ist.

Die Markdown-Originale liegen unter `wissen/<thema>/<slug>.md`. Der Pfad ist die stabile Referenz; die Website wird daraus gebaut. [Wochenberichte](wochenberichte/) und [Quellenkritik zum technischen Handbuch](wissen/agentic/handbuch-quellenreview.md) verlinken das Wissen, statt es zu duplizieren.

[Redaktionsregeln](AGENTS.md) · [Website-Build](site/README.md) · [MIT-Lizenz](LICENSE). Für besprochene Projekte, Modelle und Datensätze gelten deren eigene Lizenzen.
