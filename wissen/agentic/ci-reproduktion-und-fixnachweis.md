---
title: "CI-Fixnachweis: erst reproduzieren, dann rot gegen grün prüfen"
kind: guide
updated: 2026-12-14
tags: [ci, testing, agentic, observability, dotnet]
description: "Was Transformers CI aus Testreports ableitet und wie .NET-Projekte einen belastbaren Fixnachweis aufbauen können."
---

# CI-Fixnachweis: erst reproduzieren, dann rot gegen grün prüfen

Ein grüner Test am neuen Commit belegt nicht, dass die Änderung einen alten Fehler behoben hat. Der Fehler könnte zuvor bereits verschwunden oder die relevante Prüfung überhaupt nicht gelaufen sein.

**Quellenstand: 09.12.2026.** [Hugging Face transformers-ci, Commit `5482b6998d4d`](https://github.com/huggingface/transformers-ci/tree/5482b6998d4d8192f7da322563009579114ba458); der [untersuchte Verifier](https://github.com/huggingface/transformers-ci/blob/5482b6998d4d8192f7da322563009579114ba458/src/transformersci/agentic/serge_verify_verdict.py#L1-L13) trägt einen Apache-2.0-Hinweis. Das ist keine pauschale Lizenzprüfung sämtlicher Dateien oder Abhängigkeiten. Quellcode, Workflow und Testdatei gelesen, nichts ausgeführt.

## Was der Workflow tatsächlich prüft

1. **Reproduce:** Die konkreten Test-IDs auf dem Basiskommit ausführen. Die [Auswertung](https://github.com/huggingface/transformers-ci/blob/5482b6998d4d8192f7da322563009579114ba458/src/transformersci/agentic/serge_verify_verdict.py#L369-L427) unterscheidet `reproduced`, `not_reproduced` und `error` bei fehlender oder nicht verwertbarer Evidenz. Ein grüner Basistest darf nicht als bewiesener Bug weitergereicht werden.
2. **Verify:** Der [Workflow](https://github.com/huggingface/transformers-ci/blob/5482b6998d4d8192f7da322563009579114ba458/.github/workflows/serge-verify-slow.yml#L172-L241) startet pytest für die ausgewählten Versuche in separaten Prozessen am Vorher- und Nachherstand und erzeugt einzelne JUnit-Berichte. [`build_verdict`](https://github.com/huggingface/transformers-ci/blob/5482b6998d4d8192f7da322563009579114ba458/src/transformersci/agentic/serge_verify_verdict.py#L245-L328) berechnet daraus ein strukturiertes Urteil: jeder ausgewertete Zieltest auf der Basis rot, auf dem Kandidaten grün. Ein grüner Basistest ergibt `already_passing`, ein übersprungener/fehlender Zieltest kann `error` ergeben, ein roter Kandidat ist kein stabiler Fix. Umfeldtests werden nur als neue Regression gewertet, wenn der vergleichbare Test am Basisstand grün war.
3. **Observe:** [Trace-Dokumentation](https://github.com/huggingface/transformers-ci/blob/5482b6998d4d8192f7da322563009579114ba458/docs/trace-completeness.md#failure-outcomes-must-survive-incomplete-test-rows): Fehlende Test-Spans können eine Auswertung zu positiv aussehen lassen. Der tatsächlich fehlgeschlagene Workflow oder die fehlgeschlagene Testsitzung bleibt rot, auch wenn Telemetrie nicht alle Einzelzeilen abbildet. Dashboardstatus, Jobconclusion und Testevidenz getrennt betrachten.

Das Werkzeug ist ein Beispiel, kein Beweis für alle Betriebsfälle. Der Workflow sammelt [vorhandene Reportdateien](https://github.com/huggingface/transformers-ci/blob/5482b6998d4d8192f7da322563009579114ba458/.github/workflows/serge-verify-slow.yml#L245-L284), der Vergleich bewertet die gelieferten Läufe. Für einen eigenen Gate-Vertrag zusätzlich die **erwartete Anzahl** von Läufen und Report-Slots verlangen, nicht nur den Inhalt der erhaltenen Dateien. Der [Vergleichsschlüssel](https://github.com/huggingface/transformers-ci/blob/5482b6998d4d8192f7da322563009579114ba458/src/transformersci/agentic/serge_verify_verdict.py#L62-L71) verkürzt pytest-IDs hier auf Klasse und Methode; für repoübergreifende .NET-Suites Testassembly, vollständigen Namen und Parametrisierung binden.

## Kleiner .NET-Entwurf: TRX statt Agentenbehauptung

- Ein Run-Manifest hält Basis- und Kandidaten-SHA, Plattform/Runtime, festgelegte Zieltests und erwartete Versuche fest. Jede Session liefert einen Prüfbericht; Verifier und Reviewer lesen die Ergebnisse wieder zurück. Das Modell liefert eine Hypothese und einen Patch, nicht das finale Urteil.
- Bei einem neuen Regressionstest denselben Test-Harness gegen beide Produktionsstände ausführen, sofern kompatibel. Ein vor dem Fix nicht existierender Test ist nicht automatisch ein nachgewiesener roter Basistest. Wenn Fixtures oder Runner nicht vergleichbar sind, Abweichung dokumentieren und kein „nachweislich behoben“ ausgeben.
- Für seltene Konkurrenzfehler gezielte Barrieren und überprüfbare Reihenfolgen statt blindem Wiederholen. Mehrere grüne Wiederholungen zeigen Beobachtung, nicht die Ursache. Der [allgemeine Deployment-Nachweis](deployment-nachweis.md) und die [Rust-Factory mit separatem Verifier](factory-rust-daemon-herdr.md) ergänzen die Arbeitsteilung.
- Rohlogs und lokale Variablen nicht pauschal in Agenten-Prompts oder öffentliche PRs kopieren; nur nötige, geprüfte und gekürzte Fehlerbelege weitergeben.

| Geplanter Negativfall | Was die Abnahme sagen muss |
| --- | --- |
| Basis einmal grün, Kandidat immer grün | Reproduktion nicht stabil, kein bestätigter Fixnachweis. |
| Alle vorhandenen Berichte grün, ein erwarteter Lauf oder Zieltest fehlt | Unvollständig, nicht bestanden. |
| Zieltest grün, unabhängiger Nachbartest wird gegenüber der Basis neu rot | Regression, nicht integrieren. |
| Testsession rot, Telemetrie meldet null fehlgeschlagene Einzeltests | Fehlerzustand erhalten; Telemetrie separat untersuchen. |

**Empfehlung:** Für kleine Projekte reicht ein CLI-Auswerter über vorhandene TRX-Dateien plus das Run-Manifest. Die komplette GPU-CI-/Observability-Architektur von Hugging Face muss dafür nicht übernommen werden.

## GitHub-Status: Workflow übersprungen ist nicht Job übersprungen

Laut [GitHub-Dokumentation zu erforderlichen Checks](https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/troubleshooting-required-status-checks#handling-skipped-but-required-checks) kann ein durch Pfad-, Branch- oder Commitfilter ausgelassener **Workflow** seinen erforderlichen Check in „Pending“ lassen. Ein über eine Bedingung ausgelassener **Job** kann dagegen vom Merge-Gate als bestanden behandelt werden. Deshalb ist ein grünes Merge-Gate kein Beleg dafür, dass der konkrete Build oder Test lief. Für den Fixnachweis die exakte Revision, den Job und sein tatsächliches Testergebnis getrennt festhalten. Quellenprüfung 13.12.2026, keine Änderungen an einem GitHub-Ruleset und kein neuer CI-Test.

**PR-Head und Test-Merge unterscheiden.** Laut [GitHubs Check-Dokumentation](https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/troubleshooting-required-status-checks#conflicts-between-head-commit-and-test-merge-commit) muss der Test-Merge-Commit bestehen, sofern GitHub für ihn einen Status hat; andernfalls ist der PR-Head maßgeblich. Deshalb im Nachweis nicht nur die PR-Nummer festhalten: Die SHA des tatsächlich geprüften Stands und den Auslöser des Laufs notieren. Der vorab erzeugte Test-Merge-Commit ist nicht der später veröffentlichte Main-Commit. Ein bestandener PR-Check belegt daher weder den Main-Lauf noch die Veröffentlichung. Quellenprüfung am 13.12.2026; keine eigenen CI-Läufe ausgelöst.

### Ein Job-Re-Run ist kein neuer Commit und kein vollständiger Neuaufbau

**Quellenprüfung am 13.12.2026.** Laut [GitHub-Dokumentation](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/re-run-workflows-and-jobs) behalten Wiederholungen die SHA und Ref des ursprünglichen Auslösers. Startet man nur einen fehlgeschlagenen oder ausgewählten Job neu, laufen auch seine abhängigen Jobs erneut; nicht ausgewählte Jobs behalten ihre Ausgaben aus dem früheren Versuch. Deshalb im Nachweis Run, Job, [`GITHUB_RUN_ATTEMPT`](https://docs.github.com/en/actions/reference/variables-reference) und geprüfte SHA gemeinsam festhalten. Ein grüner Teil-Re-Run ist weder Evidenz für einen inzwischen gepushten Fix noch für einen vollständigen Neuaufbau aller Artefakte. Keine CI neu gestartet.

### Wer den Re-Run startet, ist nicht zwingend der Berechtigungskontext

[GitHub dokumentiert](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/re-run-workflows-and-jobs), dass ein Re-Run mit den Berechtigungen des ursprünglichen Auslösers läuft, nicht mit denen der Person, die ihn erneut startet. In der [Kontextreferenz](https://docs.github.com/en/actions/reference/workflows-and-actions/contexts#github-context) stehen dafür `github.actor` und `github.triggering_actor`. Bei einem Berechtigungsfehler daher beide Rollen auseinanderhalten. Dass ein Maintainer die Wiederholung gestartet hat, beweist keine geänderten Job-Rechte. Für die Diagnose nur notwendige Rollen oder Einzelwerte protokollieren, nicht den gesamten GitHub-Kontext. Quellenprüfung 13.12.2026; kein Workflow gestartet.

## Derselbe Nachweis für Release-Dokumentation

Ein Agent sollte nicht bei jedem Release das ganze Handbuch neu schreiben. Sinnvoller ist ein kleiner Vorschlag für die Seiten, auf denen sich für Nutzer tatsächlich etwas ändert: zum Beispiel Bedienung, Standardwerte, Berechtigungen oder Fehlermeldungen. Interne Änderungen können als Ergebnis auch **keine Doku-Änderung** haben. Diese Auswahl ist ein redaktioneller Vorschlag, kein Beweis, dass alle Auswirkungen erfasst sind.

1. **Änderung und Beleg koppeln.** Verglichen werden die vorige veröffentlichte Version und der konkrete Release-Kandidat. Pro betroffener Seite nennt der Vorschlag die sichtbare Änderung, den belegenden Commit oder Test und ein Längenbudget. Nicht belegte Funktionen gehören nicht ins Handbuch.
2. **Ausgaben prüfen, Menschen entscheiden lassen.** Markdown bleibt die bearbeitbare Quelle. Die CI baut die vorgesehenen Ausgaben und prüft etwa Links und Darstellung. Ein Pull Request zeigt den kleinen Diff samt Nachweisen; ein Mensch prüft, ob die Anleitung stimmt. [GitHub-Rulesets](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/available-rules-for-rulesets#require-a-pull-request-before-merging) können Reviews und erfolgreiche Statuschecks verlangen. Das ist keine Aussage darüber, dass ein bestimmtes Repo diese Regeln bereits aktiviert hat.
3. **Build und Barrierefreiheit nicht gleichsetzen.** Ein erzeugtes PDF ist noch kein barrierefreies PDF. Die [W3C-Technik PDF3](https://www.w3.org/WAI/WCAG22/Techniques/pdf/PDF3.html) zeigt eine konkrete gesonderte Prüfung, etwa der Lese- und Tab-Reihenfolge. Ein bestandener Einzeltest belegt keine vollständige Barrierefreiheit.

**Einordnung, 14.12.2026:** Die [Vorschau zu Björn Schottes Erfahrungsbericht](https://lnkd.in/p/e6_ffqsh) war der Anstoß. Die interne mAIstack-Pipeline und ihre Ergebnisse wurden nicht unabhängig geprüft. Der Ablauf oben ist eine Empfehlung, keine nachgebaute oder getestete Pipeline.
