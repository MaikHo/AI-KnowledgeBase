---
title: "NVIDIA DLI: Strukturierte Antworten prüfen und RAG-Fehler eingrenzen"
kind: guide
updated: 2026-12-10
tags: [evaluation, rag, python, dotnet]
---

# NVIDIA DLI: Strukturierte Antworten prüfen und RAG-Fehler eingrenzen

Eine Modellantwort kann gültiges JSON sein und trotzdem auf den falschen Beleg zeigen. Die öffentlichen NVIDIA-DLI-Notebooks zeigen, wie Antworten und Werkzeugargumente strukturiert werden. Die separate RAG-Blueprint-Dokumentation hilft zu unterscheiden, ob bereits die Suche scheitert oder erst die Antwort. Für einen ersten Test braucht man weder einen Anbieteraccount noch ein Modell: Fest vorgegebene Modellantworten und Suchtreffer reichen, um die Prüfung selbst zu testen.

## Was öffentlich geprüft wurde

| Fundstelle | Was der Code zeigt | Was daraus nicht folgt |
| --- | --- | --- |
| [41 – Structured Output](https://github.com/NVDLI/llm-applications-with-prompt-engineering/blob/09bb840671e5141ac149ca1266538b996b1d2467/course_content/tutorials/4-Structured-Output/41-Structured-Output.ipynb) | Gewöhnlichen Modelltext mit `json.loads` oder einem LangChain-Parser als JSON lesen. | Geparstes JSON hat weder automatisch die erforderlichen Felder noch richtige Inhalte. |
| [42 – Pydantic](https://github.com/NVDLI/llm-applications-with-prompt-engineering/blob/09bb840671e5141ac149ca1266538b996b1d2467/course_content/tutorials/4-Structured-Output/42-Pydantic.ipynb) | Ein Pydantic-Modell liefert Formatvorgaben für den Prompt; `PydanticOutputParser` prüft die Antwort. Das Notebook unterscheidet ausdrücklich Typprüfung und sachlich belegte Werte. | Formatvorgaben im Prompt erzwingen die Generierung nicht. Welche Werte akzeptiert werden, hängt von den tatsächlichen Regeln des Pydantic-Modells ab. |
| [43 – Document Tagging](https://github.com/NVDLI/llm-applications-with-prompt-engineering/blob/09bb840671e5141ac149ca1266538b996b1d2467/course_content/tutorials/4-Structured-Output/43-Document-Tagging.ipynb) | Verschachtelte Objekte und Listen werden über `with_structured_output` aus Text extrahiert. | Der Aufruf sagt allein nicht, ob ein anderer Provider JSON-Schema nativ unterstützt, über Tool Calling umsetzt oder die Anfrage ablehnt. |
| [51 – Tool Calling](https://github.com/NVDLI/llm-applications-with-prompt-engineering/blob/09bb840671e5141ac149ca1266538b996b1d2467/course_content/tutorials/5-Tools/51-Tool-Calling.ipynb) und [52 – Agents](https://github.com/NVDLI/llm-applications-with-prompt-engineering/blob/09bb840671e5141ac149ca1266538b996b1d2467/course_content/tutorials/5-Tools/52-Agents.ipynb) | Werkzeugargumente bekommen ein eigenes Schema. Kapitel 51 trennt den Modellvorschlag vom Aufruf; Kapitel 52 zeigt die Übergabe der Werkzeugergebnisse im Agent Loop. | Ein formal gültiges Argument ist keine Berechtigung. Der Host prüft Werkzeug, Parameter, Projektzugriff und gegebenenfalls Freigabe vor einer tatsächlichen Aktion. Nicht jede Antwort braucht ein Werkzeug. |

Das [öffentliche Workshop-Repository](https://github.com/NVDLI/llm-applications-with-prompt-engineering/blob/09bb840671e5141ac149ca1266538b996b1d2467/README.md) erlaubt Einsicht ohne Anmeldung. Die betreffenden Notebooks sind als kombinierte Werke gekennzeichnet: Codezellen **Apache-2.0**, Markdown- und Rohzellen **CC BY 4.0**. Der [Lizenztext](https://github.com/NVDLI/llm-applications-with-prompt-engineering/blob/09bb840671e5141ac149ca1266538b996b1d2467/LICENSE) nimmt ausdrücklich gekennzeichnete proprietäre Inhalte sowie nicht neu lizenzierte Drittinhalte aus. Die [Blueprint-Evaluationsseite](https://github.com/NVIDIA-AI-Blueprints/rag/blob/7406dc7dedd6a2405d10a70b1fd401e0318e1495/docs/evaluate.md) trägt eine eigene **Apache-2.0**-Kennzeichnung. Diese Aussagen betreffen das jeweils gelesene Material, nicht Modellgewichte, Plattform oder Inferenzdienst.

Der Repository-Workshop verwendet standardmäßig einen gehosteten, OpenAI-kompatiblen NVIDIA-Endpunkt mit API-Key. Ein alternativer Endpunkt ist laut README konfigurierbar; dessen Unterstützung für die benötigten Modelle und Aufrufformen muss separat geprüft werden. Der [NVIDIA-Onlinekatalog](https://www.nvidia.com/en-eu/training/online/) und der [offizielle Lernpfad](https://www.nvidia.com/en-us/learn/learning-path/generative-ai-llm/) listen Angebote für RAG. Die eigentlichen Übungen des gelisteten RAG-Einstiegskurses wurden hier nicht öffentlich gelesen. Die folgenden Prüffälle stammen aus einer eigenen Ableitung der **separaten** Blueprint-Dokumentation, nicht aus diesem Kurs. „Kostenfrei gelistet“ ist kein Nachweis für freien Zugriff ohne Konto oder für grenzenlosen Inferenzzugang.

## Ein gemeinsamer Antwortvertrag für Python und .NET

Das Beispiel beantwortet eine Frage zu einem synthetischen Regelwerk. Für eine beantwortete Frage muss die Ausgabe `status: "answered"`, einen ganzzahligen Wert `days` und mindestens eine `evidenceIds` enthalten. Für fehlende Belege gilt `status: "insufficient_evidence"`, `days: null` und eine leere Liste. In beiden Fällen sind alle drei Schlüssel Pflicht; zusätzliche Schlüssel sind nicht zulässig. Die fachliche Prüfung kennt die tatsächlich gefundenen IDs und die Testreferenz. Welcher Inhalt autoritativ ist, bestimmt der Anwendungscode, nicht der Modelltext.

| Schritt | Python / LangChain | C# / .NET |
| --- | --- | --- |
| Schema anfordern | Pydantic-Modell und `with_structured_output` für einen kompatiblen Modelladapter; LangChain dokumentiert außerdem `ProviderStrategy` und `ToolStrategy` für Agenten. | `IChatClient.GetResponseAsync` mit `ChatOptions.ResponseFormat = ChatResponseFormat.ForJsonSchema(...)`; separat prüfen, ob der Adapter dies bis zum Provider weitergibt. |
| Antwort lesen | Rohantwort separat prüfen, bei Pydantic strikte Typen und `extra="forbid"` konfigurieren; bei explizitem `null` für Pflichtfelder keinen Default verwenden. | `System.Text.Json` mit expliziten Namen, erforderlichen Feldern und `JsonUnmappedMemberHandling.Disallow`; für diesen kleinen Vertrag Typen, Nullfälle und Listen zusätzlich prüfen. Deserialisierung ist kein allgemeiner JSON-Schema-Validator. |
| Fachlich entscheiden | Status und Wert mit den Datensätzen des Testfalls vergleichen; IDs müssen aus dem Suchergebnis stammen und die Aussage stützen. | Dieselben Daten und Grenzfälle als gemeinsame Fixtures verwenden. Keine Speicherung allein aufgrund eines erfolgreichen Parsers. |

Empfohlener Fehlerpfad: Parse-/Schemafehler (etwa eine Zeichenkette statt Zahl), nicht vorhandenen Beleg und inhaltlich nicht gedeckten Wert getrennt ausweisen. Bei Timeout oder Abbruch den Transportfehler nicht als fehlenden Beleg etikettieren. Ungültige Antworten nie als erfolgreicher Vorgang speichern. Ein späterer begrenzter Wiederholungsversuch ist optional und separat zu messen; die Testreferenz darf dem Modell nicht als versteckter Teil des Prompts vorgegeben werden.

## RAG in vier getrennten Fragen bewerten

Der [NVIDIA RAG Blueprint](https://github.com/NVIDIA-AI-Blueprints/rag/blob/7406dc7dedd6a2405d10a70b1fd401e0318e1495/docs/evaluate.md) nennt Context Recall, Context Relevancy, Response Groundedness und Answer Accuracy; die Dokumentation verweist auf unterschiedliche Notebooks für Recall bzw. die anderen Metriken. Für die kleine Übung unten sind bewusst einfachere, deterministische Kriterien gewählt. Sie sind **keine** Reimplementierung der gleichnamigen Ragas-Metriken.

1. **Retrieval-Recall@k:** Welche zuvor annotierten relevanten Beleg-IDs stehen unter den ersten `k` Suchtreffern? `gefundene relevante IDs / alle relevanten IDs`. Ohne annotierte relevante Belege ist Recall hier nicht definiert.
2. **Relevanz der Treffer:** Wie viele der tatsächlich zurückgegebenen Treffer betreffen die Frage? Ein Nebendokument kann thematisch ähnlich und für die Antwort trotzdem nutzlos sein.
3. **Quellengrundlage (Groundedness):** Decken die konkret zitierten, tatsächlich gefundenen Passagen jede wesentliche Aussage? Die bloße Existenz einer ID reicht nicht.
4. **Fachliche Richtigkeit (Accuracy):** Stimmt der Wert zur festgelegten Referenz und zum Geltungsbereich? Eine richtige Zahl ohne tragfähigen Beleg besteht die Referenzprüfung, nicht aber die Quellengrundlage.

| Synthetischer Fall | Fester Suchtreffer und Modellantwort | Erwartete Auswertung |
| --- | --- | --- |
| Gültig und belegt | Top 2: R1 „Standardfrist 14 Tage“, X1 ohne Frist. Antwort: 14 mit R1. | Recall 1/1; Relevanz 1/2; belegte und richtige Antwort. |
| Richtige Zahl ohne tragfähigen Beleg | Top 1: X1 ohne Frist. Antwort: 14 mit X1; Testreferenz stammt aus dem nicht gefundenen R1. | Recall 0/1; Relevanz 0/1; Quellengrundlage negativ, Zahlenwert stimmt zufällig mit der Referenz überein. Ablehnen. |
| Richtiger Beleg gefunden, falscher Wert ausgegeben | Top 1: R1 „Standardfrist 14 Tage“. Antwort: 30 mit R1. | Recall 1/1 und Relevanz 1/1; Aussage nicht gedeckt und fachlich falsch. Ablehnen. |
| Frage außerhalb der Wissensbasis | Keine belegte Zuständigkeit für den gefragten Sonderfall; der einzige Treffer X1 beantwortet die Frage nicht. Antwort: `insufficient_evidence`, `null`, leere Liste. | Recall nicht anwendbar; Relevanz 0/1. Korrekte Enthaltung, keine belegpflichtige Behauptung. |
| Falscher Feldtyp | Top 1: R1; `days` enthält `"14"` statt `14`. | JSON ist gültig, der Vertrag ist verletzt. Antwortbewertung stoppen, nicht als Retrieval-Fehler zählen. |

Zuerst die Fixtures ohne LLM ausführen; danach, falls separat gewünscht, denselben Prüfsatz mit festgehaltenen Versionen, Modell, Adapter und `k` wiederholen. Messgröße für den Ansatz: Anzahl der gültigen Antworten, der belegten Antworten, der fachlich richtigen Antworten und korrekter Enthaltungen getrennt zählen. Kein Mittelwert soll den Fehler verdecken, dass formal saubere Antworten nicht auf die gefundenen Belege passen.

## Vertiefungen und Grenzen

- [Gemeinsames Tool-Eval für Python und C#](../agentic/openai-cookbook-tool-eval-python-und-csharp.md) prüft Werkzeuge über denselben Vertrag. [Tool Calling mit kleinen Modellen](../agentic/tool-calling-kleine-modelle.md) behandelt die Grenzen des Modellverhaltens.
- [Hugging Face Cookbook: RAG-Evaluation](hugging-face-cookbook-rag-evaluation.md) erweitert den Vergleich um getrennte Tests für Suche und Generierung. [Lokaler Chat-Adapter mit .NET](../dotnet/openai-dotnet-lokaler-chat-adapter.md) zeigt den Provider-Rand.
- Das [Handbuchkapitel zur Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) liefert die Grundlage für wiederholbare Prüffälle. Hier geht es konkreter um getrennte Nachweise für Format, Beleg und fachliche Antwort.
- CUDA und Jetson separat vertiefen: Der NVIDIA-Katalog führt einen CUDA-Einstieg; der [Jetson-Einstieg](https://developer.nvidia.com/embedded/learn/getting-started-jetson) ist für Edge-Geräte mit eigener Hardware und Softwarebasis gedacht. Beides ist für die hier gezeigten Vertragsprüfungen kein Einstiegshindernis.
- **Prüfgrenze:** Quellensichtung und Entwurf synthetischer Fälle. Keine Notebooks gestartet, kein Ragas-Lauf, kein Modellaufruf, kein Kurskonto und keine neue Software installiert.

## Quellen

- NVIDIA: [DLI-Workshop und Nutzungsbedingungen für den Inferenzzugang](https://github.com/NVDLI/llm-applications-with-prompt-engineering/blob/09bb840671e5141ac149ca1266538b996b1d2467/README.md), [Lizenzaufteilung](https://github.com/NVDLI/llm-applications-with-prompt-engineering/blob/09bb840671e5141ac149ca1266538b996b1d2467/LICENSE), [öffentlicher DLI-Katalog](https://www.nvidia.com/en-us/training/open-source/).
- NVIDIA: [RAG Blueprint: Evaluationsdokumentation](https://github.com/NVIDIA-AI-Blueprints/rag/blob/7406dc7dedd6a2405d10a70b1fd401e0318e1495/docs/evaluate.md); [RAG-Lernpfad](https://www.nvidia.com/en-us/learn/learning-path/generative-ai-llm/).
- LangChain: [Structured Output](https://docs.langchain.com/oss/python/langchain/structured-output).
- Microsoft: [IChatClient](https://learn.microsoft.com/en-us/dotnet/ai/ichatclient), [ForJsonSchema](https://learn.microsoft.com/dotnet/api/microsoft.extensions.ai.chatresponseformat.forjsonschema), [Pflichtfelder bei der Deserialisierung](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/required-properties) und [unbekannte Felder zurückweisen](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/missing-members).
