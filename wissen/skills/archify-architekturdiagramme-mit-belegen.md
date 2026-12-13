---
title: "Archify: interaktive Architekturdiagramme mit überprüfbaren Quellen"
kind: guide
updated: 2026-12-13
tags: [skills, architektur, diagramme, evidence]
description: "Was der Archify-Skill an einem Repo prüft und weshalb ein gültiger Quellverweis keine fachlich richtige Kante garantiert."
---

# Archify: interaktive Architekturdiagramme mit überprüfbaren Quellen

[Stanislav Beliaev](https://lnkd.in/p/eKaPbUCb) zeigt Archify als Skill für interaktive Architekturdiagramme. Der [geprüfte Projektstand](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/README_EN.md) beschreibt HTML-Ausgabe und mehrere Diagrammtypen. Besonders nützlich ist die Trennung von gezeichneter Aussage und dazugehörigem Codebeleg.

1. Das [Repository-Authoring](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/archify/references/repository-authoring.md) beschreibt, dass der Agent den betroffenen Weg im Quellcode verfolgt und zur gezeichneten Beziehung Pfad, Commit und Zeilen hinterlegt. Bei geplanten Komponenten oder uncommitteten Änderungen ist der Nachweis anders zu beschriften als für vorhandenen Code.
2. Der [Repository-Validator](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/archify/renderers/shared/repository-evidence.mjs#L368-L424) prüft unter anderem, ob das referenzierte Objekt an der Revision vorhanden und der Zeilenbereich gültig ist. Das Programm beweist dadurch nicht, dass die angegebene Stelle die Richtung oder die Bedingung eines Aufrufs tatsächlich erklärt. Diese fachliche Prüfung bleibt getrennt.
3. Der [Archify-Skill am geprüften Stand](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/archify/SKILL.md#L43-L54) führt Validierung, Lieferung und Browser-Checks als eigene Prüfungen auf. Die optionale Architecture Diagnosis ist ein anderer Modus; das [README](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/README_EN.md#architecture-diagnosis) nennt dafür eine Reihe unterstützter Sprachen, aber kein C#. Daraus folgt keine belegte .NET-Diagnose, auch wenn ein Agent ein .NET-Repo für ein Diagramm lesen kann.

**Vorschlag für eine Architekturkarte:** Einen belegten Pfad wie „UI löst Auftrag aus → Host prüft Freigabe → Worker führt aus“ auswählen. Die tatsächliche Aufrufstelle und das Gate nachweisen. Eine geplante Kante sichtbar als geplant markieren. Beim Review außerdem Diagrammlesbarkeit, funktionierende Links und die Version der referenzierten Dateien prüfen. Wenn eine Seite HTML/JavaScript aus einem anderen Tool einbetten soll, die erlaubten Abhängigkeiten und Assets separat prüfen.

## Was sich für eigene Pull Requests lohnt

1. **Das Diagramm an den Diff binden.** Im [PR-Review-Leitfaden](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/archify/references/pr-review.md#L128-L178) stehen Basis und Head als feste Revisionen im Paket. Ein gelöschter Pfad wird auf der alten Seite belegt, ein neuer auf der neuen. Der Attach-Pfad kennt einen veralteten Head als Fehler; die absichtliche Ausnahme für alte Pakete ist keine gute Standardeinstellung. Für eigene Reviews: Bei neuem Head das Diagramm neu erzeugen oder als veraltet markieren.
2. **Platzhalter sichtbar machen.** Der [öffentliche Demo-PR #5](https://github.com/tt-a1i/pr-lens-demo/pull/5) zeigt den Übergang von synchroner Verarbeitung zu Route, Queue, Worker und Migration. Er nennt abstrakte Demo-Implementierungen für Queue und Sperre ausdrücklich. Ein guter Review-Pfeil unterscheidet damit „im Diff belegt“, „nur modelliert“ und „im Betrieb geprüft“. Die Demo belegt keine funktionierende verteilte Sperre oder dauerhafte Queue.
3. **Lesbarkeit und fachliche Wahrheit separat prüfen.** Bei einem konkreten PR reichen oft ein Sequenzdiagramm für den Hauptpfad und Quelllinks für prüfenswerte Änderungen. [Archifys Leitfaden zur Quellarbeit](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/archify/references/repository-authoring.md) trennt Richtung und Bedingungen von der reinen Existenz der referenzierten Zeilen. Ein Video ist eine Präsentationsform; es ersetzt keinen Test und keinen dauerhaften Nachweis im PR.

Quellenabgleich 13.12.2026 nach dem [Beitrag von Eduardo Ordax](https://www.linkedin.com/posts/eordax_already-108k-stars-on-github-you-vibe-share-7537618494868242432-goog/). Die [Projektbeschreibung](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/README_EN.md#L163-L184) dokumentiert Diagnose, PR-Rundgang und Story-Video. PR-Demo und Referenztexte geprüft; Diagramme und Video nicht selbst erzeugt.

**Lizenz und Daten:** Das [NOTICE am geprüften Commit](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/NOTICE) nennt für den aktuellen Stand Apache-2.0 mit Ausnahmen sowie eine historisch weiter geltende MIT-Fassung für ältere Beiträge. [Drittkomponenten und Marken](https://github.com/tt-a1i/archify/blob/e49d268e89f10970039b2e14975a2da39720fa73/THIRD_PARTY_NOTICES.md) haben eigene Bedingungen. Daher kein aktuelles Archify-Bundle in ein MIT-only-Auslieferungsprojekt übernehmen. Eigenständiges HTML belegt zudem nicht, dass der erzeugende Agent oder sämtliche Werkzeuge offline bleiben; das README beschreibt auch eine optionale Updateabfrage. Keine Installation oder Ausführung und keine privaten Repositorys verwendet.

Weiterführend: [Klare Aufgaben und Abnahme für Agenten](../agentic/ki-agenten-klare-auftraege-geben.md). Quellen und Release-Stand geprüft am 12.12.2026.

Zum Unterschied zwischen gezeichneter Architektur und nachgezeichnetem Bild siehe [Unlimited-SVG und Qwen-SVG](../lokal/unlimited-svg-und-qwen-svg.md).

### Von der Architekturzeichnung zur geprüften Regel

[Fred Erhardt](https://de.linkedin.com/posts/fred-erhardt-3523097_die-architektur-ist-freigegeben-der-code-activity-7537773357824454656-uI2x) beschreibt Architekturregeln als überprüfbare Vorgaben in der CI, nicht nur als gepflegtes Zielbild. Ein belegtes Diagramm zeigt, **was sich geändert hat**. Erst eine Regel mit Gegenprobe zeigt, **ob es zulässig ist**. Beispiel für .NET: `Core` darf den Port definieren, aber den Datenbankadapter nicht referenzieren. Ein [ArchUnitNET-Abhängigkeitstest](https://archunitnet.readthedocs.io/en/stable/guide/) oder ein Test über Projektverweise kann eine bewusst eingefügte verbotene Abhängigkeit im CI-Diff erkennen. Eine Ausnahme braucht eine enge Kante, Begründung, zuständige Person und überprüfbares Ablaufdatum.

Das beweist nicht, mit welchen Berechtigungen eine Produktionseinheit läuft. Beispiel Kubernetes: Laut [NetworkPolicy-Dokumentation 1.36](https://v1-36.docs.kubernetes.io/docs/concepts/services-networking/network-policies/) wirkt das Objekt nur mit einer Netzwerkkomponente, die die Regel durchsetzt. Das ist ein getrenntes Betriebsorakel: zulässige Kommunikation muss funktionieren, unzulässige muss im vorgesehenen Zielzustand scheitern. Keine neue Plattformempfehlung, kein ausgeführter Architektur- oder Netzwerktest. Quellen geprüft am 13.12.2026.
