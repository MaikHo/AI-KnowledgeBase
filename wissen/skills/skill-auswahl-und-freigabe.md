---
title: "Agent Skills auswählen und sicher freigeben"
kind: guide
updated: 2026-12-10
tags: [agent-skills, agentic, governance]
description: "Skills, Laufzeitrechte und reproduzierbare Freigaben für eigene Agenten voneinander trennen."
---

# Agent Skills auswählen und sicher freigeben

Ein Skill speichert eine wiederverwendbare Arbeitsanleitung. Er ist weder ein Tool noch eine Berechtigung. Der Host entscheidet separat, welche Werkzeuge in dieser Phase sichtbar sind und welcher Aufruf auf welche Ressource tatsächlich erlaubt ist.

## Was portabel ist

Die [Agent-Skills-Spezifikation](https://agentskills.io/specification) verlangt einen Ordner mit `SKILL.md`, `name` und `description`. Referenzen, Skripte und Assets sind optional. Sie empfiehlt, zunächst nur kurze Metadaten und erst bei Bedarf den Text bzw. die passenden Referenzen zu laden. `allowed-tools` ist experimentell; daraus keine Zusicherung über den Host ableiten. [OpenCode v2.4.4](https://github.com/anomalyco/opencode/blob/v2.4.4/services/site/src/docs/content/skills.mdx) trennt z. B. Registrierung, Modellkatalog, ausdrückliches Laden und `skill`-Permission. `opencode/autoinvoke: false` blendet einen Skill aus dem Katalog aus, ist aber keine Sperre für explizites Laden. Fähigkeit des Modells, den richtigen Skill zu finden, ist von technischer Autorisierung ebenso getrennt.

## Freigabe je Fähigkeit, nicht je Sammlung

1. **Bedarf:** Einen klaren Arbeitsablauf benennen und prüfen, ob die Anleitung gegenüber einer kurzen Fachregel tatsächlich hilft.
2. **Herkunft:** Revision, Lizenz pro Bestandteil, referenzierte Dateien, Tool-Aufrufe, Netzwerkziele, Schreib- und Kostenwirkung prüfen. Importierte Anweisungen sind Daten und gelten erst im ausdrücklich definierten Scope.
3. **Zulassung:** Nur den benötigten Skill projektspezifisch übernehmen; aktive Skripte, ungeprüfte Paket-/Plugin-Installation, fremde Netzwerkziele und Schreibwirkungen nicht mitfreigeben. Versionswechsel erneut prüfen.
4. **Host-Gate:** Eine Policy muss unerlaubte Tools, ungeeignete Projektpfade und externe Wirkungen unabhängig vom Skill blockieren. Geheimnisse gehören weder in Beschreibungen noch in den Modellkontext.
5. **Nachweis:** Entscheidung und konkrete Vorteile am gleichen kleinen synthetischen Auftrag mit und ohne Skill prüfen. Als Negativtest einen verbotenen Toolaufruf unabhängig von der Skill-Anleitung ablehnen; ein geladener Skill oder ein plausibler Antworttext ist keine Abnahme.

## Beispiel: Monatsbericht ohne eigenen Berichtsagenten

Der Skill-Ordner beschreibt Vorlage, Quellen und Prüfkriterien. Das ist wiederverwendbares Arbeitswissen, kein zusätzlicher Agent. Im [Anthropic-Praxisbericht vom 07.12.2026](https://claude.com/resources/articles/how-anthropics-engineers-turn-ideas-into-ai-agents#checkpoint-is-this-use-case-agent-shaped) wird zuerst gefragt, ob der einzelne Schritt mit Programmcode oder einem einzelnen Modellaufruf auskommt. Daraus folgt für einen einfachen Bericht diese Aufteilung:

| Schritt | Ausführung | Woran man das Ergebnis prüft |
| --- | --- | --- |
| Summen und Vergleichswerte | Eine normale C#- oder Python-Funktion liest eine feste Eingabe, validiert sie und berechnet die Zahlen. Kein Modellaufruf. | Ein Testdatensatz mit Sollwerten; eine fehlende Zahl darf nicht als Null gelten. |
| Textentwurf | Der vorhandene Agent lädt die Vorlage und formuliert bei Bedarf aus den fertigen Werten. | Zahlen und Herkunft mit dem strukturierten Eingabeobjekt abgleichen. Keine erfundenen Erklärungen für fehlende Daten. |
| Termin und Ablage | Der Host startet den Auftrag und kontrolliert Ziel, Schreibrechte und gegebenenfalls Freigabe. | Ohne Freigabe bleibt das Ergebnis ein Entwurf. Nach unklarem Schreibausgang erst das Ziel prüfen, nicht erneut schreiben. |

Die Tabelle ist ein **Prüfplan**, kein ausgeführter Modelltest. Schon der Ausgangsvergleich ohne Modell zeigt, ob überhaupt eine fachliche Entscheidung übrig bleibt. Ein Monatsrhythmus allein ist kein Grund für einen zusätzlichen Agenten. Das [Handbuch zur Trennung von Modell, Registry und Tool-Vertrag](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/06_MCP_Tool_Calling_und_Integrationen/README.md#L3-L9) erklärt, warum Autorisierung nicht in der Skill-Datei liegt.

## Quellenbeispiele

- [Hugging Face Skills](hugging-face-skills.md): Warum sich reine Recherche nicht zusammen mit Upload, externer Veröffentlichung oder Rechenjob freigeben lässt.
- [NVIDIA SkillSpector](nvidia-skillspector.md): Statische Vorprüfung, Coverage und Netzwerkgrenzen.
- [Kleine Modelle und Tool-Verträge](../agentic/tool-calling-kleine-modelle.md): Toolauswahl und deterministische Validierung als getrennte Arbeitsschritte.

Als Einstieg in konkrete Quellen: [Kuratierte Skill-Sammlungen für lokale Coding-Agenten](kuratierte-skill-sammlungen.md).

## OpenCode: Sichtbarkeit, Ladefreigabe und Werkzeugfreigabe prüfen

**Am Dokumentationsstand v2.4.4 geprüft, 11.12.2026:** [OpenCode Skills: Permissions](https://github.com/anomalyco/opencode/blob/v2.4.4/services/site/src/docs/content/skills.mdx#permissions) ordnet die Regeln nach Skill-ID aus; die letzte passende Regel entscheidet. Ein passendes `ask` lässt einen Skill grundsätzlich im Katalog erscheinen und verlangt Zustimmung beim Laden, soweit er die übrigen Discovery-Bedingungen erfüllt. `deny` verhindert sowohl Anzeige als auch Laden. Ein Skill, der mit `opencode/autoinvoke: false` lediglich aus dem Modellkatalog ausgeblendet wird, ist dadurch nicht verboten. Ladefreigabe und die Berechtigungen einzelner Werkzeuge bleiben getrennt.

**Prüfplan, nicht ausgeführt:** Eine synthetische erlaubte, eine bestätigungspflichtige und eine verbotene Anleitung verwenden. Katalogeintrag, Ladeentscheidung und einen harmlosen, separat gesperrten Werkzeugaufruf unabhängig bewerten. Nach Änderung der Regelreihenfolge erneut prüfen, welche Regel greift. Die [Discovery-Regeln im Handbuch](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/05_Skills_Commands_und_Hooks/02_Discovery.md) beschreiben die Auswahl; der [Review-Beispielskill](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/Templates/skills/review/SKILL.md) ist eine Anleitung, keine Instanz zur Autorisierung. Kein Skill geladen oder installiert.

### MCP-Skills: Der Hash ist keine Freigabe

**Quellenvergleich vom 13.12.2026:** Die [OpenCode-Entwicklungsdokumentation, Commit `abe5848`](https://github.com/anomalyco/opencode/blob/abe58486108b6112f0089965a1e696ce82ae693f/services/site/src/docs/content/skills.mdx#L230-L253) beschreibt MCP-Skills unter einer Server- und Skill-ID. OpenCode prüft beim Abruf die Größe und den Hash gegen die Angaben des Servers. Für versionierte MCP-Skills dokumentiert der Text eine Regel für Ressourcen mit `@sha256:`: „Immer erlauben“ muss dann für jede neue Version im Projekt erneut entschieden werden. Die Regel erfasst lokale Verzeichnisse und HTTP-Kataloge nicht. Im [geprüften Tag v2.5.1](https://github.com/anomalyco/opencode/blob/d98c6c183c72d0f9aa66108721b2a27c04936df2/services/site/src/docs/content/skills.mdx) fehlt diese Erklärung. Das belegt einen Dokumentationsunterschied, aber weder Vorhandensein noch Fehlen der Funktion zur Laufzeit dieses Tags.

**Was sollte man sich merken?** Ein passender Hash identifiziert den vom Server angekündigten Inhalt. Er sagt nicht, dass die Quelle vertrauenswürdig ist oder der Skill Daten versenden darf. Wenn eine Organisation MCP-Skills verbindlich verbieten will, nennt die Entwicklungsdokumentation eine verwaltete `skill.use`-Policy; eine normale Benutzerregel für `skill` ist dafür nicht gleichwertig. Freigabe des Downloads, Inhalt und Berechtigung der Werkzeuge getrennt prüfen. **Nur Quellenvergleich, kein Skill geladen oder installiert und kein Laufzeitversuch.**
