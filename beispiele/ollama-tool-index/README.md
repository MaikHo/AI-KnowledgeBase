# Tool-ID, Streamindex und Zuordnung

Zwei getrennte Proben, ausschließlich synthetische Eingaben. Kein Modellserver, kein HTTP-Streaming, kein OpenCode-Lauf und keine Werkzeugausführung.

## Tatsächlicher Ollama-Konverter

Ollama v0.40.26, Commit `e26e8ad74e547a85e3c723c7410cee2ffe87cedf`, Go 1.26.12/Linux x64. Der eigene Test ruft die unveränderte Originalfunktion `ToStreamChunks` auf und prüft das tatsächlich serialisierte JSON (Index, ID, Name und Argumentwert). In einen separaten frischen Checkout kopieren:

```bash
git clone --branch v0.40.26 --depth 1 https://github.com/ollama/ollama.git ollama-probe
git -C ollama-probe rev-parse HEAD
cp beispiele/ollama-tool-index/tool_index_test.go ollama-probe/openai/knowledgebase_tool_index_test.go
(cd ollama-probe && go test -mod=readonly ./openai -run '^TestKnowledgeBaseToolIndex$' -count=1 -v)
```

Erwartet: sechs Untertests erfolgreich. Zweimal tatsächlich ausgeführt. Die Testdatei ist eigener Code, kein Bestandteil des Ollama-Repositories; dort werden native Antworten mit vorher festgelegten IDs/Indizes injiziert. Damit ist nicht nachgewiesen, welcher konkrete Modellparser diese IDs/Indizes erzeugt. Der Konverter gibt auch wiederholte oder leere IDs weiter; er ist keine Dispatcher-Validierung.

## Abstrakter Mehrdeutigkeitsnachweis

```bash
python3 beispiele/ollama-tool-index/ambiguity_probe.py
```

Erwartet: fünf Untertests. Die künstliche Folge hat zwei offene Argumentobjekte, je einen letzten Fragmentstring und keine zusätzliche Reihenfolgegarantie. Beide Zuordnungen sind syntaktisch und gemäß gewähltem Feldervertrag gültig. Explizite ID oder getrennte Indizes lösen den Gegenfall; kaputtes JSON und unbekannte ID ergeben keine Zuordnung. Dieses kleine Enumerationsorakel ist absichtlich kein SSE-Parser, kein Nachbau des OpenCode-Parsers und kein Beleg, dass Ollama solche offenen Fragmente erzeugt. Es zeigt, warum ein Adapter seine Annahme über Fragmentreihenfolge dokumentieren und bei fehlender eindeutiger Zuordnung nicht ausführen soll.

Quellen: [Ollama ToToolCalls/ToStreamChunks](https://github.com/ollama/ollama/blob/e26e8ad74e547a85e3c723c7410cee2ffe87cedf/openai/openai.go#L335-L451), [OpenCode 2.6.7 Änderung #74387](https://github.com/anomalyco/opencode/pull/74387).
