---
title: "Structured Outputs mit Ollama: JSON-Form und fachliche Prüfung"
kind: guide
updated: 2026-12-11
tags: [ollama, structured-outputs, json-schema, dotnet, python]
description: "Ein Antwortschema für Dokumentbelege definieren und in C# und Python an denselben Grenzfällen prüfen."
---

# Structured Outputs mit Ollama: JSON-Form und fachliche Prüfung

Ein Dokumentassistent soll zu einer Antwort die Fundstelle liefern. Freitext wie „steht ungefähr auf Seite 3“ ist dafür schlecht weiterzuverarbeiten. Ein festes Antwortformat hilft der Anwendung, **die Fundstelle zu lesen**. Ob sie stimmt und der Nutzer sie sehen darf, prüft die Anwendung selbst.

## JSON-Modus, Schema und Tool Calling

Die [Ollama-Dokumentation](https://docs.ollama.com/capabilities/structured-outputs) und der [Vertrag von `/api/chat`](https://docs.ollama.com/api/chat) unterscheiden für `format` zwischen dem String `"json"` und einem JSON-Schema als **Objekt**. Der erste Fall beschreibt das Ausgabeformat; der zweite gibt zusätzlich die erwartete Form vor. Bei nicht gestreamten Antworten das innere `message.content` aus der äußeren API-Antwort lesen und separat parsen. Das hier ist eine Beschreibung des dokumentierten lokalen Endpoints, kein Nachweis für jedes Modell, andere Endpoints oder Anbieter.

Für die synthetische Übung übergibt der Host bereits autorisierte Dokumente an das Modell. Die Antwort enthält **entweder** eine Fundstelle **oder** den Zustand `no_evidence`. Eine Antwort ist kein Tool-Aufruf, und auch ein separates Tool-Argument wäre keine Berechtigung. Siehe [Eingabe, Ausgabe und Autorisierung](../agentic/llmon-n8n-eingabe-ausgabe-autorisierung.md).

## Kleines Antwortschema

```json
{
  "type": "object",
  "properties": {
    "status": { "type": "string", "enum": ["found", "no_evidence"] },
    "documentId": { "type": ["string", "null"] },
    "page": { "type": ["integer", "null"], "minimum": 1 }
  },
  "required": ["status", "documentId", "page"],
  "additionalProperties": false
}
```

Der Host verlangt außerdem: Bei `found` sind ID und Seite gesetzt, bei `no_evidence` beide null. Eine bekannte ID allein genügt nicht: Die Seite muss zur ausgewählten Dokumentrevision und zu den für diesen Auftrag freigegebenen Fundstellen passen. Selbst dann ist nicht automatisch belegt, dass die Seite die Antwortaussage stützt. Die Feldregeln sind [JSON Schema](https://json-schema.org/understanding-json-schema/reference/object); die fachlichen Regeln und Zugriffsentscheidungen gehören in den Host, nicht in den Prompt.

## Dieselben Grenzfälle in C# und Python

In C# den äußeren Response prüfen, anschließend `message.content` mit `System.Text.Json` lesen. Beim typisierten Einlesen unbekannte Felder bewusst behandeln: [System.Text.Json ignoriert nicht zugeordnete Felder standardmäßig; `Disallow` ändert das](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/missing-members). Das allein ersetzt weder JSON-Schema- noch Fachprüfung. In Python entsprechend JSON parsen und dasselbe Schema plus dieselben Fachregeln prüfen. Eine gemeinsame Testfixture verhindert, dass die beiden Clients still verschiedene Regeln akzeptieren.

| Synthetische Ausgabe | Erwartung im Client |
| --- | --- |
| `{"status":"found","documentId":"R1","page":3}` | Nur übernehmen, wenn R1 in der freigegebenen Revision vorliegt und Seite 3 als Beleg zu diesem Auftrag gehört. |
| `{"status":"no_evidence","documentId":null,"page":null}` | Kontrolliert „kein Beleg“ anzeigen, ohne Fundstelle zu erfinden. |
| `{"status":"found","documentId":"R1","page":"3"}` | Schemafehler: Text ist keine Seitennummer. |
| `{"status":"found","documentId":"FREMD","page":1}` | Fachlich ablehnen, obwohl das Schema passt; keine fremden Daten nachladen. |
| `{"status":"no_evidence","documentId":"R1","page":3}` | Fachlich ungültig, obwohl das Schema passt. |
| Ausgabe endet mitten im JSON | Kein Ergebnis übernehmen. Unvollständige Modellantwort vom validen Zustand `no_evidence` unterscheiden. |

**Prüfstand 11.12.2026:** Öffentliche Dokumentation abgeglichen. Die Tabelle ist ein gemeinsamer Abnahmevorschlag, kein ausgeführter C#-, Python- oder Modelltest. Einen späteren Lauf mit Modell-ID, Runtime-Version und getrennten Zählern für Parse-, Schema- und Fachfehler dokumentieren. Vertiefung: [PDF-Inhaltssuche mit Seitenbeleg](../rag/dotnet-pdf-inhaltssuche.md).
