---
title: "vLLM und Aspire: lokales Modellserving und PDF-Extraktion trennen"
kind: guide
updated: 2026-12-24
tags: [vllm, aspire, dotnet, lokalinferenz, rag, dokumentextraktion]
---

# vLLM und Aspire: lokales Modellserving und PDF-Extraktion trennen

**Stand 09.12.2026 · Quellcode geprüft, nicht ausgeführt.** [Microsofts .NET-Blog zum Beispiel](https://devblogs.microsoft.com/dotnet/vllm-dotnet-aspire/) und der [versionierte Beispielcode](https://github.com/luisquintanilla/vllm-dotnet-aspire/tree/4bb98aea25439c0108d536643929b7969a9addb3) zeigen eine lokale Blazor-RAG-Anwendung. Azure Container Apps sind eine zusätzliche Veröffentlichungsvariante, keine Voraussetzung für die lokale Ausführung. Das Beispiel ist [MIT-lizenziert](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/LICENSE); Lizenzbedingungen für konkrete Modelle, Images und Abhängigkeiten separat prüfen.

## Welche Komponente macht was?

| Komponente | Aufgabe im geprüften Stand |
| --- | --- |
| [Aspire AppHost](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/VllmChat.AppHost/AppHost.cs) | Startet zwei vLLM-Instanzen, verbindet die Anwendung damit und wartet auf die Modellbereitschaft. Das GPU-Profil setzt standardmäßig auf Qwen3-VL-8B-Instruct, das CPU-Profil auf Qwen3-VL-2B-Instruct. Die getrennte Embedding-Instanz verwendet Qwen3-Embedding-0.6B auf der CPU. |
| [Blazor-DI und Extraktion](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/VllmChat.Web/Program.cs) | `IChatClient` für Chat, Tool Calling und den Extraktionsadapter; `IEmbeddingGenerator` für Vektoren. Die beiden Endpunkte und Fähigkeiten sind getrennt. Das Tool-Parsing wird für die gezeigte Modellkonfiguration ausdrücklich am Server aktiviert. |
| [PDF-Rendering](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/VllmChat.Web/Services/Ingestion/PdfPageRenderingClient.cs) | Puffert das PDF und rendert jede Seite standardmäßig mit 150 dpi zu PNG. Das Modell verarbeitet **Bilder**, nicht die PDF-Datei selbst. |
| [Dokumentreader](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/VllmChat.Web/Services/Ingestion/DocumentReader.cs) und [Indexaufbau](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/VllmChat.Web/Services/Ingestion/DataIngestor.cs) | Übergibt jedes PDF an die Extraktion, Markdown dagegen direkt an den Reader. Gerendertes und transkribiertes Material landet über Markdown und semantisches Chunking im lokalen SQLite-Vektorindex. Die automatische Entscheidung „Textebene oder Bildpfad?“ fehlt im Beispiel. |

Aspire ist der Start- und Verdrahtungsrahmen, vLLM der Inferenzserver. Weder Aspire noch Azure sind Voraussetzung dafür, dass ein Client mit einem passend bereitgestellten vLLM-Endpunkt sprechen kann. [vLLM: Multimodale Eingaben](https://docs.vllm.ai/en/stable/features/multimodal_inputs/). Der [AppHost](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/VllmChat.AppHost/AppHost.cs) legt lokale Modell-Volumes an, verwendet aber beim Publish die separate Azure-Konfiguration. Der [Companion-README](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/README.md#run-locally) berichtet, dass im beschriebenen CPU-Versuch die PDF-Transkription die Client-Zeitgrenze überschreitet und deshalb nur Markdown-Daten durchsuchbar werden. Das ist keine eigene Laufzeitmessung, und „der Container ist bereit“ heißt nicht „die PDF-Erfassung funktioniert“.

## Was ich für ein lokales System übernehmen würde

- **PDF-Auswahl im Hintergrund:** Textebene prüfen und geeignete Textseiten deterministisch extrahieren. OCR oder Vision gezielt für Seiten einsetzen, bei denen die sichtbaren Informationen anders nicht zuverlässig erfasst werden. Weder der Benutzer noch ein Sprachmodell muss den Dateityp erraten. Dateigröße, Seitenzahl, Auflösung und Warteschlange begrenzen; Teilergebnisse kenntlich machen. [Getestete PDF-Routing-Fixtures](../rag/dotnet-pdf-inhaltssuche.md).
- **Seitenherkunft durchhalten:** Im Beispiel bekommt der VLM-Aufruf einen temporären Suffix `#page=…`. Anschließend werden die Abschnitte zusammengeführt und der [Markdown-Serializer](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/VllmChat.Web/Services/Ingestion/ExtractionMarkdown.cs) schreibt keinen maschinenlesbaren Seitenanker mit. Der Reader reicht das Ergebnis unter der ursprünglichen Dokument-ID an die Chunking-Stufe weiter. Deshalb im eigenen System Dokumentrevision, Seite und Extraktionsweg **am Chunk** speichern und die Fundstelle durch Readback abnehmen. Das konkretisiert [Handbuch Kap. 8.3 zu Chunking und Herkunft](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/03_Chunking.md); eine plausible Antwort ist kein Quellenbeleg.
- **Nicht blind als Vorlage ausrollen:** Das Demo verwendet einen Ordner unter `wwwroot` und schaltet sensible Telemetriedaten in Development ein. Private Dokumente außerhalb öffentlich ausgelieferter Pfade ablegen, Telemetrieinhalte standardmäßig sperren und den Ingress sowie die Netzwerkziele ausdrücklich begrenzen. Die [Web-Projektdatei](https://github.com/luisquintanilla/vllm-dotnet-aspire/blob/4bb98aea25439c0108d536643929b7969a9addb3/VllmChat.Web/VllmChat.Web.csproj) zielt auf .NET 11 und bindet Preview-Pakete für Extraktion und Ingestion. Daraus folgt kein fertiger .NET-10- oder Produktionspfad.

### Empfohlener Entscheidungsfluss pro PDF-Seite

Das folgende Diagramm beschreibt den **eigenen Entwurf**, nicht den Ablauf des oben untersuchten Aspire-Beispiels. Das Beispiel rendert alle PDF-Seiten; die Auswahl nach der Qualität der Textebene ist eine zusätzliche Entscheidung.

```mermaid
flowchart TD
    A["PDF-Seite"] --> B{"Textebene brauchbar?"}
    B -->|Ja| C["Text direkt lesen"]
    B -->|Nein oder unsicher| D["OCR oder Vision"]
    C --> E{"Ergebnis geprüft?"}
    D --> E
    E -->|Ja| F["Chunk mit Seite und Revision"]
    E -->|Nein| G["Fehler vermerken"]
```

**Textalternative:** Eine geeignete Textebene direkt lesen, sonst gezielt OCR oder Vision verwenden. Beide Wege brauchen eine Ergebnisprüfung. Nur das geprüfte Ergebnis mit physischer PDF-Seite, Dokumentrevision und Extraktionsweg in den Index schreiben. Unsichere beziehungsweise fehlgeschlagene Seiten als solche erfassen, nicht als verifizierte Fundstelle ausgeben. Die [synthetischen PDF-Fixtures](../rag/dotnet-pdf-inhaltssuche.md#praxisprobe-eine-lange-textebene-kann-den-sichtbaren-inhalt-verfehlen) zeigen, weshalb die Anzahl der Zeichen allein kein hinreichendes Qualitätsmerkmal ist.

**Kleinste Vergleichsprobe, noch nicht ausgeführt:** Eine synthetische PDF mit Textseite, Scan und Tabelle vorlegen. In C# den Chat-/Embedding-Vertrag hinter `IChatClient` und `IEmbeddingGenerator` prüfen; in Python dieselben Modell-IDs und Eingaben unabhängig an die dokumentierten vLLM-Endpunkte schicken. Negative Fälle sind Zeitüberschreitung einer Seite, falsche Modell-ID und eine erfundene oder fehlende Fundstelle. Danach erst Ollama und vLLM auf derselben Hardware bei gleichen Modellgewichten bzw. klar dokumentierten Unterschieden vergleichen: Zeit bis zum ersten Text, p95 und Speicherspitze mit und ohne gleichzeitigen Dokumentenlauf. Kein Rückschluss von Modellgröße oder Marketingaussage auf Tool-Calling-Zuverlässigkeit oder gleichzeitige Nutzerzahl.

## Gemeinsam genutztes Serving ist keine Mandantentrennung

**Quellenstand 11.12.2026:** Die [vLLM-Betriebshinweise für v0.35.0](https://docs.vllm.ai/en/v0.35.0/usage/security/) unterscheiden serverseitige Mandantentrennung von Schutzmaßnahmen einzelner Caches. `cache_salt` begrenzt, welche Anfragen Prefix-Cache-Blöcke gemeinsam nutzen. Es trennt aber nicht Scheduler, Prozess oder Anwendungsspeicher. Für voneinander zu isolierende Mandanten getrennte Instanzen vorsehen. Bei bewusst gemeinsamem Betrieb Nutzer am Gateway authentifizieren und Cache-Kennungen dort anhand des ermittelten Mandanten begrenzen, nicht frei vom Request übernehmen. Die Zugriffsprüfung auf Dokumente bleibt beim Anwendungsdienst, wie im [Handbuch Kap. 6.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/06_Berechtigungen.md) für Ressourcen und Aktionen beschrieben.

Das ist ein defensiver Betriebsentwurf, kein Test des Aspire-Beispiels und keine Aussage über Mandantentrennung bei Ollama. Eine spätere Abnahme prüft getrennt, ob der Gateway Cache-Kennungen dem angemeldeten Mandanten zuordnet und ob fremde Dokumente unabhängig von Cache- oder Antwortzustand schon an der Anwendungsgrenze abgewiesen werden. Kein vLLM-Dienst dafür gestartet.
