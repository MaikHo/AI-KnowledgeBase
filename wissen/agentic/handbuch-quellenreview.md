---
title: "Quellenreview: Agentic AI Engineering – Das technische Handbuch"
kind: guide
updated: 2026-12-04
tags: [agentic-ai, quellenreview, evaluation, architektur]
---

# Quellenreview: Agentic AI Engineering – Das technische Handbuch

**Stand:** [Ausgabe 2.0, Commit `a0a06a943b6a`](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/README.md). Gesichtet: die Einleitungen aller zwölf Kapitel und die 72 verlinkten Lernmodule; vertieft: Orchestrierung, Persistenz, Retrieval, MCP und Testbarkeit. Ausgewählte Python- und C#-Beispiele und Vorlagen wurden im Quelltext geprüft, nicht ausgeführt. Die Sachprüfung ist eine Stichprobe, keine Freigabe sämtlicher Aussagen. Das Handbuch ist Ausgangspunkt für Fragen; belegt werden technische Aussagen mit Primärquellen.

## Was als Grundlage taugt

| Handbuch | Konsequenz für die Wissensbasis |
|---|---|
| [Kap. 2: Provider und APIs](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/02_KI-Entwicklungswerkzeuge/06_Provider_und_APIs.md), [Kap. 9: Architekturplanung](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/02_Architekturplanung.md) | Modell, Client/Harness und Provider separat beschreiben. Bei Schnittstellen nicht nur einen Chat-Aufruf prüfen, sondern Fähigkeiten als Verträge testen: Streaming, strukturierte Antworten, Tool-Aufrufe, Abbruch. |
| [Kap. 3: Context Compaction](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/03_Prompt_und_Context_Engineering/04_Context_Compaction.md), [Kap. 12: Langzeitaufgaben](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/05_Langzeitaufgaben.md) | Eine Zusammenfassung ist eine abgeleitete Ansicht, nicht der maßgebliche Zustand. Akzeptanzkriterien, Entscheidungen und Artefakt-IDs außerhalb des Chatkontexts versionieren. |
| [Kap. 7: Software Factories](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/03_Software_Factories.md), [Kap. 12: Orchestrator](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/12_Praxisprojekte_und_fortgeschrittene_Systeme/03_Agent-Orchestrator.md) | Der Mehrwert einer Factory ist nachvollziehbare Lieferung: Auftrag → Ausgangscommit → Diff → Testnachweis → Freigabe. Nicht an der Anzahl von Agenten messen. |
| [Kap. 8: Hybrid Search](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/05_Hybrid_Search_und_Reranking.md), [Kap. 11: Evaluation](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/11_Performance_Evaluation_und_Betrieb/05_Evaluation.md) | Kandidatengenerierung, Ranking und Antworttreue getrennt messen. Eine gute Antwort kompensiert keinen unerlaubten Treffer. |

## Stichprobe 1: MCP-Quellen passen nicht auf dieselbe Protokollgeneration

**Befund:** [Kap. 6.2](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/02_MCP.md) beschreibt den Entfall des alten Handshakes und der Session-ID für 2026-07-28. Das stimmt mit der [MCP-Primärquelle zur Versionierung](https://modelcontextprotocol.io/specification/2026-07-28/basic/versioning) und der [Release-Ankündigung](https://blog.modelcontextprotocol.io/posts/2026-07-28/) überein. Der C#-SDK-Link im Diagnoseabschnitt erklärt dagegen explizit [einen HTTP-Modus mit optionalem `Mcp-Session-Id`](https://csharp.sdk.modelcontextprotocol.io/v2/concepts/stateless/stateless.html). Das ist kein Beleg dafür, dass derselbe Mechanismus in 2026-07-28 noch gilt.

**Konsequenz:** Protokollrevision, SDK-Version und Transport getrennt dokumentieren. „Stateless“ als SDK-Einstellung für den älteren Transport nicht mit dem zustandslosen Kern der neuen Revision verwechseln. Die [MCP-Fachnotiz](../mcp/protokoll-2026-07-28.md) führt beide Begriffe auseinander. Die Präzisierung ist als [Handbuch-Issue #1](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/issues/1) dokumentiert.

## Stichprobe 2: Exakte ACL-Suche ist keine Garantie für ANN-Recall

**Befund:** [Kap. 8.4](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/08_Memory_RAG_und_Domain_Knowledge/04_Vektordatenbanken.md) benennt das Risiko restriktiver Filter. [Das Vektorlabor](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/vector_search.py) prüft nachvollziehbar eine exakte, bereits nach erlaubten Dokumenten gefilterte Suche. Das Beispiel zeigt jedoch weder einen ANN-Index noch den Query-Plan einer Datenbank. [pgvector](https://github.com/pgvector/pgvector#filtering) dokumentiert, dass zusätzliche Filter bei ANN nach dem Indexscan wirken können; bei geringer Selektivität kann die Ergebnismenge dadurch schrumpfen. [PostgreSQL-RLS](https://www.postgresql.org/docs/current/ddl-rowsecurity.html) kann Zeilenzugriff absichern, wobei Eigentümer und privilegierte Rollen gesondert behandelt werden.

**Konsequenz:** Zwei unabhängige Abnahmen: **null unzulässige Treffer** und **Recall@k gegenüber exakter Suche auf der zulässigen Teilmenge**. Zusätzlich Zahl der Queries mit weniger als k erlaubten Treffern ausgeben, sofern die exakte Referenz k liefern kann. Iterative Scans sind eine mögliche Recall-Maßnahme, keine Zugriffskontrolle. Als Nächstes unter derselben nicht privilegierten Anwendungsrolle beide Suchpläne mit unabhängigen Testidentitäten messen. Siehe [lokale Embeddings](../rag/lokale-embeddings.md).

## Stichprobe 3: Reservierungsnachweis ist kein Wiederanlaufnachweis

**Befund:** [Kap. 7.6](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/07_Workflows_und_Orchestrierung/06_Checkpoints.md) warnt zu Recht vor dem Fenster zwischen externer Aktion und lokalem Checkpoint. [Das SQLite-Labor](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/checkpoints.py) prüft Zustandsdauerhaftigkeit und Eigentümerprüfung sequenziell. Es hat weder Lease-Übernahme noch externen Effekt; der Test kann daher nicht beweisen, dass ein übernommener Auftrag genau einmal wirkt. [Microsoft Agent Framework](https://learn.microsoft.com/en-us/agent-framework/workflows/checkpoints) beschreibt Checkpoints an Superstep-Grenzen, nicht die Atomarität mit externen Systemen.

**Konsequenz:** Reproduzierbaren Failure-Injection-Test erstellen: Ein Fake-Zieldienst akzeptiert eine Operations-ID, die Antwort geht absichtlich verloren, der Worker wird neu gestartet und derselbe Auftrag erneut verarbeitet. Abnahme: exakt ein fachliches Ergebnis im Ziel und ein nachvollziehbarer Abschluss im Task-Store. Zweiter Fall: abgelaufener Lease; alte Schreibversuche müssen durch eine Prüfung der Lease-Generation abgewiesen werden. Für reale Ziele ohne Idempotenzvertrag braucht der Entwurf Abgleich oder einen menschlichen Entscheid statt blindem Retry.

## Was Beispiele und Vorlagen übertragbar machen

- Der [C#-AgentRunner](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/AgentLoop/Program.cs) zeigt mit Fake-Modell, begrenztem Loop und lesendem Tool eine klare Testgrenze. Der Einstieg prüft nur den einen erfolgreichen Ablauf. Für ein Regressionstest-Projekt sind getrennte Fälle für Ablehnung, Schrittlimit und Abbruch sinnvoll. Der Quellstand zielt auf `net8.0`; eine Übertragung auf andere SDK-Versionen wurde hier nicht gebaut.
- Das [Freigabelabor](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Beispiele/approval.py) bindet den Vorschlag an Inhalt, Ressource und Ablaufzeit. Es demonstriert keine persistente Einmalverwendung. Soll eine Freigabe aus mehreren Prozessen oder Sprachen prüfbar sein, müssen Provenienz, konsistente Serialisierung und atomarer Verbrauch Teil des Protokolls werden. [RFC 8785](https://www.rfc-editor.org/rfc/rfc8785) ist ein dokumentierter Ansatz für kanonisches JSON; der Python-Digest im Beispiel ist nicht als interoperabler JCS-Test ausgewiesen.
- [ADR](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Templates/ADR.md), [Task-JSON](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Templates/task.json) und [Eval-CSV](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Templates/evaluation.csv) sind gute Startpunkte. Für Vergleichsläufe zusätzlich Ausgangscommit, Clientversion, Provider- und Modellkennung, Policy-Profil und Fixture-Version festhalten. Das macht einen späteren Unterschied erklärbar, ohne eine neue Verwaltungsstruktur einzuführen.

## Nächste Fragen

1. Wie ändern sich p95 und Recall bei 1 %, 10 % und 50 % erlaubten pgvector-Kandidaten, und wann schlägt exakte Suche einen iterativen Indexscan?
2. Wann reichen ein Worker, transaktionaler Zustand und einmalig wirksame Operationen, bevor Scheduler und parallele Worker messbar helfen?
3. Welche Fähigkeiten stimmen bei OpenCode, Qwen Code und Codex wirklich überein, wenn Fixture, Berechtigungsziel und Abnahme gleich bleiben, die Provider aber nicht identisch sein können?

Neue Fachnotizen verlinken auf die relevante Handbuchstelle und separat auf die überprüfende Primärquelle. Veraltete Angaben werden mit Version und Befund markiert, nicht ungeprüft übernommen.
