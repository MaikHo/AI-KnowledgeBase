# PDF-Praxisprobe: OCR-Routing und Seitenbeleg

Synthetischer Folgeversuch zur [PDF-Inhaltssuche](../../wissen/rag/dotnet-pdf-inhaltssuche.md#praxisprobe-eine-lange-textebene-kann-den-sichtbaren-inhalt-verfehlen) und zu [Quellenreview #15](https://github.com/MaikHo/AI-KnowledgeBase/issues/15). Das Skript erzeugt die PDF lokal, sucht exakte Begriffe mit FTS5 und prüft sowohl die Trefferseiten als auch die tatsächlich gewählte OCR-Route. Es lädt keine Daten und nutzt keine externen Dienste.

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
