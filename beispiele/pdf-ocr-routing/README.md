# PDF-Praxisprobe: OCR-Routing und Seitenbeleg

Synthetischer Folgeversuch zur [PDF-Inhaltssuche](../../wissen/rag/dotnet-pdf-inhaltssuche.md#praxisprobe-eine-lange-textebene-kann-den-sichtbaren-inhalt-verfehlen) und zu [Quellenreview #15](https://github.com/MaikHo/AI-KnowledgeBase/issues/15). Das Skript erzeugt die PDF lokal, sucht exakte Begriffe mit FTS5 und prüft sowohl die Trefferseiten als auch die tatsächlich gewählte OCR-Route. Es lädt keine Daten und nutzt keine externen Dienste.

## Ohne Installation ansehen

[Beispiel-PDF öffnen](ocr-seitenbeleg.pdf). Das ist die Dreiseiten-Fixture aus `fixture(...)` ohne Zusatzseite. Auf Seite 3 ist `WILLOW` sichtbar; die unsichtbare Textebene enthält absichtlich `PAPERCLOUD`. Nicht als OCR-Qualitätsmessung verwenden.

SHA-256 der bereitgestellten PDF: `a16f04d4b0a8eaf160bf0e08a1a25ba5da9282007f117339bf38ceac0cf39c5c`. Mit den unten genannten Python-Paketen im Laborordner erneut erzeugen:

```sh
python3 -c 'from pathlib import Path; from pdf_ocr_probe import fixture; fixture(Path("ocr-seitenbeleg.pdf"))'
```

## Reproduktion

Vorausgesetzt: Python mit ReportLab und Pillow, SQLite mit FTS5, Poppler (`pdftotext`, `pdfimages`, `pdftoppm`), Tesseract mit `eng`-Sprachdaten und DejaVu Sans unter dem im Skript angegebenen Linux-Pfad. Ohne `python -O` ausführen, da das Labor Assertions als Orakel nutzt.

```sh
python3 beispiele/pdf-ocr-routing/pdf_ocr_probe.py
```

Geprüft auf Linux x86_64: Python 3.12.16, SQLite 3.53.1, ReportLab 4.4.9, Pillow 13.0.0, `pdftotext` 25.03.0 und `pdftoppm` 26.05.0 laut jeweiligem Programm, Tesseract 5.5.0 mit 200 dpi, Englisch und Segmentierungsmodus 7. Zwei Läufe des finalen Skripts lieferten bytegleiche Standardausgabe (SHA-256 `6047aaf3731a28d85ad0d64586709324a9bd6d92fd2a2297030e18dd05c6288a`). Die Gegenprobe beschränkte die dritte Route testweise auf Seite 2; sie scheiterte am Orakel `image-present`. Die Modifikation ist nicht Teil des Skripts.

| Suchbegriff | Text-only | OCR bei ≤16 Zeichen | OCR bei vorhandenem Bild |
| --- | --- | --- | --- |
| ORBITAL (sichtbar, Seite 1) | 1 | 1 | 1 |
| LANTERN (sichtbar, Seite 2) | – | 2 | 2 |
| WILLOW (sichtbar, Seite 3) | – | – | 3 |
| PAPERCLOUD (nur unsichtbare Fehlertextebene auf Seite 3) | 3 | 3 | – |

Das Layout und der künstliche Gegenfall sind bewusst einfach; keine realistische Stichprobe der OCR-Genauigkeit, Durchsatzmessung oder Abnahme für fremde PDF-Dateien. Die toolspezifische Bildlistenerkennung ist nur ein Fixture-Treiber. Installation und Distribution der Werkzeuge samt ihrer Lizenzen separat prüfen. Referenz: [Tesseract CLI](https://tesseract-ocr.github.io/tessdoc/Command-Line-Usage.html) und [SQLite FTS5](https://sqlite.org/fts5.html).

## .NET-Folgeprobe: Digitaltext neben einem dekorativen Bild

Die optionale vierte Seite ergänzt einen digitalen Titel (`HARBORSIDE`) und ein kleines Rasterlogo. Das gelockte C#-Programm liest mit PdfPig Text, physische Seitennummer und Bildrechtecke. Der Python-Treiber vergleicht auf denselben PDF-Bytes drei Routen mit lokaler Poppler-Rasterung, Tesseract und exakter SQLite-FTS5-Suche. Für ausgewählte Seiten ersetzt OCR in dieser Probe den Parsertext vollständig. OCR-Ergebnisse werden zwischen den drei Regeln wiederverwendet; die Tabellenwerte sind **logische Seitenrouten**, keine Laufzeitmessung.

```sh
cd beispiele/pdf-ocr-routing
dotnet restore PdfPigRouting.csproj --locked-mode
dotnet build PdfPigRouting.csproj -c Release --no-restore
python3 pdfpig_routing_probe.py
```

Geprüft auf Linux x86_64 mit SDK 10.0.404, [PdfPig 0.1.16 (Apache-2.0)](https://github.com/UglyToad/PdfPig/blob/v0.1.16/LICENSE) und den oben genannten Python-, Raster- und OCR-Versionen. Build mit `-warnaserror`: 0 Warnungen / 0 Fehler. Zwei vollständige Läufe gaben identischen Text aus (SHA-256 `890611ddd31d3a892e170e800da66774ea22800e715979a0fca1c363e990a4bf`). Die Gegenprobe mit einem Schwellwert von 101 % wurde vom Routenorakel abgelehnt. Der ursprüngliche Dreiseitentest lief weiter unverändert durch.

| Regel | OCR-Seiten | Sichtbare Sollbegriffe mit richtiger Seite | Unsichtbares `PAPERCLOUD` |
| --- | --- | --- | --- |
| Nur Parser | – | 2/4 | Seite 3 |
| Jedes vorhandene Bild | 2, 3, 4 | 3/4; `HARBORSIDE` fehlt | – |
| Größtes Bild ≥ 50 % der Seitenfläche | 2, 3 | 4/4 | – |

Gemessen wurden in der Fixture größte Bildrechtecke von 0 %, 100 %, 100 % und rund 1,39 %. Das Verhältnis aus [`IPdfImage.BoundingBox`](https://github.com/UglyToad/PdfPig/blob/v0.1.16/src/UglyToad.PdfPig/Content/IPdfImage.cs) und Seitengröße ist hier ein einfaches Signal. Es misst keine allgemeine sichtbare Abdeckung: Überlagerung, Beschnitt, Rotation und mehrere Bilder werden nicht berücksichtigt. Kein Produktionsschwellwert, kein OCR-Qualitätsbenchmark und keine Aussage zu Embeddings, Modell-Vision oder anderen Betriebssystemen.
