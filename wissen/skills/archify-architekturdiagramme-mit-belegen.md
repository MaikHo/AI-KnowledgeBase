---
title: "Archify: interaktive Architekturdiagramme mit überprüfbaren Quellen"
kind: guide
updated: 2026-12-12
tags: [skills, architektur, diagramme, evidence]
description: "Was der Archify-Skill an einem Repo prüft und weshalb ein gültiger Quellverweis keine fachlich richtige Kante garantiert."
---

# Archify: interaktive Architekturdiagramme mit überprüfbaren Quellen

[Stanislav Beliaev](https://lnkd.in/p/eKaPbUCb) zeigt Archify als Skill für interaktive Architekturdiagramme. Der [geprüfte Projektstand](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/README_EN.md) beschreibt HTML-Ausgabe und mehrere Diagrammtypen. Besonders nützlich ist die Trennung von gezeichneter Aussage und dazugehörigem Codebeleg.

1. Das [Repository-Authoring](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/archify/references/repository-authoring.md) beschreibt, dass der Agent den betroffenen Weg im Quellcode verfolgt und zur gezeichneten Beziehung Pfad, Commit und Zeilen hinterlegt. Bei geplanten Komponenten oder uncommitteten Änderungen ist der Nachweis anders zu beschriften als für vorhandenen Code.
2. Der [Repository-Validator](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/archify/renderers/shared/repository-evidence.mjs#L368-L424) prüft unter anderem, ob das referenzierte Objekt an der Revision vorhanden und der Zeilenbereich gültig ist. Das Programm beweist dadurch nicht, dass die angegebene Stelle die Richtung oder die Bedingung eines Aufrufs tatsächlich erklärt. Diese fachliche Prüfung bleibt getrennt.
3. Der [Archify-Skill am geprüften Stand](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/archify/SKILL.md#L43-L54) führt Validierung, Lieferung und Browser-Checks als eigene Prüfungen auf. Die optionale Architecture Diagnosis ist ein anderer Modus; das [README](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/README_EN.md#architecture-diagnosis) nennt dafür eine Reihe unterstützter Sprachen, aber kein C#. Daraus folgt keine belegte .NET-Diagnose, auch wenn ein Agent ein .NET-Repo für ein Diagramm lesen kann.

**Vorschlag für eine Architekturkarte:** Einen belegten Pfad wie „UI löst Auftrag aus → Host prüft Freigabe → Worker führt aus“ auswählen. Die tatsächliche Aufrufstelle und das Gate nachweisen. Eine geplante Kante sichtbar als geplant markieren. Beim Review außerdem Diagrammlesbarkeit, funktionierende Links und die Version der referenzierten Dateien prüfen. Wenn eine Seite HTML/JavaScript aus einem anderen Tool einbetten soll, die erlaubten Abhängigkeiten und Assets separat prüfen.

**Lizenz und Daten:** Das [NOTICE am geprüften Commit](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/NOTICE) nennt für den aktuellen Stand Apache-2.0 mit Ausnahmen sowie eine historisch weiter geltende MIT-Fassung für ältere Beiträge. [Drittkomponenten und Marken](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/THIRD_PARTY_NOTICES.md) haben eigene Bedingungen. Daher kein aktuelles Archify-Bundle in ein MIT-only-Auslieferungsprojekt übernehmen. Eigenständiges HTML belegt zudem nicht, dass der erzeugende Agent oder sämtliche Werkzeuge offline bleiben; das README beschreibt auch eine optionale Updateabfrage. Keine Installation oder Ausführung und keine privaten Repositorys verwendet.

Weiterführend: [Klare Aufgaben und Abnahme für Agenten](../agentic/ki-agenten-klare-auftraege-geben.md). Quellen und Release-Stand geprüft am 12.12.2026.

Zum Unterschied zwischen gezeichneter Architektur und nachgezeichnetem Bild siehe [Unlimited-SVG und Qwen-SVG](../lokal/unlimited-svg-und-qwen-svg.md).
