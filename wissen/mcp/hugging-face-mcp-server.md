---
title: "Hugging Face MCP Server: Tool-Katalog und Berechtigungen"
kind: guide
updated: 2026-12-09
tags: [mcp, authorization, tool-use, hugging-face]
description: "Ein Quellcodebeispiel zur getrennten Prüfung von Tool-Liste, Zugriffsrechten und Aufrufergebnis."
---

# Hugging Face MCP Server: Tool-Katalog und Berechtigungen

## Hugging Face MCP: Tool-Liste, Freigabe und Ergebnis sind getrennt

**Quellenreview, 09.12.2026:** [Hugging Face MCP Server, Quellstand `6251a22d`](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/README.md), [MIT](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/LICENSE). Oberfläche zum Hugging Face Hub und zu angebundenen Tools, kein Offline-Dokumentenserver. Nicht verbunden oder ausgeführt; keine Tokens, API-Anfragen an einen MCP-Endpunkt oder Upstream-Tool-Aufrufe.

- **Tools passend zur Identität registrieren.** Die [Server-Factory](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/app/src/server/mcp-server.ts#L320-L381) berechnet die Fähigkeiten des Aufrufers, wählt vor der Registrierung ein Tool-Set und lässt serverseitig deaktivierte Tools weg. Die [Upstream-Testdatei](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/app/test/server/immutable-tool-registration.test.ts#L47-L72) prüft in einem Beispiel die sichtbare Liste, serverseitig deaktivierte Tools und `listChanged: false`. Quellcodebefund, keine eigene Testausführung. Für .NET: nur geeignete Werkzeuge veröffentlichen, ihre Aufrufberechtigung und die aktuelle Zugriffsberechtigung für das konkrete Objekt im Use Case trotzdem erneut prüfen. Eine alte Tool-Liste darf bei Rechteentzug kein Zugriffsschlüssel sein.
- **Hinweise fremder Tools konservativ behandeln.** Der [Metadaten-Adapter](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/app/src/server/utils/remote-tool-annotations.ts#L1-L23) meldet ungeprüfte Upstream-Tools nicht als lesend/idempotent; er verwendet konservative Hinweise für potenziell verändernde und externe Wirkungen. Die Hinweise helfen dem Client bei seiner Darstellung, erteilen aber keine Rechte und erzwingen keinen Schreibschutz. Keine Sicherheitsfreigabe daraus ableiten, dass ein fremder Server sich als read-only einstuft.
- **HTTP-Erfolg ist kein Tool-Erfolg.** Der [HTTP-Transport](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/app/src/server/transport/stateless-http-transport.ts#L395-L434) erkennt sowohl JSON-RPC-Fehler als auch `result.isError`; die [Fehlermetadaten](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/mcp/src/types/tool-result.ts#L1-L36) trennen stabile Kategorien von Rohtext. Für einen eigenen Host Transport, MCP-Ergebnis und bestätigten fachlichen Effekt getrennt protokollieren. Lieferausfall bei der Identitätsprüfung und ungültige Anmeldedaten sind ebenfalls unterschiedliche Zustände (vgl. [401/503 im Transport](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/app/src/server/transport/base-transport.ts#L417-L445)).
- **Katalog-Cache ist keine Autorität.** Der [versionsgebundene Transport](https://github.com/huggingface/hf-mcp-server/blob/6251a22d1efec832e736ee631f520bf9cd975d82/packages/app/src/server/transport/stateless-http-transport.ts#L1063-L1090) nutzt einen Fähigkeitsfingerabdruck für Definitionsprüfungen. Auch bei [protokollseitigen Cache-Hinweisen](https://blog.modelcontextprotocol.io/posts/2026-07-28/) Tool-Liste und Ressourcenzugriff getrennt halten: Cache privat, an Berechtigungs-/Konfigurationsstand gebunden; aktuelle Rechte bei Ausführung immer serverseitig prüfen.

**Abnahmevorschlag (nicht ausgeführt):** Synthetischer C#-MCP-Server mit zwei Testidentitäten und einem lesenden Tool. Nur die zulässige Identität bekommt das passende Tool; nach Rechteentzug schlägt auch die Ausführung aus einer zuvor geladenen Tool-Liste fehl. Ein vom Stub als read-only bezeichnetes Fremdtool gewinnt keine Rechte. Ein HTTP-200 mit `isError: true` wird als fehlgeschlagener Tool-Aufruf erfasst. Kein Bedarf, dafür einen externen Dienst anzubinden.

[Zur Übersicht über MCP 2026-07-28](protokoll-2026-07-28.md).
