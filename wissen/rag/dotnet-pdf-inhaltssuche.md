---
title: ".NET-Dokumentenpipeline: PDF-Suche mit prüfbarer Seitenherkunft"
kind: guide
updated: 2026-12-24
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

### PDF-Seite, Parserindex und Seitenlabel sind verschiedene Angaben

[PdfPig 0.1.16](https://github.com/UglyToad/PdfPig/blob/a7bb35662bbbf405efddad50aedc9bcdcf515afc/src/UglyToad.PdfPig/PdfDocument.cs#L161-L165) zählt bei `GetPage` ab **1**. [pypdf 7.3.1](https://pypdf.readthedocs.io/en/stable/modules/PdfReader.html#pypdf.PdfReader.get_page) zählt bei `get_page` ab **0** und stellt [die Seitenlabels](https://pypdf.readthedocs.io/en/stable/modules/PdfReader.html#pypdf.PdfReader.page_labels) separat in Dokumentreihenfolge bereit. Damit können C# und Python denselben Treffer liefern, obwohl ihre API-Argumente verschieden sind.

**Vertrag für den Quellenlink:** Dokumentrevision und physische PDF-Position ab 1 speichern. Den Parserindex an der Adaptergrenze umrechnen. Das Label separat für die Anzeige speichern, falls verfügbar, und nicht mit einer aufgedruckten Fußzeile gleichsetzen. Beispiel: Ein Dokument beginnt mit den Labels `i`, `ii`, `1`. Wer das Kapitel auf der dritten PDF-Seite zitiert, gibt „PDF-Seite 3 (Label 1)“ an. Der C#-Parser erhält 3, der Python-Parser 2. Den Ausschnitt anschließend auf genau dieser Seite im Viewer gegenprüfen; die Positionsübereinstimmung allein bestätigt kein sichtbares Zitat.

Quellenprüfung am 14.12.2026. Das Beispiel wurde zunächst als Fixture geplant; die folgenden Gegenproben prüfen die physische Position bei wiederholten Labels.

Ergänzung für den direkten PDF-Link: [RFC 8118, Abschnitt 3](https://www.rfc-editor.org/rfc/rfc8118.html#section-3) beschreibt `#page=3` als Sprung zur dritten physischen Seite, nicht zum Seitenlabel „3“. `nameddest` bezeichnet dagegen ein im PDF definiertes Sprungziel, kein Seitenlabel. [PDF.js 5.4.624](https://github.com/mozilla/pdf.js/blob/384c6208b257e81fa7bcd4e59dc100e3c99d9528/web/pdf_link_service.js#L332-L421) verarbeitet die Parameter getrennt. Auch ein numerisches Label kann an mehreren Stellen vorkommen: Bei den Labels `i`, `1`, `1` meint `#page=3` weiterhin die letzte Seite. Deshalb die PDF-Position und Revision aus der Trefferherkunft verwenden und die Seitenangabe zusätzlich als Text anzeigen. Ob ein Link im konkret verwendeten Viewer zur richtigen Seite springt, ist separat zu prüfen.

Eigene Gegenprobe mit pypdf 7.3.1: Drei synthetische Seiten mit den Labels `i`, `1`, `1` über einen Schreib-/Lesezyklus geprüft. Das Label „1“ war nicht eindeutig; die dritte Seite blieb über Parserindex `2` erreichbar. RFC und PDF.js-Code geprüft; kein Viewer- oder OCR-Versuch.

### Praxisprobe: C# und Python lesen dieselbe physische Seite

24.12.2026: Die [reproduzierbare Gegenprobe](../../beispiele/pdf-ocr-routing/README.md#c-und-python-physische-position-bei-wiederholten-seitenlabels) erzeugt eine PDF mit drei deutlich verschiedenen Texten und den Labels `i`, `1`, `1`. Das gelockte C#-Programm mit PdfPig 0.1.16 liest alle Seiten über `GetPages()`; [dessen Implementierung](https://github.com/UglyToad/PdfPig/blob/v0.1.16/src/UglyToad.PdfPig/PdfDocument.cs) ruft die 1-basierten `GetPage`-Positionen auf. Python mit pypdf 7.3.1 liest dieselben PDF-Bytes über die 0-basierten Indizes und zusätzlich die Labels.

| Physische PDF-Seite (`Page.Number` in C#) | Python-Index | PDF-Label | In beiden Parsern extrahierter Text |
| --- | --- | --- | --- |
| 1 | 0 | `i` | `ALPHA` |
| 2 | 1 | `1` | `BRAVO` |
| 3 | 2 | `1` | `CHARLIE` |

Beide vollständigen Läufe lieferten dieselben Ergebnisse. Eine Abbildung, die das Label `1` als eindeutigen Schlüssel verwendet, kann die Seiten 2 und 3 nicht mehr zuverlässig unterscheiden. Speichere deshalb die physische Position mit der Dokumentrevision; das Label ist eine Anzeigehilfe, kein Fremdschlüssel. Die Probe belegt weder einen tatsächlichen Viewer-Sprung noch OCR oder die Behandlung beliebiger PDF-Strukturen.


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

### Zweispaltige PDFs: Die richtige Seite ist noch kein richtiges Zitat

**Quellenprüfung am 13.12.2026, PdfPig 0.1.16.** Die vorhandene [.NET-Probe](../../beispiele/pdf-ocr-routing/Program.cs) nutzt den [ContentOrderTextExtractor](https://github.com/UglyToad/PdfPig/blob/a7bb35662bbbf405efddad50aedc9bcdcf515afc/src/UglyToad.PdfPig.DocumentLayoutAnalysis/TextExtractor/ContentOrderTextExtractor.cs). Er fügt aus den vorhandenen PDF-Zeichen lesbaren Text zusammen, orientiert sich dabei aber an ihrer Reihenfolge im Dokument. Damit ist nicht geprüft, ob ein Textausschnitt die sichtbare Spaltenreihenfolge wahrt. Für eine alternative Spur bietet dieselbe Version [Blocksegmentierung](https://github.com/UglyToad/PdfPig/blob/a7bb35662bbbf405efddad50aedc9bcdcf515afc/src/UglyToad.PdfPig.DocumentLayoutAnalysis/PageSegmenter/RecursiveXYCut.cs) und eine [heuristische Lesereihenfolge für Blöcke](https://github.com/UglyToad/PdfPig/blob/a7bb35662bbbf405efddad50aedc9bcdcf515afc/src/UglyToad.PdfPig.DocumentLayoutAnalysis/ReadingOrderDetector/UnsupervisedReadingOrderDetector.cs). Das ist keine Garantie für beliebige Layouts.

**Gegenprobe, noch nicht ausgeführt:** Eine synthetische PDF hat links „Artikel A / 12 Stück“, rechts „Artikel B / 90 Stück“. Der Inhaltsstrom schreibt die Titel zuerst und dann die Werte. Beide Titel und Zahlen zu finden reicht nicht: Die Ausgabe muss die richtigen Paare bilden und mit Seite und Textregion belegen. Unsichere Zuordnungen markieren statt raten. So lassen sich fehlender Text, falsch zusammengesetzter Text und falsche Herkunft getrennt prüfen. Die bisherige OCR-Routing-Messung mit vier Sollbegriffen beantwortet diese Frage nicht.

### OCRmyPDF: Der Sidecar ist kein vollständiger Seitenindex

**Quellenprüfung 13.12.2026.** Das [OCRmyPDF-Cookbook, angezeigter Stand 17.15.1](https://ocrmypdf.readthedocs.io/en/stable/cookbook.html#produce-pdf-and-text-file-containing-ocr-text) beschreibt `--sidecar` als Ausgabe des durch OCR erkannten Texts. Bereits vorhandener PDF-Text fehlt darin; auch wegen Seitenwahl, Größenlimit oder OCR-Timeout ausgelassene Seiten können keinen erkannten Text beitragen. Die [Modusdokumentation](https://ocrmypdf.readthedocs.io/en/stable/advanced.html#when-ocr-is-skipped) bestätigt, dass `--mode skip` Seiten mit vorhandener Textebene ohne OCR übernimmt. Der Sidecar ist ein Diagnoseartefakt dieses Schritts, nicht der vollständige Inhalt des PDF. Aus dem Vorhandensein der Ausgabedatei folgt auch nicht, dass jede Seite erkannt wurde.

**Prüfvorschlag, nicht ausgeführt:** Eine synthetische PDF mit drei Seiten verwenden: vorhandener Text auf Seite 1, gut lesbarer Scan auf Seite 2, eine bewusst nicht für OCR ausgewählte Bildseite 3. Seiten 1 und 2 aus dem PDF mit Originalseitenzahl erschließen; für Seite 3 `OCR nicht durchgeführt` statt `kein Text vorhanden` melden. Sidecar und seitenweise PDF-Extraktion getrennt vergleichen. Erscheint der Begriff von Seite 2 fälschlich als Treffer auf Seite 1, würde die Gegenprobe anschlagen. Eine Textschicht mit nur einem Wasserzeichen ist ein eigener Qualitätsfall; der Skip-Modus bewertet nicht, ob die gefundene Textebene fachlich genügt.

### PDF-Suche: Weniger Lesetoken können mehr Arbeit für die Pipeline bedeuten

**Quellenprüfung 13.12.2026:** [An Empirical Study of VLM Pipelines for Long-Document QA, v2 vom 07.12.2026, Tabelle 1 und § 4.2–4.3](https://arxiv.org/html/2609.29933v2). Die Vorabveröffentlichung vergleicht auf MMLongBench-Doc und LongDocURL unter anderem extrahierten Text, Seitenbilder, Top-5-Seitenauswahl und einen Werkzeug-Agenten. Die mittleren Eingabetoken in Tabelle 1 zählen nur beim Modell, das die Antwort liest und formuliert. Beim mehrstufigen Bildranking sind es in einer ausgewiesenen 27B-Zeile rund 9.000 Lesetoken auf MMLongBench-Doc. Der zusätzliche Scout-Reranker benötigt laut Arbeit auf demselben Benchmark rund 63.000 eigene Eingabetoken pro Frage; sie fehlen in der ersten Zahl. Die beiden Tokenmengen fallen bei unterschiedlichen Modellen an und belegen keine entsprechende Relation von Preis, Laufzeit oder Speicherbedarf. Die Arbeit zeigt außerdem: Eine layoutbewusste Extraktion kann bei Tabellen konkurrenzfähig sein; die geeignete Route hängt von Dokument und Frage ab.

**Was sollte man sich merken?** Eine Oberfläche kann PDF-Seiten automatisch routen, ohne Beschäftigte zwischen OCR, Text und Vision wählen zu lassen. Für die Abnahme trotzdem getrennt messen: Wurde die belegende Seite gefunden? Stimmt die Antwort mit dem sichtbaren Original überein? Wie viel Arbeit fällt bei Extraktion, Indexierung, Ranking und Antwort an? Für eine konkrete betriebliche Route zusätzlich Dauer und Wartezeit einer zweiten Anfrage messen. Das ist eine Prüffolge, keine Messung auf eigener Hardware und keine pauschale Empfehlung für fünf Seiten.
