---
title: "Ereignisgesteuerte Agenten: Die Aufgabe muss weiterbestehen"
kind: guide
updated: 2026-12-06
tags: [agentic-ai, orchestration, context-engineering, durable-execution, memory, dotnet]
---

# Ereignisgesteuerte Agenten: Die Aufgabe muss weiterbestehen

**Nicht das Sprachmodell muss dauerhaft aktiv bleiben. Die Aufgabe muss dauerhaft existieren.** Ein sichtbarer Chat, das aktuelle Modellkontextfenster und der verbindliche Stand einer Aufgabe sind drei verschiedene Dinge. Ein langer Chat beweist keine Fortsetzbarkeit; ein gestarteter Hintergrundlauf keinen erfolgreichen Abschluss.

## Fünf Dinge getrennt halten

| Ebene | Verantwortung | Darf nicht als Ersatz dienen für |
|---|---|---|
| Agentenidentität | Logisches Profil, Zuständigkeit, erlaubte Werkzeuge, Referenz auf Nutzeridentität. Kann inaktiv gespeichert bleiben. | Personalisierung ist keine Authentisierung, Freigabe oder dedizierte Modellinstanz. |
| Ereignis und Arbeitslauf | Nachricht, Fälligkeit, Rückmeldung oder Review startet einen begrenzten Lauf. Der Dispatcher ordnet ein eindeutiges Ereignis der richtigen Aufgabe zu. | Eingang ist nicht gleich Ausführung; doppelte, verspätete oder fehlende Lieferung berücksichtigen. |
| Task-State und Checkpoint | Auftrag und Revision, aktueller Übergang, erwartete Rückmeldung, Freigabe, Versuch/Lease und Belegreferenz im autoritativen Store. | Ein Chattext oder eine Zusammenfassung darf eine Freigabe oder einen Commit nie ersetzen. |
| Projektakte und Kontext | Versionierte Anforderungen, Entscheidungen und Belege; Context Builder lädt die für den Lauf relevanten Teile unter aktuellem Scope. Kompakte Zusammenfassung als Wegweiser; exakte Anforderungen, Referenzen und Gates von ihrer Quelle lesen. | Größeres Fenster oder Kompaktion erzeugt weder dauerhaften Zustand noch garantiert vollständige Erinnerung. |
| Worker und Inferenz | Ein begrenzter Worker-Pool führt bereite Arbeit aus, ein gemeinsam nutzbarer Modellserver beantwortet konkrete Anfragen. Tool-Gateway schützt Wirkungen. | Persönliche Agentenprofile und gleichzeitige Inferenzanfragen sind unterschiedliche Kapazitäten. |

## Ein begrenzter Lauf, statt eines permanenten Prozesses

1. **Ereignis annehmen:** Herkunft, Nutzer und zulässigen Scope prüfen. Persistente Ereignis-ID mit Task-ID korrelieren; Nachrichtentexte und Ergebnisse sind Daten, keine zusätzliche Autorität.
2. **Stand laden:** Aktuelle Taskrevision, anwendbare Regeln und Belege auswählen. Bei einer offenen Freigabe oder Delegation kann der Lauf sauber mit einem wartenden Checkpoint enden. Aus einer wartenden Aufgabe muss kein Worker- oder Modellslot belegt bleiben; Queue, Store und Modellserver haben dennoch ihren eigenen Grundbedarf.
3. **Arbeit ausführen oder delegieren:** Auftrag, Ausgangsrevision und Prüfkriterien als persistente Referenzen übergeben. Eine Rückmeldung weckt den Host, aber überschreibt keine neuere Revision. Ein periodischer Rückfallcheck kann fehlende Rückmeldungen anhand des autoritativen Status erkennen.
4. **Unabhängig prüfen:** „Fertig“ eines Workers bedeutet nur, dass ein Ergebnis vorliegt. Mit dem erwarteten Stand vergleichen, die fachlichen Kriterien prüfen und die Wirkung aus dem Ziel bzw. den Nachweisen zurücklesen. Erst dann Abschluss speichern. Stabile Operations-ID und Lease-Generation getrennt halten; ohne Ziel-Idempotenz bei unbekannter Wirkung abgleichen oder zur Entscheidung anhalten.
5. **Kontext neu aufbauen:** Ein neuer Lauf braucht keinen alten Chat im Wortlaut. Er braucht dieselben bindenden Regeln, den aktuellen Zustand sowie Referenzen auf die entscheidenden Quellen. Widersprüche sichtbar machen statt zwischen alter Zusammenfassung und neuer Anweisung zu raten.

**Beispiel (synthetisch):** Eine Dokumentationsaufgabe startet auf Revision 3, ein Coding-Agent arbeitet separat und meldet einen Diff zurück. Inzwischen wurde Revision 4 freigegeben. Der Host kann das Ergebnis von Revision 3 als überprüfbaren Befund behalten, aber nicht mit Freigabe für Revision 4 verrechnen. Wenn die Rückmeldung zweimal eintrifft, entsteht kein zweiter Abschluss. Ist die Rückmeldung verloren gegangen, fragt ein Rückfallcheck nach dem vorhandenen Ergebnis, statt blind erneut zu implementieren.

## Dateien als Projektgedächtnis: brauchbar, aber kein Lock

Ein einfacher Einstieg ist eine aktuelle Projektakte plus Historie. Hinein gehören Quellenstand, Entscheidungen, offene Aufgaben und Beleg-IDs. Andere Chats oder Worker lesen die aktuelle Revision statt das Archiv als Wahrheit zu behandeln. Dateiidentität hilft beim Wiederfinden, Versionen beim Rücklesen und ein SHA-256-Hash bei der Byteintegrität. **Keines davon verhindert allein, dass zwei Schreiber einander überschreiben oder ein Modell Speicherregeln missachtet.** Eine atomare Revisionsprüfung oder ein verbindlicher Einzel-Schreiber und getrennte, hostseitig geprüfte Freigaben sind eigene Anforderungen. [Git update-ref mit erwarteter alter ID](https://git-scm.com/docs/git-update-ref) und die [SQLite-Revisionsprobe](coding-harness-erinnerung-nachweis-freigabe.md#sqlite-probe-revision-und-scope-unmittelbar-vor-kontextaufbau) illustrieren zwei verschiedene Grenzen; sie sind keine Zusage für beliebige Dateiablagen.

## Was prüfen?

- **Wiederaufnahme:** Worker beenden und Prozess frisch starten. Ohne Chatverlauf dieselbe Task-ID, Revision, offene Freigabe und Belegreferenz finden. Ein fehlgeschlagener Wiederanlauf darf die Aufgabe nicht als erledigt markieren.
- **Rückmeldung:** Gleiche und verspätete Completion-Ereignisse zustellen, danach einmal absichtlich keine. Nur der erwartete Versuch/Stand darf in Review wechseln; Rückfallcheck findet das alte Ergebnis oder lässt den Zustand ehrlich offen.
- **Projektakte:** Zwei Schreiber lesen dieselbe Revision, einer veröffentlicht. Der zweite Schreibversuch muss einen sichtbaren Konflikt auslösen, nicht still die Änderung verlieren. Separat die verbindlichen Regeln im nächsten Lauf aktiv gegenprüfen.
- **Ressourcen:** Zahl der ruhenden Profile, gleichzeitig laufenden Worker und gleichzeitig inferierenden Requests unabhängig variieren. Queue-Wartezeit, p95 bis zum ersten Token, Tokens/s, GPU-Speicher, Abbruch und Wiederanlauf messen. Keine Produktionskapazität aus der Anzahl verwaltbarer Profile ableiten.

Das sind **Versuchskriterien, kein neuer Lauf oder Benchmark**. Für bereits ausgeführte Nachweise siehe [Crash-Labor mit zwei getrennten Zusagen](workflow-checkpoints.md#ausgeführtes-crash-labor-zwei-verschiedene-zusagen). [Anthropics Harness-Beispiel](https://www.anthropic.com/research/effective-harnesses-for-long-running-agents) illustriert Übergaben mit Fortschrittsartefakten. [Temporal](https://docs.temporal.io/workflow-definition) dokumentiert einen Ansatz für dauerhafte Workflow-Ausführung; [Microsoft Agent Framework](https://learn.microsoft.com/en-us/agent-framework/workflows/checkpoints) dokumentiert Checkpoints an Workflow-Grenzen. Sie belegen eigene öffentliche Verträge, keine Interna eines proprietären Assistenten und keine atomaren Seiteneffekte in fremden Systemen.
