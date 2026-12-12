---
title: "Factory in Rust: Daemon, herdr und überprüfbare Arbeitsaufträge"
kind: guide
updated: 2026-12-12
tags: [agentic, factory, rust, orchestration]
description: "Quellcode-Analyse einer Software-Factory: Aufgaben, Agentenlaufzeit, SQLite und unabhängige Abnahme."
---

# Factory in Rust: Daemon, herdr und überprüfbare Arbeitsaufträge

**Kurzurteil:** Die Factory ist kein eigenes Sprachmodell und kein einzelner Endlos-Prompt. Sie ist ein lokaler Rust-Daemon, der Arbeitsaufträge annimmt, konkrete Coding-Agenten in Sitzungen startet und deren Ergebnisse abnimmt. [Geprüfter Commit `b353d054b172`](https://github.com/ingo-eichhorst/factory/tree/b353d054b172dfed6dfa701b73fbf46e8a8b8166), 01.12.2026. Das [Cargo-Workspace-Manifest](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/Cargo.toml) deklariert 0.1.0 und MIT; im geprüften Baum wurde keine separate LICENSE-Datei gefunden. Bedingungen für Codeübernahme separat klären. Die README bezeichnet den Stand als Prototyp. Kein Build und keine Agentenausführung für diesen Quellenreview.

## Welches System dahintersteckt

| Rolle | Konkrete Umsetzung |
| --- | --- |
| Benutzeroberflächen | CLI am lokalen Unix-Socket, HTTP/REST/WebSocket und Weboberfläche; der Daemon bleibt die Zustandsautorität. [Übersicht](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/README.md#the-five-seams), [HTTP-Router](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-daemon/src/interfaces/http.rs#L107-L160) |
| Agent | Eingebaute Adapter für Claude Code, Codex CLI, OpenCode, Pi und eine Shell-Ausführung. Der Adapter baut den Auftrag samt Berichtsvertrag; das eigentliche Modell bzw. dessen Provider bleibt beim gestarteten Harness. [Adaptercode](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-plugins/src/builtin/agents.rs#L14-L103) |
| Sitzungsruntime | **herdr** verwaltet Terminal-Workspaces, Tabs und Sitzungen, startet den benannten Harness und liefert Laufzeitbeobachtungen zurück. Es ist kein Auftragsledger oder Sicherheits-Sandbox. Für bestimmte Profile gibt es zusätzlich einen OpenShell-Pfad; das ist keine globale Sandbox-Garantie. [herdr](https://github.com/motionharvest/herdr), [Runtime-Adapter](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-plugins/src/builtin/runtime_herdr.rs#L1030-L1118) |
| Persistenz | `TaskStore` und SQLite über `rusqlite` (WAL/Foreign Keys). Je Scope kann eine andere Aufgabenablage gewählt werden; Versuche, Journal und Sitzungs-/Liveness-Fakten bleiben davon getrennt. Ein Issue ist nicht gleichbedeutend mit einem Run. [Store-Vertrag](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-process/src/store.rs#L8-L96), [Scope-Adapter](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-daemon/src/stores.rs#L1-L46), [SQLite](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-plugins/src/builtin/store_sqlite.rs#L174-L225) |
| Workflows und Qualität | Knoten für Task, Gate, Review, menschliche Freigabe und dynamische Erweiterung. Ein Gate prüft den Arbeitsstand seines Tasks; ein Review kann einen neuen Lauf mit eigenem Kontext starten. [Workflow-Typen](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-process/src/workflow.rs#L139-L160), [Verifikation](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-daemon/src/verification.rs#L712-L833) |

```mermaid
flowchart LR
  I["CLI / Import / Zeitimpuls"] --> P["Daemon: Aufgabe, Scope und Zulassung"]
  P --> L["Ledger: Task, Run, Journal"]
  P --> W["Arbeitsverzeichnis / optionaler Git-Worktree"]
  W --> R["herdr-Sitzung"]
  R --> H["Externer Harness: Claude, Codex, OpenCode oder Pi"]
  H --> C["Run-gebundene Meldung"]
  C --> V["Erforderliche Gates / unabhängiger Review"]
  V --> L
```

## Ein Auftrag von Anfang bis Ende

1. **Eingang:** Person, Scheduler oder zulässiger Workflow erzeugt einen Auftrag. Der [GitHub-Import](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-daemon/src/github_intake.rs#L148-L199) erkennt schon vorliegende IDs, importiert neue Issues als `Received` und speichert Herkunft und Requester. Das ist noch keine Freigabe; Fremdtext erteilt keine neue Autorität.
2. **Dispatch:** Der Daemon liest Task und Scope, löst Adapter und Runtime erneut, prüft Startfähigkeit und ggf. Modellverfügbarkeit und reserviert Kapazität. [`run_start`](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-daemon/src/run_start.rs#L220-L280) zeigt diese Vorabprüfungen, [`admission.rs`](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-daemon/src/admission.rs) die Kapazitätslogik. Ein Task kann einen eigenen Worktree erhalten; dieser trennt Git-Arbeit, nicht Prozessrechte oder Netzwerkzugriff.
3. **Ausführung:** Laufzeitstatus und aktiver Task sind verschiedene Tatsachen. Der Daemon begrenzt Warte- und Laufzeiten, behandelt Retries und organisiert Scheduler-Ticks deterministisch. Der [Scheduler](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-daemon/src/scheduler.rs#L32-L95) prüft einen Slot unter Lock nochmals und verschiebt ihn vor dem Dispatch. Daraus allein folgt weder atomare Übergabe über einen Crash noch Exactly-once-Wirkung an einem externen Ziel.
4. **Abnahme:** Soweit für den Run ein Token gesetzt ist, prüft der [Report-Code](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-daemon/src/run_settle.rs#L325-L354) den konkreten Versuch. Mit konfigurierten Pflichtschritten bedeutet `Done` zunächst Verifikation; ohne Pflichten bleibt der direkte terminale Abschluss möglich. [Zustandswechsel](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-daemon/src/run_settle.rs#L478-L492). [Artefakt-Provenienz](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/docs/artifact-provenance.md) beschreibt eingefrorene Artefakt-/Quellstände und Veröffentlichung erst nach den geforderten Nachweisen.

## Das Architekturprinzip: Befehle abwärts, Fakten aufwärts

Der [Entwurf](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/README.md#architecture-six-levels-commands-down-facts-up) trennt einen kleinen Kernel (L0) von sechs Verantwortungsstufen: Infrastruktur, Umgebung, Agenten, Prozess, Verbesserung/Qualität und Richtung. Eine Stufe kommandiert nur die unmittelbar darunterliegende; sie liest darunter erzeugte Tatsachen über typisierte Faktenverträge statt seitlicher Servicezugriffe. Oberflächen können mehrere Ebenen als lesende Projektion zusammenführen. [Abhängigkeitsprüfung](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-core/tests/level_dependencies.rs#L60-L120), [Command-Kanten](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-kernel/tests/command_direction.rs), [Fact-Read-Regeln](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-kernel/tests/fact_read_direction.rs). Der Daemon bleibt ein gemeinsamer Host mit `Engine` und verdrahteten Services, kein Cluster aus sechs Microservices. Tests gelesen, nicht ausgeführt.

## Übernehmen oder abschauen?

**Abschauen würde ich** die Trennung von Auftrag, Versuch, Sitzungsbeobachtung und Abnahme, das Vorab-Gate für Harness/Modell und einen Architekturtest, der verbotene Abhängigkeitsrichtungen tatsächlich ablehnt. Dafür müssen es in .NET nicht sechs Ebenen sein. Für GitHub/GitLab bleibt das freigegebene Issue die Aufgabenquelle, der eigene Host führt Run-/Wirkungsbelege.

**Nicht unverändert übernehmen:** Der [HTTP-Code](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-daemon/src/interfaces/http.rs#L50-L75) behandelt die nicht authentifizierte Oberfläche als lokal; sie nicht ans Netz stellen. Die SQLite-Implementierung [verwirft bei abweichender Schema-Version vorhandene Tabellen](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/crates/factory-plugins/src/builtin/store_sqlite.rs#L197-L225), statt sie zu migrieren. Worktrees sind keine Sicherheitsgrenze, und vorhandene Adapter-Schnittstellen beweisen noch nicht, dass für jeden Typ ein dynamischer Plugin-Pfad implementiert ist. Die [dokumentierten Prototypgrenzen](https://github.com/ingo-eichhorst/factory/blob/b353d054b172dfed6dfa701b73fbf46e8a8b8166/README.md#what-this-prototype-does-not-do-yet) sind für produktive Mehrnutzerarbeit entscheidend.

[Vergleich mit der getrennten Claude-Software-Factory von FLK](claude-software-factory-flk.md).

## Open Factory Spec: Beschreibung, Laufzeit und Worker sind nicht dasselbe

**Quellenstand 12.12.2026:** [Open Factory Spec 0.1, gepinnter Stand](https://github.com/warpdotdev/open-factory-spec/blob/a2e08ab586c0c962b19a74cec89781c8bd6f88fa/SPEC.md) und [Blueprint-Dokument](https://github.com/warpdotdev/open-factory-spec/blob/a2e08ab586c0c962b19a74cec89781c8bd6f88fa/docs/blueprints.md). Die Spezifikation steht [unter MIT](https://github.com/warpdotdev/open-factory-spec/blob/a2e08ab586c0c962b19a74cec89781c8bd6f88fa/LICENSE). [Warp Factories](https://docs.warp.dev/factories/blueprints/) dokumentiert eine Umsetzung; weder deren Lizenz noch Kompatibilität zum oben beschriebenen Rust-Daemon folgt aus der offenen Spezifikation.

| Ebene | Was sie festlegt | Was sie nicht belegt |
| --- | --- | --- |
| Spezifikation | Rollen, Eingaben, Artefakte, Stufen und Übergaben. [JSON-Schema](https://github.com/warpdotdev/open-factory-spec/blob/a2e08ab586c0c962b19a74cec89781c8bd6f88fa/schemas/factory.schema.json) prüft die Dokumentform; dateiübergreifende Verweise sind eine zusätzliche Prüfung. | Keine Ausführung, kein Rechtemodell eines konkreten Hosts. |
| Laufzeit | Nimmt den Auftrag an, hält den Zustand und setzt die erlaubten Wirkungen durch. In einem Blueprint können semantische Übergänge vom orchestrierenden Worker gewählt werden, menschliche Eingabe ist als Gate beschreibbar. | Ein Text wie „freigegeben“ im Artefakt ist keine authentisierte, revisionsgebundene Freigabe. |
| Coding- oder Dokumentationsworker | Bearbeitet einen begrenzten Auftrag und liefert z. B. einen Diff mit Nachweisen zurück. | Ein Worker-Bericht ist weder Veröffentlichung noch unabhängige Abnahme. |

**Beispiel: Technische Dokumentation aktualisieren.** Die Definition benennt eine Entwurfsstufe, ein Review-Gate und das erwartete Diff. Ein lokaler Worker erstellt den Entwurf in einer getrennten Arbeitskopie. Der Host hält Auftrags-ID, Quellenrevision, Diff-Prüfsumme und den Zustand „wartet auf Freigabe“ dauerhaft fest. Nur wenn eine berechtigte Person genau diesen Stand bestätigt, darf eine separat berechtigte Aktion veröffentlichen. Ändert sich der Diff nach der Freigabe, fordert der Host erneut eine Freigabe an. Nach einem Verbindungsabbruch liest er den Zielstand, statt den Schreibvorgang blind zu wiederholen.

**Praxischeck, nicht ausgeführt:** Eine gültige Definition mit fehlendem Worker-Verweis ablehnen; ein positives Review eines älteren Diffs nicht übernehmen; den Auftrag im Wartezustand neu laden; die tatsächlich veröffentlichte Revision zurücklesen. Vorteil für einen lokalen Agent Host: Rollen und Übergaben lassen sich versionieren, ohne das bestehende Modell-Hosting oder den Coding-Worker zu ersetzen. Kein Produktdienst, Runtime-Test oder kompatibler Import belegt. [Arbeitsnachweis #96](https://github.com/MaikHo/AI-KnowledgeBase/issues/96).
