---
title: "Ternary Bonsai 2.5 27B: MLX und GGUF getrennt prüfen"
kind: guide
updated: 2026-12-13
tags: [lokal, modelle, mlx, gguf, quantisierung]
---

# Ternary Bonsai 2.5 27B: MLX und GGUF getrennt prüfen

Der [verlinkte MLX-Artefaktstand von PrismML](https://huggingface.co/prism-ml/Ternary-Bonsai-2.5-27B-mlx-2bit) ist ein Modellpaket für Apple Silicon. Die Karte nennt Text- und Bildeingabe mit dem mitgelieferten Loader sowie einen eigenen einfachen Bildtest. Hugging Face zeigt 8,86 GB für den Modellartefakt-Stand an. Das ist keine RAM- oder Kontextzusage: Betriebssystem, Cache und gegebenenfalls Bildverarbeitung benötigen zusätzlichen Speicher. Die Modellkarte nennt Apache-2.0 und verweist separat auf Hinweise und Loader-Lizenz.

**Für Linux/NVIDIA** bietet derselbe Herausgeber ein [separates GGUF](https://huggingface.co/prism-ml/Ternary-Bonsai-2.5-27B-GGUF) an. Die Karte dokumentiert `Q2_0` für reguläres llama.cpp und unterscheidet davon die Formate für den PrismML-Fork. Das belegt einen Prüfpfad, aber keinen bestätigten Import in Ollama, keine Gleichwertigkeit aller Formate und keine Produktionsreife. Die veröffentlichten Durchsatzbeispiele sind Anbieterangaben für andere Hardware und Runtimes. Der Bericht über den älteren text-only Export ist nicht der Funktionsumfang des verlinkten multimodalen Pakets.

**Prüfidee, nicht ausgeführt:** Text und Bild getrennt, Toolwahl und Argumente mit festen Sollwerten, tatsächlichen Speicherbedarf und Zeit bis zur ersten sichtbaren Antwort mit einer zweiten Anfrage. Mit dem vorhandenen Referenzmodell und identischen Aufgaben vergleichen. Kein Wechselbeschluss und keine Installation.
