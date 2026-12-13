---
title: "Structured Outputs mit Ollama: JSON-Form und fachliche Prüfung"
kind: guide
updated: 2026-12-13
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

## Derselbe Client ist nicht derselbe API-Vertrag

**Quellenprüfung 11.12.2026:** Die [Kompatibilitätsdoku](https://docs.ollama.com/api/openai-compatibility#v1-chat-completions) nennt bei lokalem `/v1/chat/completions` das Feld `response_format`. Der [Quellcode von Ollama v0.40.21](https://github.com/ollama/ollama/blob/v0.40.21/openai/openai.go) übersetzt bei `type: "json_schema"` das innere `json_schema.schema` ins native Format. Das native `/api/chat` erwartet dagegen das Schema direkt unter `format`. Die [Doku zu Structured Outputs](https://docs.ollama.com/capabilities/structured-outputs) schließt Ollama Cloud derzeit ausdrücklich aus. Ein OpenAI-kompatibler Client oder eine lokale URL mit einem weitergereichten Cloud-Modell ist deshalb kein Beleg für lokale Schemaunterstützung.

**Abnahmevorschlag, nicht ausgeführt:** In C# und Python für die zwei lokalen Routen getrennt den versionsgebundenen ausgehenden JSON-Body und danach dieselben Host-Regeln prüfen. Eine Route ohne belegte Schema-Unterstützung nicht still als erfolgreich deklarieren, nur weil sie einmal gültiges JSON liefert. Die Trennung von Schema und Berechtigungsprüfung entspricht [Handbuch Kap. 6.1](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/01_Function_Calling.md); hier geht es um Antwortdaten, nicht um ausführbare Tools. Kein lokaler oder Cloud-Modellaufruf.

## Doppelte Felder schon beim Parsen ablehnen

**Quellenprüfung 13.12.2026:** Die Modellantwort `{"status":"found","status":"no_evidence","documentId":null,"page":null}` enthält zwei Werte für dasselbe Feld. Wenn der Parser daraus schon ein Wörterbuch mit nur einem Wert gemacht hat, sieht die anschließende Schemavalidierung den Widerspruch nicht mehr. Deshalb gehört dieser synthetische Fall vor die Schema- und Fachprüfung.

- **C#/.NET 10:** Beim DOM-Parsing `JsonDocument.Parse(content, new JsonDocumentOptions { AllowDuplicateProperties = false })` verwenden. Die [.NET-10-Dokumentation](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-10/libraries#option-to-disallow-duplicate-json-properties) zeigt, dass dieser Fall eine `JsonException` auslöst.
- **Python 3.12:** `json.loads` behält standardmäßig den letzten Wert. Mit `object_pairs_hook` bekommt eine Prüffunktion zunächst alle Schlüssel-Wert-Paare jedes Objekts; bei einem wiederholten Schlüssel kann sie einen Fehler melden, statt ein Wörterbuch zurückzugeben. Siehe [Python-Dokumentation zu wiederholten Namen](https://docs.python.org/3.12/library/json.html#repeated-names-within-an-object).

In beiden Clients heißt das Ergebnis **ungültige Modellantwort**, nicht `no_evidence`. Dokumentation geprüft; kein Parser- oder Modelllauf ausgeführt.

### Python: JSON-Konstanten und doppelte Schlüssel separat behandeln

[JSON nach RFC 8259 § 6](https://www.rfc-editor.org/rfc/rfc8259#section-6) erlaubt die unquotierten Konstanten `NaN`, `Infinity` und `-Infinity` nicht. [Python 3.12](https://docs.python.org/3.12/library/json.html#infinite-and-nan-number-values) akzeptiert sie standardmäßig. `object_pairs_hook` prüft Objektschlüssel; für diese Konstanten ist `parse_constant` zuständig. Beide können vor der eigentlichen Schema- und Fachprüfung abweisen:

```python
import json

def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"Doppeltes JSON-Feld: {key}")
        result[key] = value
    return result

def reject_constant(token):
    raise ValueError(f"Keine JSON-Zahl: {token}")

decoded = json.loads(content, object_pairs_hook=unique_object,
                     parse_constant=reject_constant)
```

Der zweite synthetische Abnahmefall für beide Clients ist `{"status":"found","documentId":"R1","page":NaN}`: Die Modellantwort ist ungültig. Ein gequotetes `"NaN"` ist dagegen gültiger JSON-Text, aber nach dem obigen Schema keine Seitennummer. `parse_constant` prüft nicht die Größenordnung gültiger JSON-Zahlen; der Host muss weiterhin seine fachlichen Wertebereiche prüfen. Quellen geprüft; Beispiel nicht ausgeführt.
