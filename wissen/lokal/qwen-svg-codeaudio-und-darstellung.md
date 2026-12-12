---
title: "Qwen-SVG: Vektorgrafik, Animation und CodeAudio"
kind: guide
updated: 2026-12-12
tags: [qwen, svg, multimodal, audio]
---

# Qwen-SVG: Vektorgrafik, Animation und CodeAudio

Das [Forschungsprojekt Qwen-SVG](https://arxiv.org/abs/2612.15631) beschreibt eine gemeinsame textbasierte Ausgabe: SVG für Bild und Text, zeitgesteuerte Transformationen oder CSS für Bewegungen und CodeAudio für Klang. Für Audio beschreibt der Bericht eine Darstellung auf Basis der modifizierten diskreten Kosinustransformation (MDCT). Im [Beispiel der Autoren](https://www.alibabacloud.com/blog/qwen-svg-unified-vision-language-audio-generation-via-pure-code-representation_603875) rekonstruiert ein JavaScript-Decoder aus 107 Codezeilen 73.168 Samples. Samplezahl ist weder Dateigröße noch ein Qualitätsmaß. Der [Projektcode und die Demos](https://github.com/QwenLM/Qwen-SVG) zeigen bearbeitbare Einzelszenen; daraus folgt kein allgemeiner Ersatz für Bild-, Audio- und Videoformate.

**Wichtig für eine Website:** Eine SVG-Datei als eigenes Dokument ist etwas anderes als eine SVG, die als Bild im HTML eingebettet wird. Im Bildmodus unterbinden Browser laut [MDN](https://developer.mozilla.org/en-US/docs/Web/SVG/Guides/SVG_as_an_image#restrictions) unter anderem JavaScript. Keinen Ton beim gewöhnlichen Einbetten voraussetzen. Für nicht vertrauenswürdige Modellausgaben ist eine statische Vorschau oder ein separates, geprüftes Medienartefakt vorzuziehen; generierte Skripte nicht im Ursprung der eigenen Anwendung laufen lassen. Hier sind Paper und Demo-Beschreibung geprüft, kein eigener Browser- oder Modelltest.

**Autoplay separat prüfen:** Auch wenn der Decoder im SVG-Dokument läuft, kann der Browser die automatische Tonwiedergabe unterbinden. Das [Original-README zur kombinierten Demo](https://github.com/QwenLM/Qwen-SVG#one-code-file-for-visuals-text-and-sound) nennt dann einen Klick auf die Szene. Blockiertes Autoplay im Dokument und deaktiviertes JavaScript im Bildmodus sind zwei verschiedene Ursachen. Für veröffentlichte Demos einen sichtbaren Wiedergabeknopf und eine Textalternative vorsehen. Kein eigener Browserlauf.
