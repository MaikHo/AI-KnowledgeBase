---
title: "Agent Skills mit NuGet ausliefern"
kind: guide
updated: 2026-12-10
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

## Was gehört hinein?

Das konkrete Beispiel aus Peusers Test-SDK: Eine Testkette kann grün aussehen, obwohl der eigentliche HTTP-Aufruf fehlt. Genau so eine wiederkehrende, versionsabhängige Falle gehört in einen Skill. Für Snapshot-Tests sollte die Anleitung zwischen „Antwort hat sich verändert“ und „Änderung ist beabsichtigt“ unterscheiden. Ein neuer grüner Snapshot beweist nicht, dass die API weiterhin den erwarteten Vertrag erfüllt.

Trennlinie: Ein Skill **erklärt**, ein Test oder Analyzer **prüft**. Falls die Regel zwingend ist und zuverlässig geprüft werden kann, sollte der Build nicht darauf vertrauen, dass das Modell die Anleitung befolgt.

## Wie wir den Nutzen prüfen würden

1. **Paketinhalt:** In einem sauberen Verbraucherprojekt zwei unterschiedliche Paketversionen testen. Jeweils Paket-ID, Version, Pfad und Dateihash mit dem erwarteten Skill abgleichen. Auch Wechsel zurück auf die ältere Version und Entfernen der Referenz prüfen.
2. **Erkennung:** Im gewählten OpenCode-Stand sichtbar nachweisen, dass genau der freigegebene Skill erkannt und bei Bedarf geladen wird. Einen gleichnamigen handgepflegten Skill nicht überschreiben.
3. **Nutzen:** Dieselbe Aufgabe mit und ohne Skill prüfen: Wird der HTTP-Aufruf wirklich ausgeführt? Wird ein unerwarteter Snapshot-Unterschied zuerst erklärt? Zusätzlich Modellaufrufe und Eingabetokens erfassen. Erst dann über Nutzen oder Kontext-Ersparnis sprechen.

**Nachweisstand:** Nur die verlinkten Quellen abgeglichen. Nichts installiert, kein Build-Target ausgeführt und keinen Lauf mit OpenCode oder einem lokalen Modell gemessen. Siehe auch [kuratierte Skill-Sammlungen](kuratierte-skill-sammlungen.md).
