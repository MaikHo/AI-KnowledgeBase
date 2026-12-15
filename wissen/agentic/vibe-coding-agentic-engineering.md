---
title: "Vibe Coding oder Agentic Software Engineering? Der Unterschied liegt im Entwicklungsprozess"
kind: guide
updated: 2026-12-15
tags: [agentic-ai, coding-agents, vibe-coding, software-engineering, tests]
---

# Vibe Coding oder Agentic Software Engineering? Der Unterschied liegt im Entwicklungsprozess

Ein Agent baut einen CSV-Import. Du ziehst deine Beispieldatei hinein, die Vorschau sieht gut aus, und der Build ist grün. Würdest du den Import Kunden geben? Die unangenehme Frage ist nicht, wer den Code geschrieben hat. Sie lautet: **Wie weißt du, dass er auch mit einer Datei funktioniert, die du ihm noch nicht gezeigt hast?**

## Wer steuert die Arbeit, und wer prüft das Ergebnis?

- **Vibe Coding im ursprünglichen Sinn:** Du steuerst über das sichtbare Ergebnis und prüfst die erzeugte Implementierung nicht systematisch. [Andrej Karpathy beschreibt 2025 ausdrücklich, dass er seine Diffs nicht mehr las](https://x.com/karpathy/status/1886192184808149383). Das kann für eine wegwerfbare UI-Skizze passen. Schnelles Experimentieren allein ist noch kein Vibe Coding in diesem engen Sinn.
- **KI-Assistenz bei einzelnen Schritten:** Du steuerst die Implementierung; die KI ergänzt etwa einen Parseraufruf oder einen Test. „AI-assisted Software Engineering“ kann auch weiter gefasst werden und agentisches Arbeiten einschließen.
- **Kontrollierte agentische Entwicklung:** Du delegierst einen abgegrenzten Auftrag. Der Agent entscheidet innerhalb seiner Grenzen selbst, welche Dateien er untersucht, wo er den Code ändert und welche Prüfungen er ergänzend ausführt. Ziel, Grenzen und Freigabe bleiben beim verantwortlichen Menschen. Eigenständigkeit allein sagt noch nichts über die Güte der Prüfung aus.

Beim Import legst du **vorher** fest: Feldinhalte mit Kommas, Anführungszeichen und Zeilenumbrüchen erhalten; keine Kundendaten in der Fixture. **Währenddessen** kann der Agent selbst Lösungen vergleichen und testen. **Danach** prüfst du den Diff und den Testnachweis des konkreten Commits. Für einen kleinen Auftrag reicht ein Agent; ein Orchestrator ist nicht Pflicht.

**Das Fundament entsteht vor dem ersten Commit.** Die KI braucht den fachlichen Zweck, repräsentative Beispiele, klare Grenzen und einen Maßstab, an dem das Ergebnis scheitern kann. Fehlt Fachwissen, soll sie den konkreten offenen Punkt sichtbar machen, nicht still eine Geschäftsregel erfinden. Das muss nicht alles im Prompt stehen: Eine gepflegte Spezifikation, belegte Projektdokumentation oder eine Auskunft vom Fachteam ist oft die bessere Quelle. Ein plausibles Ergebnis und ein grüner Build ersetzen weder diese Grundlage noch die Abnahme.

**Review vor Commit, Freigabe vor Merge und Freigabe vor Release sind verschiedene Regeln.** Im [KI-Reglement von Langmeier Software](https://github.com/lsswiss/ai-assisted-software-development-policy/blob/70b06c9841d94e32b934fc9a3da09761f5989a17/policy/german.md#21-allgemeines-%C3%BCberpr%C3%BCfungsgebot-human-review-mandate) verlangt § 2.1 die menschliche Prüfung auch vor dem Einchecken, einschließlich KI-generierter Tests, Konfigurationen und Dokumentation. Ein Review erst am Pull Request erfüllt diese konkrete Vorgabe nicht. Das ist eine Entscheidung dieses Unternehmensreglements, keine allgemeine Branchenpflicht. Das [zugehörige Leitbild](https://github.com/lsswiss/responsible-coding-2026/blob/2b8a756b1112b6e02c4b8e13099a7cea7627f4cb/german.md) liefert dazu das Prinzip: Der verantwortliche Mensch muss die Änderung verstehen und begründen können. Beide Quellen stammen vom selben Anbieter.

Für ein eigenes Projekt zuerst festlegen, **was der Agent im Arbeitsbranch darf**, **wer die Integration freigibt** und **wer die Veröffentlichung abnimmt**. Beispiel: Ein Agent testet mit einer synthetischen Datei; eine Entwicklerin prüft Diff und Testnachweis; die verantwortliche Person prüft die Importvorschau und den Fehlerfall vor Freigabe. Ein automatisches Review unterstützt diesen Ablauf, ersetzt aber weder den fachlichen Nachweis noch die zuständige Freigabe. [Handbuch: Review und Refactoring](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/06_Review_und_Refactoring.md). Quellen geprüft am 15.12.2026.

## Das eine Komma, das die grüne Demo nicht geprüft hat

Im [C#-Mini-Labor](../../beispiele/csv-abnahme/Program.cs) vergleichen wir zwei **handgeschriebene** Implementierungen. Die erste zerlegt eine Zeile mit `Split(',')`. Bei `42,rot` klappt das. Bei `42,"rot, blau"` erzeugt sie drei statt zwei Felder. Ein vorhandener .NET-Parser verarbeitet in der Stichprobe auch doppelte Anführungszeichen und einen Zeilenumbruch innerhalb des Feldes.

Der kurze Fall war also bei **beiden** grün. Erst die drei gezielt gewählten Fälle trennen die Ansätze: **1/4** gegen **4/4**. Das ist kein Vergleich von Menschen und KI und keine generelle Freigabe des Parsers. Es zeigt, wie leicht eine gut aussehende Demo einen konkreten Defekt überdeckt.

## Grün heißt nicht automatisch wartbar

In [Maik’s B-Studio](https://github.com/MaikHo/MaiksB-Studio/pull/43) wurden fachliche Use Cases aus der Oberfläche herausgelöst; die [PR-CI war grün](https://github.com/MaikHo/MaiksB-Studio/actions/runs/47625730708). Trotzdem blieben unter anderem Workspace-Wechsel, Quellenverwaltung und Dokumentauswahl im selben Präsentationsmodell gebündelt. Dafür brauchte es einen [eigenen Architekturschnitt](https://github.com/MaikHo/MaiksB-Studio/issues/45). Das ist eine andere Frage als beim CSV-Labor: Nicht nur **„Liefert es das richtige Ergebnis?“**, sondern auch **„Kann ich eine Verantwortlichkeit ändern und separat prüfen, ohne die halbe Anwendung anzufassen?“**

## Eine Seite kann korrekt aussehen und trotzdem Dritte kontaktieren

[Daniel Lordson Arnan beschreibt als Praxisbeispiel](https://de.linkedin.com/posts/daniel-lordson-arnan_ki-vibecoding-agenticcoding-activity-7537108983485026304-JNcO), dass bei einer Überprüfung seiner Webprojekte extern geladene Schriften auffielen. Das ist sein Bericht, kein unabhängiger Test seiner Seiten. Der technische Mechanismus ist nachvollziehbar: Die [Google Fonts API](https://developers.google.com/fonts/docs/getting_started) bindet ein externes Stylesheet ein. Ob die ausgelieferte Seite solche Ressourcen tatsächlich anfragt, prüfst du im Browser, nicht am Screenshot.

**Beispiel für ein Abnahmekriterium:** „Die öffentliche Seite lädt beim Erstaufruf und nach der getesteten Navigation keine Ressourcen von nicht freigegebenen Origins.“ Ein Origin besteht aus Protokoll, Host und Port. Lege die erlaubten Origins vor dem Test fest. Öffne in einem frischen Browserprofil vor dem Aufruf [DevTools → Network](https://developer.chrome.com/docs/devtools/network/reference), aktiviere *Preserve log* und *Disable cache*. Prüfe unter *All* alle Requests, nicht nur *Font*: Ein Stylesheet kann der erste externe Request sein. Bei einem Treffer zeigen *Initiator* und die Request-URL, wo die Suche im Code beginnen sollte. Prüfe direkte Artikellinks und, wenn vorhanden, Sprachwechsel und Einwilligungszustände getrennt. Wenn nur die Typografie zählt, sind Systemschriften oder lokal ausgelieferte, passend lizenzierte Fonts Alternativen. Danach erneut am veröffentlichten Stand messen.

**Bei Service Workern zwei Durchläufe unterscheiden.** Ein frisches Profil prüft den Erstbesuch. Bei Folgebesuchen kann ein aktiver Service Worker Zugriffe abfangen und aus seinem Cache bedienen. *Disable cache* ist nicht dasselbe wie den Service Worker zu umgehen. Prüfe den normalen Folgebesuch und dokumentiere abgefangene Requests. Nur zur Diagnose kannst du danach unter *Application → Service Workers → Bypass for network* einen Vergleichslauf machen. Dieser Lauf zeigt, was ohne den Worker über das Netz läuft; er ersetzt den normalen Nutzerweg nicht. [Chrome DevTools: Service Workers](https://developer.chrome.com/docs/devtools/progressive-web-apps#service-workers)

**Nachweis:** URL, ausgelieferte Version, getestete Wege und beobachtete externe Origins festhalten. Bevorzuge eine reduzierte Origin-Liste statt eines veröffentlichten HAR. Ein bereinigtes HAR entfernt bestimmte sensible Header, kann aber weiterhin sensible URLs oder Inhalte enthalten. Ein grüner Check belegt nur die ausgeführten Browserwege unter den protokollierten Bedingungen: keine Aussage über Server-zu-Server-Verbindungen oder eine vollständige Datenschutzprüfung.

**Faustregel:** Einen Prototyp darfst du in einem isolierten Branch ausprobieren. Als Produktcode verdient er nachvollziehbare Anforderungen, risikogerechte Checks und eine bewusste Übernahme. Das gilt unabhängig davon, wer ihn geschrieben hat.

Die [technischen Grundlagen](vibe-coding-agentic-engineering-grundlagen.md) trennen Sprachgebrauch, delegierte Arbeitsschritte und Abnahmenachweise. Dort stehen auch Versuchsanordnung, Quellen und die Grenzen der beiden Beispiele.

[Workshop-Übung: KI-generierten ASP.NET-Core-PR prüfen](aspnet-review-abnahme.md)

## Spec-Driven Development: so viel Spezifikation wie nötig

[Bastian Weinlichs Beitragsvorschau](https://lnkd.in/p/e55Gqxwq) beschreibt die Spezifikation als Ausgangspunkt für die Umsetzung durch Agenten. Für ein überschaubares Issue genügt oft: **Ziel, Nicht-Ziele, beobachtbares Verhalten und Abnahmenachweis**. Bei einer Änderung, die mehrere Komponenten betrifft, die dauerhafte Spezifikation versionieren und vom Issue aus verlinken. Das Issue bleibt die Aufgabenquelle, der PR hält den konkreten Prüfnachweis fest. [GitHub Issues](https://docs.github.com/en/issues/tracking-your-work-with-issues/learning-about-issues/planning-and-tracking-work-for-your-team-or-project) unterstützen die Nachverfolgung; [GitHub Spec Kit](https://github.com/github/spec-kit) ist ein mögliches Werkzeug, keine Voraussetzung für diese Arbeitsweise.

**Kleines Beispiel:** Eine Suche ohne Treffer zeigt einen verständlichen Hinweis und öffnet kein Dokument. Der Akzeptanztest prüft beides. Den erwarteten Ausgang vor der Umsetzung festlegen und eine repräsentative Gegenprobe vorsehen. Wer Code und Tests gemeinsam generieren lässt, lässt die erwarteten Ergebnisse unabhängig prüfen: Sonst kann dieselbe falsche Annahme in beiden landen. Specs erleichtern Wiederaufnahme und Änderungen, garantieren aber keine identische Regenerierung. Kein eigener Vergleichslauf.

## Dice Party: Die ersten Prompts beweisen keine Wartbarkeit

[Tim Dellas berichtet über Dice Party](https://de.linkedin.com/posts/timdellas_vibe-coding-wird-schwer-wenn-es-komplex-activity-7536689934469087233-jjjE): Mit neuen Spielregeln und Funktionen wuchsen die Abstimmung und der Aufwand für die Browser-Tests. Die genannten 758 Tests, davon 150 im Browser, und rund 1.000 Prompts in 262 Sitzungen sind Eigenangaben. Diese Zahlen sind kein Maß für Produktkomplexität, Testqualität oder dafür, wie oft andere Projekte scheitern.

Der übertragbare Teil ist der Umgang mit mehreren Sitzungen. [STEMs Dokumentation am geprüften Quellstand](https://github.com/Akku/stem/blob/f5ad906f918e624a437dd204cb6fe14be99ed87d/README.de.md) beschreibt kleine Aufgaben, Abnahmekriterien, Entscheidungen und Übergaben in Dateien. Dafür muss ein Projekt nicht STEM übernehmen: Ein bestehendes GitHub- oder GitLab-Issue hält den Auftrag fest, Git den Stand, ein verlinkter Prüfnachweis das tatsächliche Ergebnis. Bei einer neuen Erkenntnis die Entscheidung und das Akzeptanzkriterium ändern, statt nur den nächsten Prompt länger zu machen.

**Praktischer Vergleich:** Eine Fachregel mit schnellen, gezielten Tests prüfen und einen repräsentativen Nutzerweg im Browser absichern. Ist die Suite zu langsam, erst Laufzeit und Fehlersignal pro Teststufe ansehen, nicht blind Checks streichen. Beobachtete Nutzung ist wiederum ein anderer Nachweis: Sie zeigt, ob der Ablauf jemandem hilft, nicht ob Architektur und Tests tragfähig sind. Quellenprüfung, kein eigener Dice-Party- oder STEM-Lauf.

## Abacus: Eine App starten ist nicht dasselbe wie sie abnehmen

[Ein LinkedIn-Beitrag](https://www.linkedin.com/posts/navneet-kumar-raj-94a141381_i-think-were-underestimating-what-ai-agents-share-7537578965025157120-9HrI/) berichtet von einer in Minuten erzeugten Full-Stack-App. Das ist keine unabhängige Messung. Die [Abacus-Anleitung](https://abacus.ai/help/chatllm-ai-super-assistant/deepagent-apps) dokumentiert Vorschau, Datenbankexport, Versionshistorie und gehostete Bereitstellung. Sie nennt zugleich Grenzen bei bestehenden Codebasen und sehr komplexen Anwendungen. Ein Datenbankexport oder eine eigene Domain belegt nicht, dass Code, Login und Daten außerhalb des Dienstes zusammen wiederherstellbar sind.

**Tarifstand 12.12.2026 laut Anbieter:** [Basic](https://abacus.ai/pricing) kostet regulär 10 US-Dollar pro Person und Monat (auf der [verlinkten Aktionsseite](https://chatllm.abacus.ai/nan) 7 im ersten Monat), mit 20.000 Credits und drei Agent-Gesprächen pro Monat. Pro kostet 20 US-Dollar mit 30.000 Credits und entfernt laut [Abrechnungs-FAQ](https://api.abacus.ai/help/chatllm-ai-super-assistant/faqs/billing) das Gesprächslimit für den Agenten, nicht die Abhängigkeit von verfügbaren Credits. Keine Umrechnung in eine pauschale Zahl ausführbarer Apps.

**Sinnvolle Abnahme:** Zeit bis zur Demo, separat Zeit bis zur geprüften App erfassen. Mit synthetischen Konten prüfen, wer welchen Datensatz lesen oder ändern darf. Unabhängig vom Anbieter klären, wie Daten und Quellstand gesichert und wiederhergestellt werden. Erst danach entscheiden, ob echte Daten verwendet werden dürfen. Gehostete Referenz für schnelle Prototypen, kein Nachweis einer lokal betreibbaren Plattform. Nichts gebucht, veröffentlicht oder getestet.
