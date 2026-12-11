---
title: "Agent Skills mit NuGet ausliefern"
kind: guide
updated: 2026-12-11
tags: [skills, nuget, dotnet, opencode, msbuild]
---

# Agent Skills mit NuGet ausliefern

Bibliothek und Anleitung können gemeinsam versioniert werden. Ein Team, das noch Version 1.x verwendet, kann damit die Anleitung für 1.x bekommen statt einer Beschreibung der API auf `main`. Wichtig: **Im Paket enthalten**, **ins Projekt übernommen** und **vom Agenten geladen** sind drei verschiedene Zustände. Stand: 10.12.2026.

## Zwei Lieferwege, derselbe Zweck

| Ansatz | Was passiert? | Grenze |
| --- | --- | --- |
| [Microsoft .NET Blog, 03.11.2026](https://devblogs.microsoft.com/dotnet/delivering-skills-in-nuget-packages/) | Ein konventioneller Pfad ist `skills/<id>/SKILL.md` im Paket. Restore legt die Paketdateien im NuGet-Cache ab. `dotnet-inspect` kann die Skills anzeigen; `dotnet-package-skills install` kann die gefundenen Skills separat nach `.agents/skills` kopieren. Der gezeigte Installationslauf betrachtet direkte Abhängigkeiten. | Restore allein installiert keinen Skill in OpenCode. Nach Änderung einer Paketversion muss die Kopie erneut geprüft und synchronisiert werden. Die Werkzeuge sind separate Tools, keine eingebauten NuGet-Befehle. |
| [René Peuser, 09.12.2026](https://renepeuser.github.io/blog/2026-ship-the-ai-skill-inside-your-nuget-package/) | Sein Test-SDK liefert den Skill unter `claude-skills/` und eigene MSBuild-Targets mit. Ein Consumer-Build mit konfiguriertem Ziel kopiert die Dateien nach `.claude/skills`. Im Autorenversuch wurde die Kopie im Verbraucherprojekt byteweise mit der Quelle verglichen. | Das ist projektspezifische Build-Logik, keine allgemeine NuGet-Funktion. Der Nachweis belegt die Kopie, nicht, dass ein bestimmtes Modell den Skill zuverlässig nutzt. [MSBuild-Dokumentation](https://learn.microsoft.com/en-us/nuget/concepts/msbuild-props-and-targets): `buildTransitive` kann die Build-Logik auch an indirekte Konsumenten weitergeben. |

## Für OpenCode: erst prüfen, dann gezielt übernehmen

Die [OpenCode-Dokumentation](https://opencode.ai/docs/skills/) führt `.agents/skills` und `.claude/skills` als kompatible Projektpfade auf. Das erklärt den möglichen Anschluss beider Ansätze, belegt aber weder einen Test mit diesen Paketen noch einen integrierten NuGet-Cache-Scanner. Aufnahme in einen erkannten Ordner heißt auch noch nicht, dass OpenCode den Skill bei jeder Anfrage lädt oder dass das Modell ihn befolgt.

**Empfehlung für eigene Pakete:** Einen kleinen, versionsgebundenen Skill mitliefern und auf Verbraucherseite erst nach Sichtprüfung bewusst übernehmen. Herkunft (Paket-ID, Version und Pfad) festhalten, Begleitdateien und ihre Lizenzen prüfen, keine vom Paket gelieferten Skripte oder Befehle automatisch starten. Ein Build, der automatisch Agenten-Dateien schreibt, sollte die Ausnahme sein: nur mit ausdrücklicher Aktivierung, einem klar begrenzten Ziel und ohne Überschreiben handgepflegter Skills.

### Was nach einem Paketwechsel liegen bleiben kann

Die [NuGet-Paketdokumentation für `dotnet-package-skills` 0.1.0-beta.26530.1](https://www.nuget.org/packages/dotnet-package-skills/0.1.0-beta.26530.1) unterscheidet zwei Fälle: Bei einer Aktualisierung kann `install` Skills entfernen, die die neue Paketversion nicht mehr liefert. Verschwindet dagegen die **gesamte Paketreferenz**, bleiben ihre Skills zunächst liegen; der volle Projektabgleich meldet sie als veraltet. Laut Paketdokumentation lässt sich ihre Entfernung mit `uninstall --stale --dry-run` vorab prüfen. `list` kopiert nichts. Bei mehreren Versionen können gleichnamige Ziele kollidieren; dann übernimmt das Tool diese Kandidaten nicht. Für die Auswahl einer bestimmten Version `Paket-ID@Version` statt einer unversionierten Angabe verwenden.


**Interaktiv auswählen ist nicht aktualisieren.** Dieselbe Paketdokumentation beschreibt `install --interactive` als Auswahl nur für noch nicht installierte Skills. Es aktualisiert oder entfernt keine vorhandenen Kopien. Beim vollständigen Projektabgleich ohne `--package` kann der Dialog bei veralteten Einträgen sogar ausbleiben. Auch ein bewusst außerhalb der Projektreferenzen hinzugefügter Skill gilt bei `uninstall --stale` als veraltet. Deshalb die Vorschau gegen das erwartete Projekt und Zielverzeichnis prüfen, bevor etwas entfernt wird. Für OpenCode bleibt unabhängig davon die Werkzeugfreigabe des Hosts maßgeblich; ein importierter Skill ersetzt sie nicht. Siehe dazu [Berechtigungen im technischen Handbuch](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/06_Berechtigungen.md).

**Prüfgrenze:** Das ist die dokumentierte Semantik genau dieser Vorabversion, kein eigener Lauf. Nicht vom Erfolg eines Imports auf vollständige Bereinigung schließen: Nach Paketentfernung das Inventar, die Besitzzuordnung und das tatsächlich sichtbare Skill-Verzeichnis separat prüfen.

### Versionsprüfung: Beispiele aus mehreren Läufen nicht zusammenziehen

**Unabhängige Quellenprüfung, 11.12.2026.** Der [Microsoft-Beitrag vom 03.11.2026](https://devblogs.microsoft.com/dotnet/delivering-skills-in-nuget-packages/) zeigt im Abschnitt zur Paketauslieferung eine lokale Datei aus Markout **0.40.0**. Die später gezeigte Einzelansicht von `dotnet-inspect` und das Beispiel von `dotnet-package-skills install` beziehen sich auf **0.40.1**. Die Beispiele bestätigen die drei getrennten Schritte Paketinhalt, Sichtung und Kopie; sie sind aber kein durchgängiger A/B-Vergleich desselben Paketstands. Weder der gezeigte Kopiervorgang noch ein Eintrag im Projektinventar belegt, welche Datei später im Agenten-Kontext ankommt.

**Prüfkriterium:** Je Lauf die aufgelöste Paketversion, den Dateipfad im Paket und den Hash der freigegebenen Kopie gemeinsam erfassen. Beim Test der Agentenerkennung dieselbe Kopie referenzieren. Änderungen der Anleitung zwischen Releases nicht aus zwei uneinheitlichen Screenshots ableiten. Unabhängige Kriterien statt eines grünen Sammelstatus entsprechen [Handbuch Kap. 9.5](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/09_Professionelle_Softwareentwicklung/05_Tests.md). Kein eigener Restore, CLI- oder Agententest.

### Transitiv installiert heißt nicht automatisch als Skill ausgewählt

**Quellenprüfung, 11.12.2026.** Der [versionierte Pakettext für `dotnet-package-skills` 0.1.0-beta.26530.1](https://www.nuget.org/packages/dotnet-package-skills/0.1.0-beta.26530.1#readme-body-tab) grenzt den Projektlauf ohne Paketauswahl auf direkt aufgelöste Referenzen ein. Eine nur transitive Bibliothek kann im Restore-Ergebnis stehen, ohne in dieser Skill-Liste aufzutauchen. Ein unversionierter Paketname mit `--source` löst sie ebenfalls nicht über das Projekt auf, falls das Zielmanifest den Namen nicht schon kennt. Die explizite Auswahl `ID@VERSION` prüft dagegen die genau genannte, bereits extrahierte Version und braucht für die Versionsauflösung kein Projekt. Das ist keine Aufforderung, den Projektgraphen um eine direkte Referenz zu erweitern.

**Prüfentwurf:** Ein synthetisches Projekt referenziert Paket A, das Paket B mit einem Skill mitbringt. Im Restore-Ergebnis die aufgelöste B-Version festhalten. Die normale `list`-Ausgabe und `list --package B@<aufgelöste-version>` vergleichen; die zweite Zeile ist eine bewusste Einzelprüfung, kein Beweis, dass der Agent die Anleitung als Projekt-Skill geladen hat. Danach noch einzeln prüfen, welche manuelle Übernahme und spätere Pflege zulässig sind. [Handbuch Kap. 5.1](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/05_Skills_Commands_und_Hooks/01_Skills.md) behandelt die zusätzliche Vertrauensgrenze eingeführter Skills. Für diese Ergänzung wurden nur Quellen geprüft, kein Restore oder CLI-Lauf ausgeführt.

## Was gehört hinein?

Das konkrete Beispiel aus Peusers Test-SDK: Eine Testkette kann grün aussehen, obwohl der eigentliche HTTP-Aufruf fehlt. Genau so eine wiederkehrende, versionsabhängige Falle gehört in einen Skill. Für Snapshot-Tests sollte die Anleitung zwischen „Antwort hat sich verändert“ und „Änderung ist beabsichtigt“ unterscheiden. Ein neuer grüner Snapshot beweist nicht, dass die API weiterhin den erwarteten Vertrag erfüllt.

Trennlinie: Ein Skill **erklärt**, ein Test oder Analyzer **prüft**. Falls die Regel zwingend ist und zuverlässig geprüft werden kann, sollte der Build nicht darauf vertrauen, dass das Modell die Anleitung befolgt.

## Wie wir den Nutzen prüfen würden

1. **Paketinhalt:** In einem sauberen Verbraucherprojekt zwei unterschiedliche Paketversionen testen. Jeweils Paket-ID, Version, Pfad und Dateihash mit dem erwarteten Skill abgleichen. Auch Wechsel zurück auf die ältere Version und Entfernen der Referenz prüfen.
2. **Erkennung:** Im gewählten OpenCode-Stand sichtbar nachweisen, dass genau der freigegebene Skill erkannt und bei Bedarf geladen wird. Einen gleichnamigen handgepflegten Skill nicht überschreiben.
3. **Nutzen:** Dieselbe Aufgabe mit und ohne Skill prüfen: Wird der HTTP-Aufruf wirklich ausgeführt? Wird ein unerwarteter Snapshot-Unterschied zuerst erklärt? Zusätzlich Modellaufrufe und Eingabetokens erfassen. Erst dann über Nutzen oder Kontext-Ersparnis sprechen.

**Nachweisstand:** Nur die verlinkten Quellen abgeglichen. Nichts installiert, kein Build-Target ausgeführt und keinen Lauf mit OpenCode oder einem lokalen Modell gemessen. Siehe auch [kuratierte Skill-Sammlungen](kuratierte-skill-sammlungen.md).

### Paketname allein bindet die Anleitung nicht an das Projekt

**Quellenprüfung vom 11.12.2026.** Bei [`dotnet-package-skills` 0.1.0-beta.26530.1](https://www.nuget.org/packages/dotnet-package-skills/0.1.0-beta.26530.1#readme-body-tab) hat eine bereits gültige `.dotnet-package-skills.json` im ausgewählten Ziel bei einer unversionierten `--package`-Angabe Vorrang. Erst wenn das Manifest die Paket-ID nicht kennt, wertet das Tool das angegebene oder automatisch gefundene Projekt aus. `--source` allein erzwingt daher nicht die neuere Projektversion. Für einen überprüfbaren Abgleich zuerst die aufgelöste Projektversion feststellen, dann genau diese Version mit `--package Paket-ID@Version` zur Sichtung auswählen und Herkunft sowie Änderungen prüfen.

Ein ähnlich benanntes, **anderes** Tool, [`nuget-skills` 0.4.0](https://www.nuget.org/packages/nuget-skills/0.4.0#readme-body-tab), beschreibt einen zusätzlichen GitHub-Rückgriff, wenn im Paket kein Skill gefunden wird. Es sucht einen passenden Tag und kann auf den Standardbranch zurückfallen. Das Ergebnis ist dann kein Nachweis für die mit der installierten Paketversion ausgelieferte Anleitung. Für lokal kontrollierte Arbeit ist der dokumentierte Modus ohne Remote-Suche die passendere Ausgangslage. Das [Handbuch zur Skill-Portabilität](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/05_Skills_Commands_und_Hooks/06_Portabilit%C3%A4t.md) trennt passend dazu Skill-Datei und Host-Konfiguration. Beide Aussagen sind Dokumentationsbefunde, keine eigenen CLI- oder OpenCode-Tests.

### Ein warmer NuGet-Cache belegt nicht den Paketfeed

**Quellenprüfung vom 11.12.2026.** Laut [NuGet-Dokumentation zu Package Source Mapping](https://learn.microsoft.com/en-us/nuget/consume-packages/package-source-mapping) findet kein Quellenabgleich statt, wenn die konkrete Paketversion bereits im globalen Paketordner liegt. Ein erfolgreiches Restore mit warmem Cache beweist daher nicht, dass die konfigurierte Feed-Zuordnung beim Download gegriffen hat. Für einen Herkunftscheck einen separaten, anfangs leeren Paketordner pro Projekt oder Prüflauf verwenden. Die [Locked-Mode-Dokumentation](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files#restore-behavior-with-lock-file) beschreibt eine andere Kontrolle: Restore soll die aufgelösten Pakete aus der Lockdatei verwenden oder bei abweichenden Abhängigkeiten scheitern.

**Für die Skill-Übernahme:** Feed-Zuordnung, festgeschriebene Paketversion und Prüfung des tatsächlich kopierten Skill-Inhalts getrennt behandeln. Auch ein reproduzierbar bezogenes Paket gibt seinen Anweisungen keine Ausführungsrechte. Das [Handbuch, Kapitel 5.1](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/05_Skills_Commands_und_Hooks/01_Skills.md) empfiehlt passend dazu, Hilfsskripte wie normalen Quellcode zu prüfen. Kein eigener Cache- oder Restore-Versuch in diesem Review.

### Eine gültige Paketsignatur prüft nicht die Anleitung

**Quellenprüfung vom 11.12.2026.** [Microsofts CLI-Dokumentation](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-nuget-verify) beschreibt `dotnet nuget verify` als Prüfung einer signierten `.nupkg`-Datei. Ab .NET 10 gibt derselbe Befehl zusätzlich den Paket-Content-Hash aus. Der Fingerprint eines Signaturzertifikats, der Content-Hash des Pakets und der Hash einer kopierten `SKILL.md` bezeichnen verschiedene Objekte. Beim Nachweis deshalb jeweils festhalten, was überprüft wurde. Eine gültige Signatur macht den unveränderten Inhalt zuordenbar; sie bestätigt weder die Korrektheit der Anleitung noch, dass die lokale Kopie noch unverändert ist.

**Entscheidung am richtigen Punkt:** Für Pakete stehen [Signaturprüfung und Zertifikat-Vertrauen](https://learn.microsoft.com/en-us/dotnet/core/tools/nuget-signed-package-verification) im SDK zur Verfügung; die Restore-Prüfung hängt von Plattform und Konfiguration ab. Den konkreten Skill und seine Begleitdateien danach separat sichten. Erst der Agent-Host entscheidet, welche Werkzeuge in der Aufgabe freigegeben sind. Das folgt der [Trennung von Skill und Ausführungsrecht im Handbuch](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/05_Skills_Commands_und_Hooks/01_Skills.md). Kein eigener Signatur-, Restore- oder Host-Test.
