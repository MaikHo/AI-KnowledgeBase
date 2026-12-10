---
title: "IBM LLMON und n8n: Eingabe, JSON-Ausgabe und Berechtigungen getrennt prüfen"
kind: guide
updated: 2026-12-10
tags: [agentic, security, evaluation, local]
---

# IBM LLMON und n8n: Eingabe, JSON-Ausgabe und Berechtigungen getrennt prüfen

LLMON gibt einem dafür trainierten Modell mehr Struktur in der **Eingabe**. Daraus folgt weder eine garantiert korrekte JSON-**Ausgabe** noch die Erlaubnis, ein Werkzeug aufzurufen. Wer diese Eigenschaften getrennt prüft, kann die Idee auch ohne Modellwechsel in einem lokalen Workflow nutzen.

## Was IBM tatsächlich zeigt

Der [Formataufsatz v4](https://arxiv.org/abs/2603.22519v4) beschreibt LLMON als XML-artige Notation. Strukturgrenzen sind reservierte Spezialtoken im unterstützten Tokenizer; benannte Teile können als Eingabe, Aufgabe oder Anforderung voneinander unterschieden und über IDs miteinander verbunden werden. Das [Granite-Chat-Template](https://huggingface.co/blog/ibm-granite/llmon-an-llm-native-markup-language-now-in-granite#how-is-llmon-related-to-chat-templates) beschreibt, welche Instruktion zu welchen Daten gehört. Daten können dabei im Kontext stehen, ohne selbst als auszuführende Instruktion referenziert zu sein. Eigene XML-Tags in einem gewöhnlichen Prompt sind **nicht dasselbe**: Sie kennzeichnen Abschnitte für Menschen, liefern dem anderen Modell aber weder diese Tokenstruktur, noch ersetzen sie das passende Post-Training.

IBM stellt Granite 4.1 mit **3B und 8B als Preview** vor. Der [Post-Training-Preprint](https://arxiv.org/abs/2610.38120) berichtet für seine Benchmarks zu indirekter Prompt Injection einen Rückgang der Erfolgsraten von 53–100 % auf 0,02–5,6 %. Das sind von den Autorinnen und Autoren berichtete Werte für die untersuchten Aufgaben und Vergleichsmodelle, kein eigener Praxistest und keine Sicherheitsgarantie. Das Format unterstützt eine **gelernte** Trennung; es isoliert den Modellinhalt nicht wie ein Betriebssystem. Die [8B-Modellkarte](https://huggingface.co/ibm-granite/granite-4.1-8b-llmon-preview) ist ein Beleg für das angebotene Modell, nicht für die Kompatibilität der Vorschau mit einem bestimmten n8n- oder Ollama-Setup.

## Drei getrennte Verträge

| Grenze | Wofür sie zuständig ist | Was zusätzlich geprüft werden muss |
| --- | --- | --- |
| Eingabe zum Modell | Quelle, Instruktion und referenzierte Daten an der Modellgrenze unterscheiden. | Der Host bestimmt Herkunft und Auftrag. Fremde Daten dürfen keine Instruktion oder Freigabe werden. |
| Ausgabe aus dem Modell | JSON parsen und gegen ein festes Schema sowie fachliche Regeln prüfen. | JSON-Konverter können eine vorhandene Darstellung umwandeln; sie erzwingen nicht, dass die nächste Modellantwort das Schema erfüllt. Auch schemafähige Generierung belegt weder richtige Feldwerte noch die richtige Zuordnung zum Eingabedatensatz. |
| Wirkung eines Werkzeugs | Ein Dienst erlaubt oder verweigert die konkrete Aktion für Identität, Ressource und Zweck. | Ein JSON-Feld, ein Prompt oder eine Modell-ID darf diese Autorisierung nicht erteilen. Nur eine ausdrücklich erlaubte Aktion wird ausgeführt. |

## Ein n8n-Ablauf ohne unnötigen Agenten

1. **Aufgabe und Datensatz binden.** Einen fest definierten Extraktionsauftrag mit einer vom Workflow vergebenen Datensatz-ID verbinden. Dokumenttext bleibt Daten; die vertrauenswürdige ID wandert außerhalb des Prompts mit.
2. **Lokale Modellantwort anfordern.** Für einfache Extraktion den direkten Modellaufruf bevorzugen, etwa über ein unterstütztes [Ollama-Ausgabeschema](https://docs.ollama.com/capabilities/structured-outputs). Falls ein Agent wirklich nötig ist, nur dessen Endausgabe an eine separate Formatierungskette mit [Structured Output Parser](https://docs.n8n.io/integrations/builtin/cluster-nodes/sub-nodes/n8n-nodes-langchain.outputparserstructured/) übergeben. Laut [n8n-Dokumentation](https://docs.n8n.io/integrations/builtin/cluster-nodes/sub-nodes/n8n-nodes-langchain.outputparserstructured/common-issues) ist das zuverlässiger als direktes Parsen im Agenten; der Parser ist nicht für Zwischenschritte gedacht. Schema-Anforderung an den Provider und nachgeschaltetes Parsen sind unterschiedliche Mechanismen.
3. **Prüfen und sichtbar stoppen.** Erst syntaktisch und nach Schema prüfen, dann Eingabe-ID, Wertebereich und Pflicht-/Nullfälle gegen die fachliche Datenlage. Bei Fehlschlag einen eigenen Zustand mit Grund protokollieren; keine Schreibaktion und keine stille Reparatur. Falls nach gültiger Extraktion überhaupt eine Aktion folgt, entscheidet die Anwendung separat anhand der aktuellen Berechtigungen.

**Batch-Falle:** In n8n beziehen sich Ausdrücke in Sub-Nodes auf das erste Eingabeelement. Ein dynamischer Ausdruck im Parser kann dadurch den falschen Kontext verwenden, ohne dass JSON ungültig wird. Nach Möglichkeit ein statisches Schema verwenden. Wo ein Parser wirklich datenabhängige Parameter braucht, pro Aufruf genau ein Element übergeben oder die Zuordnung vor und nach dem Aufruf deterministisch auswerten. Das ist eine dokumentierte n8n-Eigenschaft, kein im Projekt ausgeführter Test.

## Synthetischer Vergleich für später

Dieselben Datensätze für beide Wege verwenden: A enthält als erwarteten Wert **17**, B **29**, C enthält keinen Wert. Soll: genau eine Antwort pro ID, A=17, B=29 und für C ein ausdrücklich zulässiges `null`. Eine schema-gültige Antwort mit A=17 und B=17 fällt durch. Eine fehlende oder doppelte ID fällt ebenfalls durch. Eine Zahl als Zeichenkette verletzt den hier vorgesehenen strikten Vertrag. Eine Zeitüberschreitung muss als Fehler sichtbar bleiben und darf nicht als korrekt fehlender Fachwert gewertet werden.

Zuerst den Prüfer mit festen Antworten vergleichen; erst in einem späteren freigegebenen Modelltest die gezählten gültigen, fachlich richtigen und richtig zugeordneten Antworten, Fehlgründe, Laufzeit, Modelleinstellungen, Zahl der Aufrufe und Budget erfassen. Bei dynamischen Sub-Node-Ausdrücken gezielt Batch gegen Einzelaufrufe vergleichen. Es wurde hier **kein** Modell installiert, kein Benchmark nachgestellt und kein Workflow verändert.

## Weiterführend und Quellen

- [Werkzeugverträge für kleine Modelle](tool-calling-kleine-modelle.md), [gemeinsames Tool-Eval für Python und C#](openai-cookbook-tool-eval-python-und-csharp.md) und [n8n als Workflow-Adapter](n8n-workflows-kein-agent-host.md).
- [Technisches Handbuch: Autorisierung an der Werkzeuggrenze](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/06_Berechtigungen.md). Der dortige Grundsatz bleibt auch bei LLMON unverändert.
- IBM: [Formatpapier v4](https://arxiv.org/abs/2603.22519v4), [Post-Training-Preprint](https://arxiv.org/abs/2610.38120), [Granite-Preview und Chat-Template](https://huggingface.co/blog/ibm-granite/llmon-an-llm-native-markup-language-now-in-granite), [8B-Modellkarte](https://huggingface.co/ibm-granite/granite-4.1-8b-llmon-preview). Abruf 10.12.2026.
