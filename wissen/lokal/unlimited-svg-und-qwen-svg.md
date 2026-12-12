---
title: "Unlimited-SVG und Qwen-SVG: Vektorisierung und multimodale Darstellung"
kind: guide
updated: 2026-12-12
tags: [svg, multimodal, lokal, modelle, diagramme]
---

# Unlimited-SVG und Qwen-SVG: Vektorisierung und multimodale Darstellung

[Henri Hagenow](https://lnkd.in/p/eUCkgCtk) stellt zwei Projekte nebeneinander, die SVG nutzen. Die gemeinsame Dateiendung bedeutet nicht, dass sie denselben Auftrag lösen.

| Projekt | Was die Primärquelle zeigt | Was daraus nicht folgt |
| --- | --- | --- |
| [Baidu Unlimited-SVG](https://github.com/baidu/Unlimited-SVG/blob/ce85aa4c17bd2f2fa52a6f0e1d862223bbe407cb/README.md) | Ein Rasterbild wird als editierbares SVG nachgezeichnet. Laut Entwicklerbeschreibung verdichtet DeepEncoder ein 2.048 × 2.048 großes Bild zu 1.024 Vision-Tokens; beim Decode werden etwa 0,5 Milliarden Parameter je Token aktiviert. Eine [Modellkarte](https://huggingface.co/baidu/Unlimited-SVG) ist verfügbar. | Aktive Parameter sind weder die gesamte Modellgröße noch der VRAM-Bedarf. „Echtzeit“ aus dem README ist kein eigener Benchmark. Eine nachgezeichnete CAD-Abbildung ist kein belastbares CAD-Modell mit Maßen und Constraints. |
| [Qwen-SVG](https://github.com/QwenLM/Qwen-SVG/blob/bb976b0b694277c87d0af3d94de572a92c1b2281/README.md) | Der [Preprint v1](https://arxiv.org/abs/2612.15631v1) beschreibt Code als gemeinsame Ausgabeform für Text, Bilder, Bewegung und Audio. Bei Audio erzeugt ein eigener JavaScript-Renderer die Wellenform aus der beschriebenen CodeAudio-Repräsentation. | Das ist nicht einfach ein zweiter Raster-zu-SVG-Konverter. Eine Demo mit zusätzlichem Renderer ist kein Nachweis nativer Audio-Unterstützung beliebiger SVG-Viewer. Im geprüften GitHub-Stand lagen Bericht und Beispiele vor, aber keine Gewichte, ausführbare Modellpipeline oder eindeutige Repository-Lizenz. |

**Prüfvorschlag:** Für Vektorisierung ein synthetisches Icon, einen beschrifteten Ablauf und eine Zeichnung mit dünnen Linien verwenden. Sichtvergleich, erhaltene Beschriftungen, Editierbarkeit und Formatgrenzen separat beurteilen. Für belegte Architekturdiagramme die Beziehungen dagegen aus Anforderungen und Revisionsbelegen ableiten. Aus einem Bild allein kann ein Modell weder Freigabestufen noch unbekannte Abhängigkeiten zuverlässig erschließen. [Archify und der Unterschied zwischen Quelle und fachlichem Nachweis](../skills/archify-architekturdiagramme-mit-belegen.md)

Die [SVG-2-Konformitätsbeschreibung des W3C](https://www.w3.org/TR/SVG2/conform.html) unterscheidet Verarbeitungsmodi mit und ohne Scripts, Interaktivität und externe Referenzen. Fremde oder erzeugte SVGs nicht ungeprüft inline in eine vertrauenswürdige Seite einsetzen. Formatgrenzen, externe Referenzen und Ressourcenverbrauch vor Auslieferung separat prüfen. Das Baidu-README lädt benutzerdefinierten Modellcode; vor einem eigenen Lauf Revision und Abhängigkeiten prüfen.

**Lizenz und Nachweisgrenze:** Baidu weist den [Repository-Code](https://github.com/baidu/Unlimited-SVG/blob/ce85aa4c17bd2f2fa52a6f0e1d862223bbe407cb/LICENSE) und die Modellkarte als MIT aus. Das ersetzt keine Prüfung von Beispieldaten, Marken und Abhängigkeiten. Bei Qwen-SVG aus öffentlicher Sichtbarkeit keine Nutzungslizenz ableiten. Quellen am 12.12.2026 geprüft. Kein Modell heruntergeladen und keine Messung auf eigener Hardware.
