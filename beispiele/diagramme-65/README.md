# Statische Diagramme für Issue #65

Zwei bestehende Mermaid-Diagramme wurden für die schmale GitHub- und Pages-Ansicht als kompakte, passive Grafiken aufbereitet. Die ursprünglichen Mermaid-Blöcke bleiben in den gleichnamigen `.mmd`-Dateien unverändert erhalten; die bearbeitbaren SVG-Dateien sind die Quellen der statischen Rasterbilder. Es gibt keine Änderung am empfohlenen PDF-Routing oder am Wiederanlauf-Protokoll. Die Artikel enthalten weiterhin den jeweiligen vollständigen Textablauf.

## Reproduktion

Vom Repository-Stamm mit Inkscape 1.4 und DejaVu Sans, ohne Browser oder externen Renderer:

```sh
inkscape beispiele/diagramme-65/pdf-entscheidungsfluss.svg --export-width=960 --export-filename=wissen/dotnet/assets/pdf-entscheidungsfluss.png
inkscape beispiele/diagramme-65/workflow-wirkungsnachweis.svg --export-width=960 --export-filename=wissen/agentic/assets/workflow-wirkungsnachweis.png
```

Die PNG-Versionen werden eingecheckt; der Pages-Build benötigt Inkscape nicht und liefert kein aktives SVG aus. Bei einer fachlichen Änderung müssen Mermaid-Quelle, SVG und Textalternative gemeinsam überprüft und das Rasterbild neu erzeugt werden. Der PDF-Entwurf unterscheidet sich ausdrücklich vom untersuchten Aspire-Beispiel; die Sequenz zeigt einen möglichen Wiederanlaufvertrag und keine Garantie eines Frameworks.
