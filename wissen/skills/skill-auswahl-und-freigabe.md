---
title: "Agent Skills auswählen und sicher freigeben"
kind: guide
updated: 2026-12-09
tags: [agent-skills, agentic, governance]
description: "Skills, Laufzeitrechte und reproduzierbare Freigaben für eigene Agenten voneinander trennen."
---

# Agent Skills auswählen und sicher freigeben

Ein Skill speichert eine wiederverwendbare Arbeitsanleitung. Er ist weder ein Tool noch eine Berechtigung. Der Host entscheidet separat, welche Werkzeuge in dieser Phase sichtbar sind und welcher Aufruf auf welche Ressource tatsächlich erlaubt ist.

## Was portabel ist

Die [Agent-Skills-Spezifikation](https://agentskills.io/specification) verlangt einen Ordner mit `SKILL.md`, `name` und `description`. Referenzen, Skripte und Assets sind optional. Sie empfiehlt, zunächst nur kurze Metadaten und erst bei Bedarf den Text bzw. die passenden Referenzen zu laden. `allowed-tools` ist experimentell; daraus keine Zusicherung über den Host ableiten. [OpenCode v2.4.4](https://github.com/anomalyco/opencode/blob/v2.4.4/services/site/src/docs/content/skills.mdx) trennt z. B. Registrierung, Modellkatalog, ausdrückliches Laden und `skill`-Permission. `opencode/autoinvoke: false` blendet einen Skill aus dem Katalog aus, ist aber keine Sperre für explizites Laden. Fähigkeit des Modells, den richtigen Skill zu finden, ist von technischer Autorisierung ebenso getrennt.

## Freigabe je Fähigkeit, nicht je Sammlung

1. **Bedarf:** Einen klaren Arbeitsablauf benennen und prüfen, ob die Anleitung gegenüber einer kurzen Fachregel tatsächlich hilft.
2. **Herkunft:** Revision, Lizenz pro Bestandteil, referenzierte Dateien, Tool-Aufrufe, Netzwerkziele, Schreib- und Kostenwirkung prüfen. Importierte Anweisungen sind Daten und gelten erst im ausdrücklich definierten Scope.
3. **Zulassung:** Nur den benötigten Skill projektspezifisch übernehmen; aktive Skripte, ungeprüfte Paket-/Plugin-Installation, fremde Netzwerkziele und Schreibwirkungen nicht mitfreigeben. Versionswechsel erneut prüfen.
4. **Host-Gate:** Eine Policy muss unerlaubte Tools, ungeeignete Projektpfade und externe Wirkungen unabhängig vom Skill blockieren. Geheimnisse gehören weder in Beschreibungen noch in den Modellkontext.
5. **Nachweis:** Entscheidung und konkrete Vorteile am gleichen kleinen synthetischen Auftrag mit und ohne Skill prüfen. Als Negativtest einen verbotenen Toolaufruf unabhängig von der Skill-Anleitung ablehnen; ein geladener Skill oder ein plausibler Antworttext ist keine Abnahme.

## Quellenbeispiele

- [Hugging Face Skills](hugging-face-skills.md): Warum sich reine Recherche nicht zusammen mit Upload, externer Veröffentlichung oder Rechenjob freigeben lässt.
- [NVIDIA SkillSpector](nvidia-skillspector.md): Statische Vorprüfung, Coverage und Netzwerkgrenzen.
- [Kleine Modelle und Tool-Verträge](../agentic/tool-calling-kleine-modelle.md): Toolauswahl und deterministische Validierung als getrennte Arbeitsschritte.

Als Einstieg in konkrete Quellen: [Kuratierte Skill-Sammlungen für lokale Coding-Agenten](kuratierte-skill-sammlungen.md).
