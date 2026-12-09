---
title: "AI-KnowledgeBase: Drei Einstiege zum Ausprobieren"
kind: guide
updated: 2026-12-09
tags: [einstieg, agentic, lokale-ki, rag, python, dotnet]
---

# AI-KnowledgeBase: Drei Einstiege zum Ausprobieren

Du musst keinen Agenten bauen, um die AI-KnowledgeBase zu nutzen. Such dir eine Frage aus, die du selbst nachprüfen willst. Der einfachste Einstieg ist die PDF-Übung: Die Datei hat drei Seiten und lässt sich ohne Installation öffnen.

| Was willst du prüfen? | Was brauchst du? | Woran erkennst du das Ergebnis? |
| --- | --- | --- |
| [Steht der PDF-Treffer wirklich auf der angegebenen Seite?](../rag/dotnet-pdf-inhaltssuche.md#direkt-ausprobieren-ist-der-treffer-auf-der-seite-sichtbar) | Einen PDF-Viewer; die synthetische PDF ist verlinkt. | Auf Seite 3 siehst du `WILLOW`. Die versteckte Textebene enthält `PAPERCLOUD`. Die Seitennummer allein reicht als Beleg nicht. |
| [Hat der Agent das richtige Tool aufgerufen?](openai-cookbook-tool-eval-python-und-csharp.md#direkt-ausprobieren) | Git und Python 3.12. Dieselben Daten lassen sich auch mit .NET 10 prüfen. Kein Modellserver, kein Schlüssel. | Neun Fälle liefern die erwarteten Ergebnisse. Änderst du im positiven Fall das beobachtete Argument, bricht der Test ab. |
| [Antwortet mein lokaler Modellserver?](../lokal/openai-python-lokale-api-vertraege.md#erster-check-antwortet-mein-lokaler-modellserver) | Bereits laufendes Ollama oder LM Studio auf demselben Rechner und `curl`. | Du siehst, ob die Schnittstelle antwortet und welche Modell-IDs sie meldet. Der Check sendet keinen Prompt und beweist keine Inferenz. |

## Lernpfad: Vom angenommenen Auftrag bis zum Wiederanlauf

Stell dir einen Agenten vor, der einen Bericht erstellt. Du schickst den Auftrag ab, schließt den Browser und möchtest später wissen, ob der Bericht fertig ist. Dazu muss die Anwendung drei verschiedene Zusagen prüfen:

1. **„Dein Auftrag ist gespeichert.“** [C#-Channel ausprobieren](channel-trywrite-auftragsannahme.md#direkt-ausprobieren). Ein erfolgreiches `TryWrite` reicht dafür nicht: Ein Weckhinweis kann verworfen werden. Die Annahmequittung gehört zum gespeicherten Auftrag.
2. **„Ein Worker hat den Auftrag übernommen.“** [SQLite-Claim ausprobieren](sqlite-claim-erst-nach-commit.md#direkt-ausprobieren). Der Worker darf erst loslegen, nachdem seine Reservierung bestätigt ist. Eine gerade blockierte Reservierung bedeutet nicht, dass die Queue leer ist.
3. **„Der Bericht ist gespeichert und überprüft.“** [Crash nach dem Ziel-Commit ausprobieren](crash-nach-ziel-commit.md#direkt-ausprobieren). Nach einem Absturz kann das Ergebnis bereits im Ziel stehen, obwohl der Auftragsstatus noch offen ist. Der neue Worker prüft die Wirkung, statt einfach erneut zu schreiben.

**Kleine Abnahme für dein Projekt:** Unterbrich zuerst nach dem Speichern des Auftrags, aber vor dem Wecken des Workers. Der Auftrag muss nach dem Neustart wieder auffindbar sein. Unterbrich dann nach dem Speichern des Berichts, aber vor dem Aufgabenabschluss. Der Bericht darf nicht doppelt entstehen. Die drei Übungen liefern dafür Einzelbelege aus C# und Python; sie testen nicht gemeinsam eine vollständige Anwendung.

## So kannst du das auf dein Projekt übertragen

Formuliere zuerst, was du wirklich belegen willst. „Die Seite wurde gefunden“, „der richtige Aufruf wurde beobachtet“ und „die Anfrage wurde beantwortet“ sind jeweils verschiedene Prüfkriterien. Schreib dann einen Fall auf, der bestehen soll, und einen, den die Prüfung zurückweisen muss. Der zweite Fall zeigt dir, ob du dem ersten Ergebnis trauen kannst.

**Wenn du danach tiefer einsteigen willst:** [Prüfe, ob ein Worker nach einem Timeout weiterläuft](../dotnet/timeout-ist-kein-worker-stopp.md#direkt-ausprobieren-ist-der-worker-wirklich-fertig). Dasselbe Labor gibt es in Python und C#.

Die verlinkten Artikel trennen ausgeführte Versuche, Herstellerdokumentation und offene Fragen. Dort stehen auch die jeweiligen Versionen und technischen Grenzen. Wenn eine Anleitung bei dir anders läuft, hilft ein [GitHub-Issue](https://github.com/MaikHo/AI-KnowledgeBase/issues) mit Betriebssystem, Versionen, Schritt und Ergebnis. Bitte keine Schlüssel oder vertraulichen Dokumente anhängen.
