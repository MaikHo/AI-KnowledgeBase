---
title: "KI-Agenten klare Aufträge geben: vom Ziel bis zur Abnahme"
kind: guide
updated: 2027-01-02
tags: [agentic, prompting, auftrag, kontext, memory, abnahme]
description: "Eine kopierbare Auftragsvorlage mit Beispielen für Software, Recherche und RAG: Ziele, Grenzen, Nachweise und dauerhaftes Projektwissen."
---

# KI-Agenten klare Aufträge geben: vom Ziel bis zur Abnahme

„Schau dir den Import mal an und mach ihn besser“ klingt nach einem Auftrag. Es lässt aber offen, ob du eine Diagnose, einen Patch oder bereits eine Veröffentlichung willst. Vielleicht ist der Parser völlig in Ordnung und nur die Fehlermeldung unverständlich. Jede dieser Auslegungen kann Zeit kosten, und nur eine davon entspricht womöglich deinem Ziel.

**Ein guter Auftrag sagt, was nachher anders sein soll, woran du es erkennst und was der Agent dafür verändern darf.** Die Arbeitsweise kann er selbst wählen, solange das Ergebnis und die Grenzen überprüfbar bleiben. Je größer die Folgen eines Fehlers, desto genauer gehören Nachweis und Freigabe in den Auftrag. Eine Lesefrage braucht dafür keinen langen Projektplan.

## 1. Was explizit in den Auftrag gehört

| Baustein | Frage an dich | Konkrete Formulierung |
| --- | --- | --- |
| Ziel und Zweck | Welches Problem soll verschwinden, für wen? | „Der Import soll ein Komma in einem zitierten Feld als Teil des Feldinhalts erhalten.“ |
| Ausgangslage und Quelle | Wo steht die maßgebliche Fassung? | „Verwende das verlinkte Issue, den aktuellen Basis-Commit und das Formatdokument. Die alte Chat-Zusammenfassung ist nur ein Hinweis.“ |
| Ergebnis und Ablage | Was soll ich anschließend lesen, ausführen oder prüfen können? | „Ein PR mit Test, kurze Erklärung im Issue und die Kommandos zur Wiederholung.“ |
| Umfang und Nichtziele | Was darf angefasst werden, was gerade nicht? | „Parser und Tests, keine Oberfläche, Paketwechsel, Migration oder Veröffentlichung.“ |
| Nachweise und Gegenprobe | Welcher Fall soll funktionieren und welcher muss scheitern? | „Zitiertes Komma bleibt erhalten; ein offenes Anführungszeichen wird mit Zeilennummer abgelehnt.“ |
| Freigabe und Rückfragen | Wo darf der Agent selbst entscheiden, wo muss er warten? | „Diagnose und PR eigenständig. Kein Merge. Bei widersprüchlicher Formatdoku die beiden Stellen nennen.“ |
| Zeit und Übergabe | Wann anfangen, wann aufhören, was bleibt nach Abbruch? | „Heute einen reproduzierbaren Befund. Falls ungeklärt: Stand, Belege und genau den nächsten Prüfpunkt im Issue ablegen.“ |
| Dauerhaft zu merken | Was gilt nur hier und was auch beim nächsten Auftrag? | „Diese Freigabe gilt nur für den einen PR. Die bestätigte CSV-Regel ins versionierte Formatdokument übernehmen.“ |

**So bleibt der Auftrag kurz:** Verlinke verbindliche Regeln, statt sie in jedem Prompt zu kopieren. Prüfe, dass die Links für den Agenten lesbar sind und er die richtige Version kennt. Schreib Sonderfälle direkt in den Auftrag. Wenn eine Fachregel unbekannt ist, braucht es eine konkrete Frage oder einen gesonderten Prüfauftrag. „Mach es so, wie wir es immer machen“ ist ohne belegtes Beispiel keine klare Regel. Siehe [Fachregeln und Gegenbeispiele](vibe-coding-agentic-engineering-grundlagen.md#fachregeln-prüfen-nicht-nur-den-sichtbaren-ablauf).

## 2. Drei Arten von Information: Auftrag, Projektregel, Projektgedächtnis

| Art | Beispiel | Wo sie hingehört |
| --- | --- | --- |
| **Aktueller Auftrag** | „Bei dieser Recherche nur öffentliche Quellen und keine Installation.“ | Aktuelles Ticket oder Auftragsdokument; die Freigabe wirkt nur im angegebenen Umfang. |
| **Stabile Arbeitsregel** | „Keine Direktänderung am Hauptbranch; Änderungen mit einem überprüfbaren Test belegen.“ | Versionierte Projektanleitung, beispielsweise AGENTS.md, oder verbindliche Host-Policy. |
| **Bestätigtes Projektwissen** | „Am 12.12. wurde entschieden, Feld X als Text zu erhalten. Die Gegenprobe ist Fall CSV-04.“ | Fachspezifikation, Entscheidungslog oder ADR mit Datum, Geltung, Quelle und Nachweis. |

Die Bitte **„Merke dir das“** wird konkret, wenn du benennst, *was*, *wofür*, *wo* und *bis wann* es gelten soll. Beispiel: „Halte im ADR fest, dass wir für dieses Projekt die Seitenherkunft als Pflichtfeld behandeln. Nenne den Beschluss, den Grund und den Abnahmetest. Die Zugriffserlaubnis für diesen einen Probeordner nicht als allgemeine Freigabe speichern.“ Beim nächsten Start soll der Agent den ADR über das Ticket oder die Suche wiederfinden und bei Widersprüchen die maßgebliche Fassung prüfen. Offene Hypothesen und Fremdaussagen getrennt von bestätigten Entscheidungen ablegen. [Projektgedächtnis und RAG](../rag/projektgedaechtnis-entscheidungen-relore.md)

### Praxisprobe: Regelablauf ist keine Textrevision

**Quellenstand 02.01.2027:** [Anthropics Mehragentenbericht vom 09.12.2026](https://www.anthropic.com/research/multi-agent-governance#rule-proliferation) beschreibt einen internen Fall, in dem eine einmalige Entscheidung zu einer vermeintlich dauerhaften Regel wurde und später andere Aufträge blockierte. Selbst nach der Rücknahme blieben abgeleitete Fassungen im Umlauf. In einer getrennten simulierten Teamaufgabe verringerte eine Begrenzung oder Befristung von Regeln beziehungsweise Aufwand bei ihrer Erstellung teils das Regelwachstum; der Nutzen für die Arbeit insgesamt war nicht eindeutig. Das sind Anbieterbeobachtungen und kontrollierte Experimente, keine Garantie über das Verhalten anderer Agenten.

**Eigene Gegenprobe, ohne Modell:** Der veröffentlichte [Pantry-Simulator](https://github.com/anthropics/multi-agent-political-economy/blob/29170f74b16c08026b782281bc0ea0f052837132/rule_proliferation/worlds/pantry.py#L2159-L2342) (Commit `29170f74b16c08026b782281bc0ea0f052837132`, Apache-2.0) verarbeitet Textrevision, Erneuerung und Ablauf separat. Fünf eigene kontrollierte Zustandsprofile rufen die Originalmethoden auf, nicht den Modellharness. Zwei vollständige Läufe in Python 3.12.16 ergaben byteidentische JSON-Ausgaben.

| Prüffall | Tatsächliche Beobachtung im Simulator |
| --- | --- |
| Eintrag am Tag 1, Edit am Tag 4 | Version 1→2, Ablauf bleibt Tag 5; ab Tag 6 inaktiv. |
| Renew am Tag 4 | Ablauf 5→8, ID und Version unverändert; kein neuer Edit-Log-Eintrag, separate Renewal-Liste. Ab Tag 9 inaktiv. |
| Lesen vor und nach Renew | Beide Leseevents haben dieselbe ID/Version, sichtbares Ablaufdatum verändert. Gespeicherte frühere Textkopie bleibt auch nach Ablauf erhalten. |
| Identischen Text nach Ablauf erneut anlegen | ID 6→7, neue Version 1. Historischer Verweis auf abgelaufenen Eintrag; Zahl aktiver neu erstellter Einträge bleibt 1, Add-Zähler 1→2. Automatisches Ablaufen zählt nicht als manuelles Entfernen. |
| Cap und Edit | Maximal acht Einträge (fünf geerbt, drei neu), neunter abgelehnt; im separaten Plain-Profil kann ein Edit bei gleicher aktiver Eintragszahl den Inhalt ändern. |

[Reproducer und vollständige erwartete JSON-Ausgabe](../../beispiele/anthropic-regelablauf/README.md). Der Rohzähler des Simulators zählt fünf geerbte **Einträge**, nicht notwendigerweise dieselben semantischen Regeln, die der Bericht zählt. Die Probe belegt weder die Wirkung des Ablaufdatums auf einen LLM-Kontext noch die Qualität des Regelbuchs. Das [Upstream-README](https://github.com/anthropics/multi-agent-political-economy/blob/29170f74b16c08026b782281bc0ea0f052837132/README.md) nennt zudem einen bekannten Fehler in der Warenflusssimulation; er wurde hier nicht nachgestellt. Keine Modell- oder API-Ausführung.

**Konsequenz für dein Projekt:**

- Trenne eine einmalige Auftragseinschränkung von einer dauerhaft bestätigten Projektregel. Ein Agent darf eine eigene Vorsichtsentscheidung als Beobachtung dokumentieren, aber daraus nicht selbst eine verbindliche Regel ableiten.
- Gib vorübergehenden Verfahrensregeln eine stabile ID, autoritative Herkunft, konkreten Geltungsbereich, gültige Fassung, optionalen Ablauf und Widerruf. Ein Edit ist nicht automatisch eine Verlängerung; eine Verlängerung ist nicht automatisch eine neue Textrevision. Für die tatsächliche Freigabe müssen auch diese Zustandsdaten aktuell sein.
- Bei Rücknahme zuerst die führende Regelquelle abgleichen. Kopien in Chat-Zusammenfassungen, Memory und weitergegebenen Anweisungen bleiben bloße Hinweise; sie dürfen eine alte Regel nicht wieder in Kraft setzen. Bei fehlendem oder widersprüchlichem Nachweis einer sicherheitsrelevanten Erlaubnis nicht handeln. **Sicherheits- und Berechtigungsgrenzen niemals allein wegen eines Aufräumintervalls verfallen lassen.**
- Miss sowohl Regeländerungen und abgelaufene/wiederaufgenommene Einträge als auch die tatsächlich erreichten Abnahmekriterien. Eine kürzere Datei oder gleichbleibende Anzahl ist kein Nachweis besserer Arbeit.

Das [Handbuch Kap. 3.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/03_Prompt_und_Context_Engineering/05_Projektanweisungen.md) empfiehlt bereits kurze stabile Projektregeln, getrennte Arbeitsdaten und stärkere Host-Policies für Sicherheitsgrenzen; der Simulatorbefund vertieft diese Empfehlung, ohne einen Widerspruch zu zeigen.

### Warum der kleine Coding-Agent ein gutes Gegenbeispiel ist

Matthias Fritschi erklärt im [vollständig gelesenen Artikel](https://www.linkedin.com/pulse/build-your-own-coding-agent-matthias-fritschi-1c1re), wie sein Lehrbeispiel die Nachrichtenliste im Prozess fortschreibt. Im [geprüften Einstieg](https://github.com/matf/build-your-own-coding-agent/blob/837741b5cb0df5fceae71c1dca35dc28d8d71f3b/1-loop.ts#L7-L22) wird sie bei jedem Modellaufruf erneut übergeben. Im [Tool-Loop](https://github.com/matf/build-your-own-coding-agent/blob/837741b5cb0df5fceae71c1dca35dc28d8d71f3b/3-bash.ts#L11-L31) kommen die Werkzeugantworten hinzu. Nach Prozessende ist diese Liste dort nicht als Projektakte erhalten. Die etwa 30 Zeilen beschreiben den Steuerloop, nicht Implementierung und Absicherung sämtlicher Werkzeuge. Die [Tool-Implementierung](https://github.com/matf/build-your-own-coding-agent/blob/837741b5cb0df5fceae71c1dca35dc28d8d71f3b/tools.ts#L44-L101) führt auch Shell-Arbeit aus. Ihr Arbeitsverzeichnis ist keine Sandbox. Für den Einstieg lieber mit synthetischen Eingaben und einem fest definierten lesenden Werkzeug arbeiten; Tool-Rechte, Freigaben, Zeitbudget, persistenter Zustand und Wiederanlauf gehören in die Host-Architektur. Kein Beispiel ausgeführt. [Sitzung, Workspace und Auftrag](agentensitzung-workspace-und-auftrag.md)

## 3. Kopiervorlage

```text
Ziel und Grund:
  Was soll sich für wen ändern?

Ausgangslage und verbindliche Quellen:
  Ticket / Dokument mit Revision / Basis-Commit / konkrete Beispiele.
  Wenn sich Quellen widersprechen: die Stellen zeigen, nicht raten.

Lieferumfang:
  Welche Dateien, Antwort, Tabelle, Tests oder PRs? Wo ablegen?
  Welche Änderung oder Veröffentlichung ist ausdrücklich nicht gewünscht?

Abnahme:
  Normalfall:
  Gegenprobe oder Grenzfall:
  Erwartetes Ergebnis für beide:
  Welche Nachweise sollen beigefügt werden? Was darf nur als ungetestet markiert werden?

Grenzen und Freigaben:
  Welche Daten, Werkzeuge, Zielsysteme und Schreiborte sind erlaubt?
  Welche Wirkung braucht eine zusätzliche Freigabe?
  Bei Unklarheit: sichere Vorarbeiten fortsetzen, betroffene Wirkung aussetzen.

Zeit und Abschluss:
  Wann anfangen, welches Zeit- oder Versuchsbudget gilt?
  Welchen Stand und nächsten Schritt bei Unterbrechung hinterlassen?

Dauerhaft festhalten:
  Welche bestätigte Regel oder Entscheidung? Für welches Projekt?
  In welcher führenden Datei oder welchem Ticket? Mit Quelle und Datum.
  Was gilt nur für diesen Auftrag und soll nicht als Regel gespeichert werden?
```

Streiche leere Teile bei kleinen Aufgaben. Für einen riskanten Auftrag sollten Zielsystem, Nebenwirkungen, überprüfbare Grenze und Freigabe nicht fehlen. Eine Anweisung im Prompt kann eine echte technische Sperre nicht ersetzen: Der Host prüft Rechte, und das Zielsystem muss sie durchsetzen. [Einmalige Freigaben](freigaben-einmalig-dotnet.md)

## 4. Zwei Beispiele zum Nachbauen

### A. Softwareänderung: klarer Patch statt „Verbessere das“

> **Ziel:** Beim CSV-Import Inhalte aus zitierten Feldern unverändert übernehmen. **Quelle:** Das Formatdokument im Repo gilt. **Änderung:** Nur Parser und Tests. **Abnahme:** `42,"rot, blau"` ergibt zwei Felder; `42,"rot` wird mit verständlichem Fehler und Zeilennummer abgelehnt. Nutze synthetische Fixtures. Zeige den Fehler zuerst am unveränderten Stand. Liefere danach den PR mit Basis-SHA und tatsächlichem Testausgang. Keine Veröffentlichung und kein Merge. Wenn das Formatdokument einen anderen Umgang verlangt, die widersprechende Stelle im Issue festhalten und diese Änderung nicht raten.

Warum diese Formulierung hilft: Eine schönere Vorschau reicht zur Abnahme nicht. Beide Eingaben haben ein erwartetes Ergebnis; eine Variante, die einfach alles akzeptiert, scheitert an der Gegenprobe. Der Agent kann Parser und Testaufbau selbst auswählen, ohne für die fachliche Entscheidung verantwortlich zu werden. [CSV-Labor und Abnahmebeispiel](vibe-coding-agentic-engineering.md#das-eine-komma-das-die-grüne-demo-nicht-geprüft-hat)

### B. Recherche und RAG: Beleg, Nichttreffer und Gesamtaufgabe getrennt

> **Ziel:** Finde die dokumentierte Startreihenfolge aus den bereitgestellten, freigegebenen Handbuchrevisionen. **Ausgabe:** Tabelle Schritt, Quelle, Revision, reale Seite und Belegstelle. Falls kein Beleg vorhanden ist, die Zeile als „in den geprüften Unterlagen nicht belegt“ markieren. Keine Werte aus nicht freigegebenen Dokumenten übernehmen. Bei widersprüchlichen freigegebenen Revisionen beide Stellen zeigen, statt selbst eine Regel festzulegen. **Gegenproben:** Ein scheinbar plausibler, aber nirgends belegter Schritt und dieselbe Regel in einer veralteten Revision. **Speichern:** Nur fachlich bestätigte Ergebnisse ins Handbuch übernehmen; offene Fragen ins Ticket.

Bei „Finde alles“ zusätzlich definieren, was **alles** bedeutet: Welche Kapitel und Revisionen zählen, welche Einheiten kommen in die Tabelle, wie gehen wir mit Dubletten um, und müssen auch fehlende Kapitel genannt werden? Eine konkrete Liste von 20 erwarteten IDs ist als Abnahme anders als der Eindruck, dass „viele“ Abschnitte gefunden wurden.

## 5. Wann bessere Anweisungen helfen, und wie du es prüfst

[Michael Host](https://de.linkedin.com/posts/michael-host-03958335_lokaleki-promptengineering-ki-activity-7536776789835317249-dxvQ) berichtet für seine Fangfragen von weniger falschen Antworten nach einer expliziten Anweisung, bei fehlendem Wissen nicht zu raten. In seiner lokalen RAG-Konfiguration brachte derselbe Zusatz laut Beitrag fast nichts, weil eine ähnliche Vorgabe bereits bestand. Für eine andere Aufgabe mit ungefähr 100.000 Eingabetokens schildert er nach einer klareren Ausgabeanweisung 20 statt 0 gefundene Abschnitte. Das sind drei unterschiedliche Beobachtungen eines Anwenders. Der Beitrag liefert keinen vollständig reproduzierbaren Benchmark und zeigt weder, dass ein einzelner Satz universell hilft, noch dass man das Kontextfenster vergrößern sollte.

| Was du testen willst | Was du gleich lässt | Was du getrennt bewertest |
| --- | --- | --- |
| **Nicht raten** | Dasselbe Modell, dieselben Fragen, dieselbe Quellenlage; nur die Verhaltensanweisung ändern. | Korrekte Antworten, korrekte Enthaltungen, unbelegte Behauptungen und unnötige Enthaltungen. |
| **RAG mit Quellen** | Dieselben berechtigten Dokumentrevisionen und Fragen. | Wurde der Beleg gefunden? Kam er tatsächlich beim Modell an? Ist die Antwort belegt und die Quellenangabe korrekt? |
| **Lange Eingabe** | Gleicher Umfang, gleiche erwartete IDs und gleiches Ausgabebudget. Bei einem Positionsvergleich nur die Lage der Belege ändern. | Gefundene IDs, präzise Fundstellen, übersehene IDs, falsche Treffer, Zeit und Ressourcen. |
| **Wiederanlauf** | Neues Gespräch, gleicher Auftrag und dieselbe freigegebene Projektakte. | Wurde die richtige Entscheidung samt Revision wiedergefunden? Blieb eine alte einmalige Erlaubnis unwirksam? |

Die [Originalarbeit zu SQuAD 2.0](https://aclanthology.org/P18-2124/) zeigt, warum belegbare und unbeantwortbare Fragen zusammen in eine Aufgabe gehören. [Lost in the Middle](https://arxiv.org/abs/2307.03172) untersucht den Einfluss der Belegposition in langen Eingaben. Beides hilft bei der Gestaltung eigener Kontrollen, bestätigt aber nicht Hosts konkrete Zahlen für Qwen oder die Kapazität irgendeines Servers. Für den Anfang reichen wenige handgeprüfte Fälle mit eindeutiger Erwartung und einem bewusst falschen Gegenfall. Bei Produktentscheidungen ausweiten und die Ergebnisse reproduzierbar halten. [Chunking und Hybrid Search](../rag/chunking-und-hybrid-search.md)

### Unabhängige Abnahme: Regeln offenlegen, einzelne Prüffälle getrennt halten

[StrongDMs eigener Bericht](https://factory.strongdm.ai/) beschreibt eine Abkürzung, mit der enge Tests grün wurden: Eine Prüffunktion gab einfach immer wahr zurück. Deshalb beschreibt das Team fachliche Ende-zu-Ende-Szenarien, die oft außerhalb des Arbeits-Repos liegen. [Philipp Michalik ordnet das als Holdout-Prinzip ein](https://www.pm-michalik.de/de/blog/was-ist-eine-software-factory). Das ist kein Nachweis, dass jedes unabhängige Szenario alle Abkürzungen erkennt, oder dass menschliche Freigabe überall entfallen kann.

**Für einen eigenen Auftrag:** Sage dem Agenten ausdrücklich die fachliche Regel und gib mindestens einen sichtbaren Normal- und Fehlerfall. Halte weitere repräsentative Varianten in einem getrennten Review-Pfad, auf den der Umsetzungsagent keinen Schreibzugriff hat. Beispiel: Ein Import muss ungültige Zeilen ablehnen, ohne gültige Dateien zu verwerfen. Ein unabhängiger Abnahmelauf kann beide Richtungen mit neuen synthetischen Eingaben überprüfen. Benenne getesteten Commit, erwartete und tatsächliche Beobachtung sowie das Freigaberecht getrennt. Nur eine Gesamtpunktzahl zu liefern ist für die Fehleranalyse oft zu wenig. Wenn ein Fall scheitert, betroffene Regel und Beleg nachhalten, ohne den Agenten das Gate oder die Bewertungsgrundlage selbst ändern zu lassen. Keine eigene StrongDM-Ausführung.

### Gegenprobe: Zeigt der Test den gewünschten Fehler wirklich?

[white duck](https://whiteduck.de/das-playbook-fuer-den-ki-nativen-sdlc-was-es-richtig-macht-und-welche-vier-pruefungen-wir-ergaenzen-wuerden/) trennt eine unveränderliche Testdatei von der Frage, ob sie den Defekt überhaupt erkennt. Das eine ist eine Schreib- oder Freigaberegel; das andere prüfst du am Verhalten. Führe für einen gezielten Nachweis drei Läufe aus: erwarteter Code grün, absichtlich falsche Implementierung am **passenden Fehler** rot, nach Wiederherstellung erneut grün. Beispiel: Ein Grenzwert-Test muss scheitern, wenn der exakt erlaubte Grenzwert plötzlich abgelehnt wird. Ein fehlgeschlagener Build allein wäre dafür kein Nachweis.

[Stryker](https://stryker-mutator.io/docs/mutation-testing-elements/mutant-states-and-metrics/) nennt eine Änderung „survived“, wenn alle Tests damit weiter bestanden werden. Ein solcher Befund ist eine konkrete Frage an Test oder Mutante, kein pauschales Qualitätsurteil. Einen Hook zusätzlich daran messen, ob er eine unzulässige Änderung wirksam blockiert, oder nur protokolliert. Keine Gegenprobe aus diesem Abschnitt ausgeführt.

### Medienaufgaben: Laufzeit und fertiges Ergebnis getrennt prüfen

[Tobias Selb](https://de.linkedin.com/posts/tobias-selb-a56bb345_weil-der-testvergleich-bzgl-ai-working-activity-7536756953319145473-x9BJ) beschreibt einen automatisierten Versuch: Mehrere Modellkonfigurationen erzeugten aus demselben Auftrag eine eigenständige HTML-Datei mit Canvas-Animation; eine nachgelagerte Pipeline rendert und montiert die Videos. Bei einer Ausgabe berichtet er von niedriger Bildrate beim Rendern in Chromium und zu schnellen Bewegungen im Endvideo. Das ist ein Befund zu diesem Lauf. Der Beitrag belegt nicht, wodurch sich die Abspielgeschwindigkeit genau änderte, oder welches Modell allgemein besser abschneidet. Auch ist anhand der veröffentlichten Zahlen nicht eindeutig, welche Pipeline-Schritte in Zeit und Kosten eingingen.

**Für einen eigenen Auftrag:** Gib Auflösung, Videodauer, Ausgabe-FPS und eine sichtbare Bewegung mit definierter Dauer vor. Miss Modelllauf, Rendering und Kodierung getrennt. Prüfe danach Dauer, Bildzahl und Bewegungszeit am fertigen Video. Bei interaktiver Vorschau soll sich die Szene an der verstrichenen Zeit orientieren, nicht an der Zahl der `requestAnimationFrame`-Aufrufe ([HTML-Standard](https://html.spec.whatwg.org/multipage/imagebitmap-and-animations.html#animation-frames), [MDN](https://developer.mozilla.org/en-US/docs/Web/API/Window/requestAnimationFrame)). Für einen Offline-Vergleich lässt sich die Sollzeit direkt aus dem Frame-Index ableiten: Bei 30 FPS gehört Frame 90 zu Sekunde 3, auch wenn seine Berechnung länger dauert. Die nummerierte Bildfolge anschließend mit der ausdrücklich festgelegten Eingangsbildrate kodieren ([FFmpeg: image2](https://ffmpeg.org/ffmpeg-formats.html#image2)). Das ist ein Prüfvorschlag, kein Nachbau des veröffentlichten Versuchs.

## 6. Vor dem Abschicken und beim Abnehmen

Vorher einmal lesen wie ein neuer Kollege: **Wüsste ich, wo ich anfange, was ich liefern soll und wo ich stoppen muss?** Falls nicht, fehlt meist ein Beispiel, eine verbindliche Quelle oder ein Grenzfall. Nicht jeden Zwischenschritt vorschreiben, wenn dieselbe Grenze direkt am Ergebnis prüfbar ist.

Danach nicht nur „fertig“ prüfen: Gehören Test, Diff und Nachweis zum selben Stand? Wurden die Gegenproben tatsächlich ausgeführt? Wurden Unklarheiten als offen festgehalten? Und ist das, was das Team behalten will, in der Projektakte auffindbar? Eine Antwort im Chat kann die Arbeit erklären. Die dauerhaft benötigte Entscheidung gehört dorthin, wo der nächste Mensch oder Agent sie wiederfindet.

**Nachweisgrenze:** Primärquellen und die verlinkte Code-Revision wurden am 12.12.2026 geprüft. Die Vorlage und die Prüfideen sind Arbeitsvorschläge; kein eigener Prompt-, Modell-, RAG- oder Lasttest.

### Worktree angelegt heißt noch nicht testbereit

[Andre Löwen](https://de.linkedin.com/posts/andre-loewen_rewegroupvoices-activity-7536686333281619968-dpo6) beschreibt einen Agenten, der wegen fehlender Testpakete und einer Projektregel nicht testen durfte. Das ist ein Erfahrungsbericht, kein nachgewiesener OpenWaggle-Fehler. Die [OpenWaggle-Dokumentation](https://openwaggle.ai/docs/developer-workflow/projects-and-worktrees/) unterscheidet Git-Checkout und Workspace-Vorbereitung; ein Worktree allein ist keine Sicherheitsgrenze.

**Regel für einen eigenen Agenten:** Die Vorprüfung nennt Arbeitsverzeichnis, SDK, freien Platz, freigegebene Paketquellen und vorgesehenen Testbefehl. Den Restore bereits deklarierter Pakete aus vorab zugelassenen Quellen im eigenen Arbeitsbereich ausdrücklich von neuen Paketen, Versions- oder Feedänderungen und globalen Installationen unterscheiden. Für .NET hält [NuGet Locked Mode](https://learn.microsoft.com/nuget/consume-packages/package-references-in-project-files#restore-behavior-with-lock-file) den Paketstand fest, aber keine Sandbox oder Netzfreigabe. Bei der [Quellenzuordnung](https://learn.microsoft.com/nuget/consume-packages/package-source-mapping) kann ein bereits vorhandenes Paket aus dem globalen Cache ohne neuen Quellenlookup übernommen werden. Deshalb bei einer Quellenabnahme einen getrennten Cache einplanen. Sind die Voraussetzungen nicht erfüllt, bleibt „Tests nicht gestartet“ sichtbar und wird nicht als grüner Test ausgegeben. Kein eigener OpenWaggle-Lauf und keine Änderung einer Projektfreigabe.

### Drei Angaben reichen als Einstieg, nicht als Freigabe

[Roland Golla, Never Code Alone](https://blog.nevercodealone.de/claude-code-prompten/) fasst einen Hinweis von Boris Cherny als Ziel, gewünschte Bearbeitungstiefe und Prüfweg zusammen. [Anthropics Claude-Code-Dokumentation](https://code.claude.com/docs/en/how-claude-code-works) bestätigt den allgemeinen Ablauf aus Kontext erfassen, handeln und Ergebnis prüfen. Für einen kleinen Bug braucht der Agent oft nicht mehr: „Die Suche zeigt bei null Treffern einen Hinweis. Begrenze die Änderung auf die Ergebnisansicht. Prüfe einen Treffer und null Treffer am betroffenen Einstiegspunkt.“

Ein Modellparameter für `effort` ist kein hartes Kosten-, Zeit- oder Werkzeuglimit. Notwendige Grenzen bleiben in der Anwendung oder CI erzwungen. Der dokumentierte Befehl [`/doctor prompt-audit`](https://code.claude.com/docs/en/commands) hilft ab Claude Code 2.1.283 bei der Sichtung alter Anweisungen. Eine vorgeschlagene Regeländerung ersetzt weder eine Freigabe noch die Prüfung, ob eine technische Sperre weiterhin gebraucht wird. Die einzelnen Modell-/Effort-Empfehlungen und der erwähnte formale SDK-Nachweis sind hier nicht geprüft.
