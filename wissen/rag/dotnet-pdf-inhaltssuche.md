---
title: ".NET-Dokumentenpipeline: PDF-Suche mit prüfbarer Seitenherkunft"
kind: guide
updated: 2026-12-09
tags: [dotnet, rag, pdf, embeddings, retrieval, provenienz]
---

# .NET-Dokumentenpipeline: PDF-Suche mit prüfbarer Seitenherkunft

**Kurzurteil:** Das Jellyfin-Beispiel zeigt eine nützliche Trennung: Die Anwendung besitzt Identität, Rechte und Darstellung. Ein Suchdienst erledigt Extraktion, Indexierung und Ranking. Wiederverwendbar ist der Vertrag zwischen diesen Teilen, nicht zwingend Jellyfin, Aspire oder Qdrant. Das Beispiel ist semantische Suche, keine fertige RAG-Anwendung.

## Direkt ausprobieren: Ist der Treffer auf der Seite sichtbar?

Öffne die [synthetische PDF mit drei Seiten](../../beispiele/pdf-ocr-routing/ocr-seitenbeleg.pdf) in deinem PDF-Viewer. Du brauchst dafür weder ein Sprachmodell noch eine Entwicklungsumgebung. Zähle die Seiten ab der ersten PDF-Seite, nicht nach einer eventuell aufgedruckten Seitennummer.

| Seite | Was du siehst | Was ein Parser aus der vorhandenen Textebene lesen kann |
| --- | --- | --- |
| 1 | `ORBITAL` | `ORBITAL`: Der Text steht auch in der PDF-Textebene. |
| 2 | `LANTERN` | Keinen Text: Das Wort ist Teil eines Bildes. |
| 3 | `WILLOW` | `PAPERCLOUD`: Die absichtlich falsche Textebene ist unsichtbar. |

Auf Seite 3 stimmt also die **Seitennummer**, aber der ausgelesene Text belegt kein sichtbares Zitat. Wenn du Poppler installiert hast, kannst du das getrennt prüfen: `pdftotext -f 3 -l 3 ocr-seitenbeleg.pdf -` zeigt den unsichtbaren Text, während du im Viewer `WILLOW` siehst. Die Suche im Viewer kann je nach eingebauter Texterkennung anders ausfallen.

**Für die eigene Dokumentensuche:** Gib neben dem Ausschnitt die Dokumentversion, die PDF-Seite und die Extraktionsmethode aus. Prüfe mindestens einen sichtbaren Solltreffer und einen falschen Treffer aus einer versteckten Textebene. Die [vollständige Laboranleitung mit Python und optionaler .NET-Folgeprobe](../../beispiele/pdf-ocr-routing/README.md) prüft zusätzlich, welche Seiten tatsächlich an OCR gehen.

## Fakten am geprüften Quellstand

[Microsofts Artikel](https://devblogs.microsoft.com/dotnet/jellyfin-semantic-search-dotnet-ai-stack/) und der dort verlinkte [Beispielstand `ebf7083`](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/README.md), geprüft am 07.12.2026. Der [Beispielcode steht unter MIT](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/LICENSE); Modellgewichte, transitive Komponenten und Demo-Medien separat prüfen. Das Plugin läuft laut Begleitartikel im .NET-10-Jellyfin-Host; der Dienst ist .NET 11. Die eingesetzten [DocumentExtraction-/DataIngestion-Pakete](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/Directory.Packages.props#L25-L35) sind in diesem Stand Preview. Das ist eine Quellenprüfung, kein eigener Build, Laufzeit-, Lizenz- oder Durchsatztest.

| Schritt | Beobachtung im Quellcode | Für eigene Systeme |
| --- | --- | --- |
| Seitenweise lesen | [PdfPig, Routing und Fallback](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/src/Jellyfin.SemanticDiscovery.SemanticService/Reading/PageReading.cs) sowie [ScannedPageFallback](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/src/Jellyfin.SemanticDiscovery.SemanticService/Reading/ScannedPageFallback.cs#L32-L91): vorhandene Textebene zuerst; bei höchstens der eingestellten Zeichenzahl Vision nur für die betroffene Seite; Parser- beziehungsweise Vision-Abschnitte wieder zusammenführen. Strukturierte Vision-Antwort mit Plain-Markdown-Ausweichpfad. | Wenig Text ist ein Indiz, keine OCR-Garantie. Extraktionsweg, Seitenstatus und Fehler mitführen; Markdown ist kein Ersatz für validierte Struktur. Vor Modellaufrufen Routen je Datenklasse zulassen, für rein lokalen Einsatz nur die lokale Route konfigurieren. Die Beispiel-Reihenfolge ist bei vorhandener Konfiguration Azure zuerst, Ollama danach. |
| Herkunft erhalten | [Ingestion](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/src/Jellyfin.SemanticDiscovery.SemanticService/Ingestion/BookIngestion.cs#L38-L70) setzt einen Header-Chunker mit 384 Token und schreibt SHA-256 und Seitenmetadaten. [PageNumberProcessor](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/src/Jellyfin.SemanticDiscovery.SemanticService/Ingestion/PageNumberProcessor.cs) bestimmt die Startseite über Textüberlappung. Der Dienst liefert Seite und Ausschnitt, [das Plugin](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/src/Jellyfin.SemanticDiscovery.Plugin/SemanticSearchProvider.cs) übergibt Jellyfin nur den Itemtreffer und Score. | Relevanter Treffer und prüfbares Zitat sind zwei Abnahmen. Für Dokumentensuche stabilen Dokumentbezeichner, Dateiversion, Seite bzw. Bereich bis zur Oberfläche transportieren. Bei mehrseitigen Chunks Quellbereiche an jedem Fragment erfassen statt nur die erste Seite. OCR-/Visiontext ist abgeleitet: Zitat am Original prüfen. |
| Neu indexieren | [BookIngestion](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/src/Jellyfin.SemanticDiscovery.SemanticService/Ingestion/BookIngestion.cs#L38-L70) überspringt bei gleicher PDF-SHA-256; [GetHashAsync](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/src/Jellyfin.SemanticDiscovery.SemanticService/Search/BookPages.cs#L37-L50) liest den Hash eines einzelnen vorhandenen Chunks. | Gleiche Bytes bedeuten nicht gleiche Extraktions- oder Indexversion. Eine eigene Indexgeneration versioniert Dokumenthash, Extraktor/OCR-Profil, Chunk-Vertrag und Embedding-Modell samt Revision. Erst einen vollständig geschriebenen und validierten Satz aktivieren. Der gezeigte Lookup allein beweist weder einen vollständigen Indexsatz noch atomaren Austausch nach Abbruch. |
| Suchen und Rechte prüfen | [Der Suchdienst](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/src/Jellyfin.SemanticDiscovery.SemanticService/Search/SemanticSearch.cs#L21-L57) fragt Medien und Seiten ab und begrenzt das zusammengeführte Ranking. [Das Plugin](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/src/Jellyfin.SemanticDiscovery.Plugin/SemanticSearchProvider.cs#L21-L57) prüft Sichtbarkeit und Typ danach. Die [Demo-API](https://github.com/luisquintanilla/jellyfin-semantic-discovery/blob/ebf708311952a5fa7b7f539c5db2ec440117a6b7/src/Jellyfin.SemanticDiscovery.SemanticService/Program.cs#L24-L47) liefert Seiten-/Snippetdaten und hat in diesen Endpunkten keine eigene Nutzerautorisierung. | Nicht als ungeschützten Dienst veröffentlichen. Dienstzugriff und objektbezogene Rechte separat durchsetzen. Der nachträgliche Filter kann die erlaubte Top-k-Liste unterfüllen; ein größerer Kandidatenpool kann helfen, garantiert aber keinen Recall. Für Agenten darf nur erlaubter Text in den Kontext gelangen. |


## Praxisprobe: Eine lange Textebene kann den sichtbaren Inhalt verfehlen

**Gemessen am 07.12.2026:** [Synthetische Dreiseiten-Fixture und Orakel](../../beispiele/pdf-ocr-routing/README.md), vollständig lokal. Seite 1 enthält einen kurzen digital gesetzten Titel, Seite 2 nur ein Rasterbild mit Text, Seite 3 ein Rasterbild plus absichtlich falsche unsichtbare Textebene. Die Suchspur verwendet SQLite FTS5, jede Seite behält ihre physische Seitennummer; keine Embeddings, keine generierten Antworten.

| Extraktionsregel | OCR-Seiten | Sichtbare Sollbegriffe mit richtiger Seite | Treffer für den unsichtbaren Fehlertext |
| --- | --- | --- | --- |
| Nur Textebene | keine | 1/3 | Seite 3 |
| OCR bei höchstens 16 Zeichen | 1, 2 | 2/3 | Seite 3 |
| OCR bei erkanntem Rasterbild | 2, 3 | 3/3 | keiner |

Die Längenregel schickt hier eine korrekte kurze Seite unnötig zur OCR und lässt einen nachweislich falschen langen Text stehen. Das Bildsignal ist in dieser Fixture wirksamer, aber keine allgemeine Ersatzregel: Eine normale Seite mit Logo oder Tabelle kann ebenfalls Rasterbilder enthalten. Eine produktive Route sollte vorhandene Textebene, Größe und Abdeckung von Bildern, Vorhandensein plausibler Glyphen sowie das Seitenbudget berücksichtigen. Bei Konflikten Ausgabemethode, Prüfstatus und Originalanker sichtbar machen; nicht still zwei Textebenen zusammenwerfen. Ein physisch richtiger Seitenanker beweist noch kein korrektes Zitat.

Die technische Trennung ist unabhängig von der Sprache des Hosts. [PdfPig beschreibt Grenzen von Content Order und Alternativen zur Layoutanalyse](https://github.com/UglyToad/PdfPig#extract-text); [pypdf beschreibt fehlerhafte OCR-Hintergrundebenen](https://pypdf.readthedocs.io/en/7.0.0/user/extract-text.html). Gemessen wurden Poppler, Tesseract und SQLite auf Linux, **nicht** PdfPig/.NET, Modell-Vision, Rankingqualität oder Leistung. Ein über zwei Seiten laufender Abschnitt, Indexgenerationen und dokumentbezogene Zugriffsrechte bleiben eigene Abnahmen.

## .NET-Folgeprobe: Ein Logo macht eine Textseite nicht zum Scan

**Gemessen am 08.12.2026:** [Ausführbare Folgeprobe](../../beispiele/pdf-ocr-routing/README.md#net-folgeprobe-digitaltext-neben-einem-dekorativen-bild) mit gelocktem PdfPig 0.1.16 unter .NET 10 auf Linux. Auf Seite 4 steht ein digitaler Titel neben einem Rasterlogo (1,39 % der Seitenfläche). Die Regel „jedes Bild“ rastert drei Seiten und verliert den Titel in dieser Fixture, weil sie den Parsertext durch das OCR-Ergebnis ersetzt. „Größtes Bildrechteck ≥ 50 %“ rastert nur die zwei Vollbildseiten und liefert alle vier sichtbaren Sollbegriffe auf der richtigen physischen Seite. Der absichtlich falsche Begriff aus der versteckten Textebene ist in beiden OCR-Spuren nicht mehr im Index. Reine Parserextraktion liefert 2/4 sichtbare Begriffe und den falschen Treffer.

**Folgerung:** OCR-Routing und Wahl der Indexquelle getrennt bewerten. Dass OCR aufgerufen wurde, bedeutet nicht, dass ihr Ergebnis einen guten Parsertext ersetzen sollte. Halte Kandidaten samt Extraktionsprofil und Konfliktstatus pro Seite getrennt, und prüfe sowohl fehlende echte als auch falsche Treffer vor Freigabe einer Indexgeneration. Die Bildfläche ist hier nur ein Testsignal, kein allgemein gültiger Schwellwert. Das ergänzt die getrennte Prüfung von Kandidaten und Ranking aus [Handbuch Kap. 8.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/05_Hybrid_Search_und_Reranking.md): Ein Ranking kann keinen Text wiederherstellen, den die Extraktion bereits verworfen hat.

## Ergänzung: PDF-Seiten mit vLLM und Aspire verarbeiten

Das [untersuchte vLLM-Beispiel](../dotnet/vllm-aspire-lokale-inferenz-und-pdf.md) rendert alle PDF-Seiten und gibt dem Vision-Modell Bilder. Es ist eine Referenz für austauschbare Extraktion, nicht für das automatische Erkennen schwacher Textebenen oder für nachgewiesene Seitenherkunft im Index.

## Kleinster sinnvoller Folgeversuch

**Weiter offen:** PdfPig mit lokaler OCR ist für die synthetischen Einzelseiten geprüft; Modell-Vision, Chunks über Seitengrenzen und der Wechsel der Indexgeneration sind noch offen. Geplant sind drei synthetische PDFs: Textseite, Bildscan ohne Textlayer und gemischtes Dokument (mit kurzen normalen Seiten sowie einem Abschnitt über eine Seitengrenze). Gleiche Fragen mit bekannten Seitenankern in zwei Spuren ausführen: PdfPig plus exakte Textsuche gegen PdfPig mit selektivem lokalem OCR/Vision und semantischer Suche. Geplante Beobachtungen: Modellaufrufe und Fehlklassifikationen je Seite, korrekte Quellenanker, Recall@k gegen bekannte erlaubte Treffer, und null nicht freigegebene Texte im tatsächlichen Kontext. Bei gleicher Datei Extraktionsparameter ändern und Teilindex simulieren: richtige Generation neu aufbauen, alten Index erst bei vollständig geprüftem Ersatz umschalten. Keine Cloud-Ersatzroute und keine echten Dokumente.

Weiterführend: [ACL und Recall getrennt messen](lokale-embeddings.md#gefilterte-suche-zugriff-und-recall-getrennt-messen) und [Handbuch Kap. 8.3 zu Chunking und Quellenposition](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/03_Chunking.md). Für ein kleines Projekt würde ich erst den Quellenanker und die FTS-Baseline bauen. Einen eigenen Suchdienst erst hinzufügen, wenn die OCR-Abhängigkeiten, gemeinsame Nutzung oder Isolationsgrenze ihn rechtfertigen.
