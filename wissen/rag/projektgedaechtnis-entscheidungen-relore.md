---
title: "Projektgedächtnis: Architekturentscheidungen aus GitHub wiederfinden"
kind: guide
updated: 2026-12-05
tags: [rag, projektgedaechtnis, github, retrieval, provenienz, relore]
---

# Projektgedächtnis: Architekturentscheidungen aus GitHub wiederfinden

**Einordnung:** Ein Projektgedächtnis sollte nicht nur ähnliche Texte finden, sondern eine belastbare Antwort auf „Warum ist das so, und gilt es noch?“ ermöglichen. Relore ist dafür eine Referenzarchitektur, keine Empfehlung, die KnowledgeBase umzubauen oder einen weiteren Dienst zu betreiben. **Prüfstatus:** Primärquellen am angegebenen Git-Stand gelesen; kein eigener Betrieb und keine eigenen Qualitätsmessungen.

## Was Relore anders macht

- **Historie und Code sind zwei getrennte Quellen.** Issues, PRs und einzelne Review-Kommentare liefern mögliche Begründungen. Relore verknüpft Diskussionen mit Dateien, Symbolen oder PRs; Codesuche auf der gepflegten Kopie kann prüfen, ob eine damalige Aussage noch zum dortigen HEAD passt. Ein Codefund belegt den Ist-Zustand, nicht die Absicht dahinter. Der HEAD eines Server-Clones ist außerdem nicht der eigene Branch oder ein uncommitteter Working Tree. [README](https://github.com/huggingface/relore/blob/eef4d82b6d58aadded01c131244ec4efa8e51d70/README.md)
- **Exakte Signale zuerst.** Pfade, Symbole, Test-IDs und normalisierte Fehlermeldungen dienen als strukturierte Filter. Postgres-Volltext sucht in Prosa; Embeddings sind optional und nur für Freitext, nicht für reine Identifier-Suchen. SQLite FTS5 ist als Entwicklungsoption dokumentiert, aber kein gleichwertiger Postgres-Benchmark. Der reguläre Serverbetrieb benötigt Backfill, Synchronisation, Clone-Pflege, PostgreSQL und einen GitHub-Token mit Leserechten. Der letzte Indexbesuch eines Threads und der Code-Commit sind zwei unterschiedliche Frischemarker. [Suche](https://github.com/huggingface/relore/blob/eef4d82b6d58aadded01c131244ec4efa8e51d70/docs/how-search-works.md) · [Betrieb](https://github.com/huggingface/relore/blob/eef4d82b6d58aadded01c131244ec4efa8e51d70/docs/operations.md)
- **Vertrauen ist nicht Berechtigung.** Relore unterscheidet Autorenrollen, blendet Bots standardmäßig aus und markiert gelieferte Inhalte als unvertrauenswürdig. Das kann Treffer besser einordnen, macht einen Kommentar aber weder richtig noch zur Arbeitsanweisung. Repository-Scope muss vor der Ausgabe im Host durchgesetzt werden, unabhängig vom Ranking. [Sicherheitsmodell](https://github.com/huggingface/relore/blob/eef4d82b6d58aadded01c131244ec4efa8e51d70/docs/security.md)

## Was davon in die eigene Architektur gehört

| Schicht | Aufgabe | Was sie nicht entscheidet |
|---|---|---|
| Versionierter ADR | Beschlossene Entscheidung, Geltungsbereich und Begründung; Änderungen dokumentieren Vorgänger und Nachfolger. | Ob die Umsetzung am ausgewählten Git-Stand noch dazu passt. |
| Historienindex | Auffindbare Quellen aus öffentlichen Diskussionen, inklusive URL, Dokumentart, Autorrolle, Datum und Indexstand; jederzeit neu aufbaubar. | Ob eine Idee angenommen wurde oder einen Auftrag auslöst. |
| Code am Ziel-Commit | Gegenprüfung mit Commit-SHA und Pfad bzw. Symbol; Befund als bestätigt, widerlegt oder offen ausweisen. | Aus dem Code allein die ursprüngliche Absicht abzuleiten. |
| Workflow- und Freigabezustand | Separat persistierte Aufgaben, zulässige Aktionen und autorisierte Entscheidungen. | Aus einem Suchtreffer eine Freigabe zu machen. |

**Praktischer Einstieg für .NET:** Zuerst Markdown-ADRs und GitHub-Suche nutzen. Wenn sie zu viel Handarbeit kosten, einen schmalen, lesenden Retriever mit stabilen Quellen-IDs, exakten Filtern und etwa SQLite FTS5 als austauschbarem Index erproben. Erst bei nachgewiesen schlechten Treffern für Paraphrasen einen semantischen Suchzweig ergänzen. Ein Treffer sollte neben dem Ausschnitt zurückgeben, *wo* er steht, *auf welchen Stand* er sich bezieht und *ob* dieser Stand geprüft wurde. Die Rechteprüfung und etwaige Schreibaktionen bleiben im Host. Das ergänzt [gefiltertes Retrieval](lokale-embeddings.md) und [persistente Workflows](../agentic/workflow-checkpoints.md), ersetzt sie aber nicht.

## Kleiner Vergleich vor einer Integration

**Versuchsplan, nicht ausgeführt.** Fünf öffentliche Fragen mit vorab manuell festgelegten Sollbelegen für Begründung und gegebenenfalls Ist-Zustand:

| Frage | Ausgangspunkt zur Festlegung der Sollbelege |
|---|---|
| Warum ist der Suchindex nicht der maßgebliche Workspace-Zustand? | [B-Studio PR #19](https://github.com/MaikHo/MaiksB-Studio/pull/19) |
| Warum hat B-Studio drei Produktionsprojekte statt weiterer Schichten? | [B-Studio ADR 0006](https://github.com/MaikHo/MaiksB-Studio/blob/490ecb2758456724abd99e927e269392d4f827f2/docs/adr/0006.md) |
| Warum bleibt die Freigabe von der KI-geführten Task-Verwaltung getrennt? | [OpenCodeBuch #15](https://github.com/MaikHo/OpenCodeBuch/issues/15) |
| Warum reicht das native Todo nicht für einen neuen, zustandslosen Arbeitslauf? | [OpenCodeBuch #15](https://github.com/MaikHo/OpenCodeBuch/issues/15) |
| Warum ist die Vorschau von der schreibenden Ausführung getrennt, und wo wird das erzwungen? | [OpenCodeBuch #10](https://github.com/MaikHo/OpenCodeBuch/issues/10) |

Repository und Ziel-Commit pro Frage festlegen; bei OpenCodeBuch für V2 den passenden Stand des Modernisierungsbranches verwenden, nicht automatisch das ursprüngliche `main`. Vergleiche **ADRs + GitHub-Suche** gegen **ADRs + Relore**, bei identischem Budget von drei Belegplätzen und derselben Code-Gegenprüfung. Suchanfragen, verfügbare Dokumente und Indexstand protokollieren; nicht nachträglich anhand der Ergebnisse umformulieren. Pro Frage festhalten, ob eine tragfähige Begründung in den Top 3 liegt, ob sie am Ziel-Commit noch gilt und wie viel Belegtext der Agent lesen musste. Für einen Altstand explizit prüfen, dass ein überholter Vorschlag nicht als heutige Entscheidung ausgegeben wird. Rohwerte pro Frage statt eines scheinpräzisen Rankings; fehlende belastbare Quellen bleiben „offen“.

Die [Upstream-Messungen](https://github.com/huggingface/relore/blob/eef4d82b6d58aadded01c131244ec4efa8e51d70/docs/ranking.md) sind modellbewertet und stammen aus anderen Suchaufgaben. Sie motivieren den Vergleich, belegen aber weder den Nutzen für deutsche Fragen noch für diese Repositories. Der Relore-Code steht laut [Lizenzdatei](https://github.com/huggingface/relore/blob/eef4d82b6d58aadded01c131244ec4efa8e51d70/LICENSE) unter Apache-2.0; die Lizenz von Modellgewichten und die Zulässigkeit der indizierten Inhalte sind davon getrennt. Es wird kein Fremdcode übernommen.
