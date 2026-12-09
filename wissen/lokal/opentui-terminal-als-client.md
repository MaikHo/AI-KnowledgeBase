---
title: "OpenTUI: Terminal-Oberfläche als austauschbarer Client"
kind: guide
updated: 2026-12-09
tags: [opentui, terminal, testing]
---

# OpenTUI: Terminal-Oberfläche als austauschbarer Client

OpenTUI ist eine Terminal-UI-Bibliothek, kein Modellserver und kein Agent Harness. Die [Herstellerdoku](https://opentui.com/docs/) beschreibt einen nativen Zig-Kern, TypeScript- und Rust-Bindings sowie eine C-API. TypeScript kann imperativ, über React oder Solid arbeiten. OpenCode verwendet OpenTUI laut Projekt in Produktion. Geprüfter [Release v0.9.17](https://github.com/anomalyco/opentui/releases/tag/v0.9.17), [MIT](https://github.com/anomalyco/opentui/blob/v0.9.17/LICENSE); offizielle Doku zusätzlich am 09.12.2026.

## Was für einen eigenen Agenten nützlich ist

- Renderer besitzt Fokus, Layout und Lebenszyklus; der Agent Host besitzt Projekt, Berechtigungen und Run-Zustand. Ein CLI-Client kann dieselben Zustände zeigen wie ein Web- oder Desktop-Client, ohne die fachliche Logik zu duplizieren. Für eine vorhandene C#- oder Python-Anwendung ist ein eigener Prozess mit kleinem Datenvertrag naheliegender als eine vorschnelle FFI-Integration.
- [Runtime-Matrix](https://opentui.com/docs/getting-started/runtime-support/): Native Pakete, Runtime-Voraussetzungen und tatsächlich geprüfte Plattformen getrennt bewerten. Der dokumentierte Node-Pfad braucht ESM und experimentelle FFI; Bun ist für manche Entry Points notwendig. Die veröffentlichte Artefaktliste ist kein plattformübergreifender Laufzeitnachweis.
- [Test-Renderer](https://opentui.com/docs/core-concepts/testing/) rendert Frames für Assertions im Speicher. Meine erste Probe wäre ein Aufgabenboard mit zwei synthetischen Aufträgen und einem fest kontrollierten Zustandswechsel. Erst reine Zustände testen, dann Fokus, Resize und Cleanup im Renderer, anschließend auf den echten Zielterminals inklusive Tastatur und Terminal-Wiederherstellung. **Nicht ausgeführt.**

**Einordnung:** Interessant für einen eigenen TUI-Client. Kein Grund, eine vorhandene Avalonia-Oberfläche zu ersetzen.

## Quellen

- [Quickstart](https://opentui.com/docs/getting-started/quickstart/) · [Runtime und Plattformen](https://opentui.com/docs/getting-started/runtime-support/) · [Testing](https://opentui.com/docs/core-concepts/testing/) · [Quellcode v0.9.17](https://github.com/anomalyco/opentui/tree/v0.9.17).
