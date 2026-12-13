---
title: "Projektgedächtnis: Architekturentscheidungen aus GitHub wiederfinden"
kind: guide
updated: 2026-12-13
tags: [rag, projektgedaechtnis, github, retrieval, provenienz, relore]
---

# Projektgedächtnis: Architekturentscheidungen aus GitHub wiederfinden

**Einordnung:** Ein Projektgedächtnis sollte nicht nur ähnliche Texte finden, sondern eine belastbare Antwort auf „Warum ist das so, und gilt es noch?“ ermöglichen. Relore ist dafür eine Referenzarchitektur, keine Empfehlung, die KnowledgeBase umzubauen oder einen weiteren Dienst zu betreiben. **Prüfstatus:** Quellenanalyse und lokaler SQLite-Pilot; [Ergebnisse und Grenzen](#praxischeck-fünf-fragen-zwei-suchwege).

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

## Pflegen, finden und nachladen sind drei verschiedene Aufgaben

**Quellenabgleich am 12.12.2026.** [Erik Weber](https://de.linkedin.com/posts/erik-weber-ea_die-meisten-bauen-ki-systeme-mit-rag-ich-activity-7530570937528664064-VjL9) berichtet aus der eigenen Praxis, wie er Wissen dauerhaft in Textdateien pflegt und per Index gezielt nachlädt. Das ist kein Vergleichstest gegen eine andere Sucharchitektur. Der [ursprüngliche RAG-Ansatz von Lewis et al. (2020)](https://arxiv.org/abs/2005.11401) verwendet einen dichten Vektorindex. Für ein konkretes Projekt sind Wissenspflege und Art des Nachladens aber getrennte Entscheidungen. [Anthropics Context-Engineering-Bericht](https://www.anthropic.com/research/effective-context-engineering-for-ai-agents) beschreibt bedarfsgerechtes Nachladen und strukturierte Notizen als kombinierbare Techniken.

| Situation | Was der Agent tun sollte |
| --- | --- |
| Das Ticket ist bekannt. | Ticket und verlinkte, gültige Architekturentscheidung direkt lesen. Keine semantische Suche nötig. |
| Die Entscheidung ist bekannt, aber ihre Fundstelle nicht. | Zuerst im berechtigten Projekt nach Namen und Schlüsselwörtern suchen. Hybridsuche erst ergänzen, wenn die Suche ohne sie belegbar relevante Fälle verfehlt. |
| Eine Zusammenfassung widerspricht der Originalentscheidung. | Die autorisierte, für den Fall gültige Quelle prüfen und den Widerspruch markieren. Zusammenfassung und Index dürfen keine Freigabe erteilen oder den Auftrag stillschweigend ändern. |

Ob eine Datei lokal synchronisiert wurde, sagt nichts darüber, wohin der Host die daraus gelesenen Inhalte zur Modellverarbeitung sendet. Prüfe daher Ablage, Suchbereich und Modellziel getrennt. Dies ist ein Architekturvorschlag, kein neuer Laufzeitnachweis.

## Kleiner Vergleich vor einer Integration

**Versuchsplan und Referenzfragen.** Fünf öffentliche Fragen mit vorab manuell festgelegten Sollbelegen für Begründung und gegebenenfalls Ist-Zustand:

| Frage | Ausgangspunkt zur Festlegung der Sollbelege |
|---|---|
| Warum ist der Suchindex nicht der maßgebliche Workspace-Zustand? | [B-Studio PR #19](https://github.com/MaikHo/MaiksB-Studio/pull/19) |
| Warum hat B-Studio drei Produktionsprojekte statt weiterer Schichten? | [B-Studio ADR 0006](https://github.com/MaikHo/MaiksB-Studio/blob/490ecb2758456724abd99e927e269392d4f827f2/docs/adr/0006.md) |
| Warum bleibt die Freigabe von der KI-geführten Task-Verwaltung getrennt? | [OpenCodeBuch #15](https://github.com/MaikHo/OpenCodeBuch/issues/15) |
| Warum reicht das native Todo nicht für einen neuen, zustandslosen Arbeitslauf? | [OpenCodeBuch #15](https://github.com/MaikHo/OpenCodeBuch/issues/15) |
| Warum ist die Vorschau von der schreibenden Ausführung getrennt, und wo wird das erzwungen? | [OpenCodeBuch #10](https://github.com/MaikHo/OpenCodeBuch/issues/10) |

Repository und Ziel-Commit pro Frage festlegen; bei OpenCodeBuch für V2 den passenden Stand des Modernisierungsbranches verwenden, nicht automatisch das ursprüngliche `main`. Vergleiche **ADRs + GitHub-Suche** gegen **ADRs + Relore**, bei identischem Budget von drei Belegplätzen und derselben Code-Gegenprüfung. Suchanfragen, verfügbare Dokumente und Indexstand protokollieren; nicht nachträglich anhand der Ergebnisse umformulieren. Pro Frage festhalten, ob eine tragfähige Begründung in den Top 3 liegt, ob sie am Ziel-Commit noch gilt und wie viel Belegtext der Agent lesen musste. Für einen Altstand explizit prüfen, dass ein überholter Vorschlag nicht als heutige Entscheidung ausgegeben wird. Rohwerte pro Frage statt eines scheinpräzisen Rankings; fehlende belastbare Quellen bleiben „offen“.

Die [Upstream-Messungen](https://github.com/huggingface/relore/blob/eef4d82b6d58aadded01c131244ec4efa8e51d70/docs/ranking.md) sind modellbewertet und stammen aus anderen Suchaufgaben. Sie motivieren den Vergleich, belegen aber weder den Nutzen für deutsche Fragen noch für diese Repositories. Der Relore-Code steht laut [Lizenzdatei](https://github.com/huggingface/relore/blob/eef4d82b6d58aadded01c131244ec4efa8e51d70/LICENSE) unter Apache-2.0; die Lizenz von Modellgewichten und die Zulässigkeit der indizierten Inhalte sind davon getrennt. Es wird kein Fremdcode übernommen.

## Praxischeck: fünf Fragen, zwei Suchwege

**Ausgeführt am 5. Dezember 2026.** Relore `0.3.20` aus dem [geprüften Git-Commit](https://github.com/huggingface/relore/commit/eef4d82b6d58aadded01c131244ec4efa8e51d70), Linux x64, Python 3.12.16, SQLite 3.53.1 mit FTS5/BM25; lokaler HTTP-Server, echte Relore-CLI, Embeddings aus. Kein GitHub-Token verwendet: Für die Stichprobe wurde ein HTTP-Client ohne Authorization an Relores eigenen [GitHubClient](https://github.com/huggingface/relore/blob/eef4d82b6d58aadded01c131244ec4efa8e51d70/relore/github/client.py) übergeben. Relores [`index_thread`](https://github.com/huggingface/relore/blob/eef4d82b6d58aadded01c131244ec4efa8e51d70/relore/ingest/index_thread.py) holte und indexierte die Threads mit ihren zugänglichen Kommentaren und Reviews; es gab keine Fehler beim Einlesen. Das ist kein Test des flächendeckenden Backfills oder Pollings.

**Korpus, vor den Suchabfragen ausgewählt:** B-Studio #2, #3, #4, #5, #11, #19, #20, #21, #23, #27, #29; OpenCodeBuch #1, #3, #4, #6, #9, #10, #11, #12, #14, #15, #16. `relored status` meldete **22 Threads, 107 Suchdokumente, 72 Rohobjekte**. GitHub durchsucht das ganze jeweilige öffentliche Repo, nicht nur diese Auswahl. Die Suchbedingungen sind daher transparent, aber nicht identisch. ADRs waren in beiden Varianten dieselbe separate Referenz; der eigentliche Vergleich misst, ob die jeweilige **Historiensuche** den vorab bestimmten Sollthread unter den ersten drei Treffern liefert, nicht ob GitHub den ADR selbst indexiert.

| Frage | Gleiche Stichwörter | GitHub, Top 3 | Relore, Top 3 | Was der Fund leistet |
|---|---|---|---|---|
| B1 · Getrennter Zustand und Index | `Workspace Suchindex` | keine | #3, #2, #5 | Soll-PR #19 fehlt. #3 beschreibt das gewünschte Verhalten; [ADR 0002](https://github.com/MaikHo/MaiksB-Studio/blob/490ecb2758456724abd99e927e269392d4f827f2/docs/adr/0002.md) erklärt die getrennten Lebenszyklen. |
| B2 · Drei Projekte statt mehr Schichten | `Core Infrastructure` | #29, #20 | #29, #20, #27 | Beide finden #29 an Rang 1. Relore zeigt zusätzlich den Integrationskommentar in #20; die verworfenen Alternativen stehen in [ADR 0006](https://github.com/MaikHo/MaiksB-Studio/blob/490ecb2758456724abd99e927e269392d4f827f2/docs/adr/0006.md). |
| O1 · Task-Verwaltung und Freigabe trennen | `Task Freigabe` | #1, #15, #4 | #1, #15, #4 | #15 auf Rang 2 bei beiden. Der Relore-Ausschnitt nennt zusätzlich den [konkreten Modelllauf](https://github.com/MaikHo/OpenCodeBuch/issues/15#issuecomment-7427272002), bei dem sich der Status, aber nicht die Freigabe änderte. |
| O2 · Warum das native Todo nicht genügt | `native Todo` | #15 | #15, #1, #3 | Beide finden #15 auf Rang 1; Relore liefert direkt den [Entscheidungskommentar](https://github.com/MaikHo/OpenCodeBuch/issues/15#issuecomment-7426436307) mit der Abgrenzung zwischen Sitzungscheckliste und Projektakte. |
| O3 · Lesevorschau und schreibende Ausführung trennen | `Vorschau Ausführung` | keine | #10, #15, #1 | Relore erweitert die Suche und findet #10. Der Ausschnitt berichtet über den Modelllauf, nicht über die vollständige Freigabekonfiguration. |

**Ergebnis:** Sollthread in den Top 3: **Relore 4/5, GitHub 3/5**. Das ist eine Trefferzählung, keine Qualitätsnote für die Antwort. Die nachgeschobene Stichwortkontrolle änderte das Bild: `Step Freigabe` lieferte für O3 bei beiden #10, #12, #4; `rekonstruierbaren Index` lieferte für B1 bei Relore #3, #19, #23 und bei GitHub #3, #17. Ein Teil des beobachteten Vorsprungs hängt also an der Suchformulierung. Für O2 genügte bei Relore schon `--no-expand`: nur der relevante #15, statt zwei zusätzlicher schwacher Treffer. Die fünf kompakten Relore-Antworten umfassten **1.248–1.424 Zeichen** pro Frage inklusive Metadaten und Umrahmung. GitHub lieferte eine andere Antwortform; vergleichbare Agenten-Token wurden nicht gemessen.

### Gegenprüfung am Code und zwei Grenzen

- **B-Studio:** Die Relore-Codeantworten meldeten den Ziel-Commit und fanden in [`WorkspaceStore`](https://github.com/MaikHo/MaiksB-Studio/blob/490ecb2758456724abd99e927e269392d4f827f2/src/MaiksB.Studio.Infrastructure/WorkspaceStore.cs#L38-L39) beide getrennten Dateien, in [`SearchDocuments`](https://github.com/MaikHo/MaiksB-Studio/blob/490ecb2758456724abd99e927e269392d4f827f2/src/MaiksB.Studio.Core/Search/SearchDocuments.cs#L12-L29) den Use Case und seinen Port. Git bestätigte außerdem einen konkreten Altstand: In [PR #19s Git-Stand](https://github.com/MaikHo/MaiksB-Studio/blob/91c4dac70bcd72b43920c0f2ef999d582361ce4a/src/MaiksB.Studio/Persistence/WorkspaceStore.cs#L37-L38) lag derselbe Store noch unter Desktop-`Persistence`. Die frühere Pfadangabe ist überholt, die Trennung der Dateien nicht.
- **OpenCodeBuch:** Relore fand den SQLite-Zugriff und die Prüfung auf menschliche CLI-Rolle/TTY im [Task-Admin-Code](https://github.com/MaikHo/OpenCodeBuch/blob/182a49469b49313cd0d98727e9cb026895b38edb/Template/examples/task-admin/task_admin.py#L373-L395). Bei O3 lieferte Relores `grep` dagegen **keinen Treffer**, obwohl `git grep` auf exakt demselben Commit die Zuordnungen in [Vorschau](https://github.com/MaikHo/OpenCodeBuch/blob/182a49469b49313cd0d98727e9cb026895b38edb/Template/.opencode/commands/arbeit-step.md#L1-L5) und [Ausführung](https://github.com/MaikHo/OpenCodeBuch/blob/182a49469b49313cd0d98727e9cb026895b38edb/Template/.opencode/commands/arbeit-ausfuehren.md#L1-L5) fand. Ursache im geprüften Stand: Der [Dateiwalker](https://github.com/huggingface/relore/blob/eef4d82b6d58aadded01c131244ec4efa8e51d70/relore/code/walk.py#L67-L81) lässt Punktverzeichnisse aus. Für Coding-Agent-Templates deshalb bei Nulltreffern immer gezielt Git ergänzen. Das belegt die Konfiguration, nicht deren Durchsetzung in einem neuen OpenCode-Lauf.
- **Betriebsgrenze:** Ohne Clone im von Relore erwarteten Layout kam beim Code-Endpunkt HTTP 503; die Historiensuche lief weiter. Nach Zuordnung von `MaikHo__MaiksB-Studio` und `MaikHo__OpenCodeBuch` funktionierte die Codesuche. Kompakte Textantworten markierten GitHub-Zitate sichtbar als fremde Daten; das ist kein Nachweis eines Prompt-Injection-Schutzes.

### Reproduktion und Fazit

Zum Wiederholen die oben gelisteten öffentlichen IDs mit `index_thread(engine, client, repo, number)` nach `relored migrate` einlesen. Nur im lokalen Test `relored serve --allow-sqlite --host 127.0.0.1` verwenden. Pro Tabellenzeile auf der CLI `relore --json search "<Stichwörter>" --repo <owner/repo> --limit 3` aufrufen, bei GitHub `GET /search/issues` mit `q=repo:<owner/repo> in:title,body,comments <Stichwörter>` und `per_page=3`. Die Clones auf die verlinkten Git-Stände setzen; GitHub-Postings und Ranking können sich bei Wiederholung verändern.

**Meine Empfehlung:** ADRs plus Git bleiben die Basis. Relore lohnt sich vor allem dort, wo die Begründung regelmäßig in langen Threads steckt und der genaue Review- oder Kommentarlink Arbeit spart. Für diese beiden kleinen Repositories rechtfertigt der Versuch noch keinen separaten dauerhaften Dienst. Bei einem späteren Pilotprojekt zuerst einen größeren, vergleichbaren Korpus mit festgeschriebenem Stand prüfen; PostgreSQL, Embeddings, laufende Synchronisation und C#-Symbol-Parsing waren nicht Teil dieses Tests.

Wie du die Bitte um dauerhaftes Behalten von einem einmaligen Auftrag abgrenzt: [Auftrag, Projektregel und Projektgedächtnis](../agentic/ki-agenten-klare-auftraege-geben.md#2-drei-arten-von-information-auftrag-projektregel-projektgedächtnis).

## Gültigkeitsstichtag vor der Ähnlichkeit prüfen

Eine Freigabe und ein Gültigkeitszeitraum sind eine Fachentscheidung, kein Ranking-Signal. Der Fachbereich oder das führende Dokumentensystem legt sie fest. Für eine Frage zu „heute“ muss der Suchpfad nur freigegebene, für den Nutzer sichtbare Versionen einschließen, die heute gelten. Für „zum Stichtag X“ wird der Stichtag explizit geprüft. Dateiname, Uploadzeit und Similarity dürfen fehlende Freigaben nicht ersetzen. [PostgreSQL 18: Range Types](https://www.postgresql.org/docs/18/rangetypes.html) dokumentiert zum Beispiel Datumsbereiche mit einschließbarem Anfang und ausschließbarem Ende. Das hilft beim Filter; es entscheidet nicht, wer die Freigabe vergeben darf.

**Synthetische Gegenprobe:** v1 endet am 1. April, v2 beginnt am 1. April; ein Entwurf v3 passt sprachlich am besten. Für den 31. März ist v1 erlaubt, am 1. April v2. Fehlt v2 oder widersprechen sich zwei gleichermaßen freigegebene Fassungen, die Lücke bzw. den Konflikt melden, nicht still v1 oder v3 wählen. Den künstlichen Fall zusätzlich mit einem Benutzer prüfen, der v2 nicht lesen darf; weder Inhalt noch Fundstelle der nicht berechtigten Version nennen. Bei ANN ist die fachliche Zulässigkeit der Treffer getrennt von der Trefferquote zu prüfen. Dieses Prüforakel ist ein Entwurf; keine Aussage über die Qualität eines konkreten Index oder Modells.

### Wenn pro Schlüssel nur eine Fassung gelten darf

Für den Bestand fachlich bestätigter Fassungen kann die Datenbank zusätzlich verhindern, dass sich Zeiträume für denselben Dokument- und Geltungsschlüssel überschneiden. [PostgreSQL 18: CREATE TABLE, UNIQUE](https://www.postgresql.org/docs/18/sql-createtable.html#SQL-CREATETABLE-PARMS-UNIQUE) beschreibt `WITHOUT OVERLAPS` für die letzte Spalte eines eindeutigen Schlüssels. Die Zeitraumspalte muss ein Range- oder Multirange-Typ sein und darf nicht leer sein. Für den Gleichheitsvergleich gewöhnlicher Schlüsselspalten in GiST kommt laut Dokumentation häufig `btree_gist` hinzu. Das prüft Zeiträume, legt aber weder die fachliche Autorität noch Rechte fest. Wird ausschließlich die bestätigte Menge so abgesichert, können importierte Konflikte und Entwürfe weiterhin separat zur Klärung sichtbar bleiben.

**Prüfidee, nicht ausgeführt:** `[1. Januar, 1. April)` und `[1. April, 1. Juli)` für denselben Schlüssel müssen nebeneinander zulässig sein. Eine zweite bestätigte Fassung ab 31. März muss zurückgewiesen werden. Für zwei unterschiedliche Geltungsbereiche ist die fachliche Schlüsseldefinition entscheidend, nicht die bloße Gleichheit des Dokumenttitels. Quellenprüfung PostgreSQL 18, 13.12.2026; keine Datenbankänderung.

### Kein ANN-Treffer ist kein Beweis für eine Wissenslücke

Der [Praxisbeitrag von Matthias Mut](https://www.linkedin.com/posts/matthias-mut-falktron_eine-ki-mit-zugriff-auf-alle-dokumente-sucht-share-7528332794167554049-XUm6/) beschreibt das Risiko plausibler Antworten aus überholten Fassungen. Das ist ein Praxisimpuls, kein Nachweis eines bestimmten Suchverhaltens. Die fachliche Regel lautet: Nur zum Stichtag gültige, freigegebene und lesbare Fassungen dürfen als Antwortbeleg dienen. Die Datenbank darf dabei intern anders arbeiten als diese Regel vermuten lässt: Laut [pgvector 0.8.2, Filtering](https://github.com/pgvector/pgvector/blob/v0.8.2/README.md#filtering) greift der Filter bei approximativer Indexsuche nach dem Indexscan. Ein enges Filterkriterium kann deshalb zu wenigen oder gar keinen Treffern führen, obwohl passende Fassungen existieren. Iterative Scans können mehr Kandidaten nachladen, sind aber durch Suchgrenzen beschränkt.

**Vorgeschlagene Gegenprobe:** Mit vielen ungültigen oder sachfremden Treffern und genau einer gültigen Fassung beide Wege vergleichen: ANN mit Filter und exakte Suche über dieselbe zulässige Teilmenge. Findet nur die exakte Suche die Sollfassung, ist das eine Lücke der Suche, nicht des Wissensbestands. Für eine konkrete Dokumentnummer zusätzlich den direkten Abruf prüfen. Bleibt die Suche ohne belastbaren Beleg, keine ältere Fassung als Ersatz ausgeben. Im Test Trefferquote und Zulässigkeit getrennt bewerten; keine nicht lesbaren Fassungen an das Modell weiterreichen. Quellen geprüft am 13.12.2026; Gegenprobe nicht ausgeführt.
