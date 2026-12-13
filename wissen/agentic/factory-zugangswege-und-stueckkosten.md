---
title: "Software Factory: Zugangsrechte, Kapazität und Kosten je abgenommenem Ticket"
kind: guide
updated: 2026-12-13
tags: [agentic, factory, automation, kosten]
description: "Warum ein Abo, ein API-Key und ein planbarer Betrieb drei verschiedene Dinge sind."
---

# Software Factory: Zugangsrechte, Kapazität und Kosten je abgenommenem Ticket

[Michael Zuber](https://de.linkedin.com/posts/michael-zuber-71363277_ki-softwarefactory-softwareentwicklung-activity-7537509085861023745-EM3G) warnt davor, einen Betrieb ohne laufende menschliche Bedienung auf persönliche Abos zu stützen. Die Warnung ist als Architekturfrage nützlich. Dass ein Angebot monatlich abgerechnet wird, sagt aber nicht, ob es einen autorisierten Zugang für Hintergrundaufträge gibt. Ein API-Key wiederum verspricht weder genügend Kapazität noch eine bestimmte Qualität.

## Drei getrennte Prüfungen vor dem Betrieb

| Frage | Was festhalten? |
| --- | --- |
| **Ist dieser Zugang für den Ablauf vorgesehen?** | Dokumentiertes Produkt, Edition und Authentifizierung; konkrete Freigabe für Hintergrundlauf oder Drittintegration. Einen nutzergebundenen Zugang nicht ohne Beleg als Maschinenzugang einplanen. |
| **Schafft er die Aufträge im vorgesehenen Fenster?** | Warteschlangen, Zeitlimits, Ausfälle und belegte Rate bei realistischem Auftragsmix. Bei voller Kapazität kontrolliert verschieben oder ablehnen. Kein Modellwechsel mit neuen Datenflüssen oder Kosten ohne Freigabe. |
| **Was kostet ein brauchbares Ergebnis?** | Kosten für Modellaufrufe und Fehlversuche, Runner, Review und fixe Betriebskosten erfassen. Durch die Anzahl fachlich abgenommener Aufträge teilen, nicht durch die Anzahl gestarteter Läufe. |

**Beispiele, geprüft am 12.12.2026:** Die [Anthropic-Dokumentation zum Claude Agent SDK](https://code.claude.com/docs/en/agent-sdk/overview#get-started) verweist Drittprodukte auf die dokumentierten API-Key-Verfahren. Login und Ratenlimits von claude.ai dürfen diese ohne vorherige Zustimmung nicht anbieten. Das ist enger als ein Verbot aller Automation in allen Claude-Produkten. Die [Codex-Dokumentation zur Authentifizierung](https://learn.chatgpt.com/docs/auth) empfiehlt API-Keys für programmatische CLI-Läufe und nennt für vertrauenswürdige nichtinteraktive lokale Enterprise-Workflows explizit administrative Codex-Zugangstokens. Daraus folgt keine entsprechende Freigabe für ein beliebiges persönliches Abo. Auf konkrete Vertragsfassung, Edition und Umgebung kommt es an; keine Rechtsprüfung und kein Tarifwechsel.

**Rechenbeispiel, keine Messung:** Zehn Aufträge verursachen insgesamt 14 € Modellausgaben einschließlich Fehlversuchen, 6 € zugeordneten Runner-/Grundkosten und 20 € Review-Aufwand. Wenn acht abgenommen sind, ergeben sich `40 € / 8 = 5 €` pro abgenommenem Ticket. Nur die API-Rechnung ergäbe in derselben Rechnung `14 € / 8 = 1,75 €`. Eine Flatrate lässt sich grundsätzlich umlegen; sie macht Grenzkosten und verfügbare Kapazität aber nicht automatisch sichtbar. Bei lokaler Inferenz statt einer API-Rechnung GPU-Zeit, Energie und Betrieb ausweisen. Bei null abgenommenen Aufträgen keinen Stückpreis ausgeben, sondern Kosten und null Ergebnisse separat melden.

**Plan B im Ablauf, nicht nur in der Konfiguration:** Ein Gateway erleichtert den Austausch eines Adapters. Es belegt nicht, dass Modell B dasselbe Ergebnis liefert. Dieselben repräsentativen Aufgaben, Tool-Verträge, Datenfreigaben, Kapazitätsgrenzen und Akzeptanzkriterien erneut prüfen. Ein Auftrag kann außerdem auf Fachklärung oder Release-Freigabe warten, ohne einen Runner zu blockieren. Automatischer Start und menschliche Verantwortung widersprechen sich nicht.

Siehe [FLK-Fallstudie](claude-software-factory-flk.md) und [Kontext- und Run-Budgets](kontext-und-run-budgets.md). Kein eigener Tarif-, Last- oder Modelltest.

### Fehlende Nutzungsdaten sind keine kostenlosen Versuche

**Quellenstand 12.12.2026.** In den als „Development“ gekennzeichneten [OpenTelemetry-GenAI-Konventionen am geprüften Commit](https://github.com/open-telemetry/semantic-conventions-genai/blob/203e363943bd35b0f1d32cc9ba8bc17bb64b181d/docs/gen-ai/gen-ai-token-metrics.md#L1254-L1261) gibt es eine Metrik für Ausgabetokens je Inferenzoperation. Die Beschreibung sieht dort 0 vor, wenn keine Antwort oder kein Usage-Feld zurückkommt. Daraus kann eine Projektabrechnung nicht ableiten, dass keine Tokens verarbeitet oder berechnet wurden. Auch zwei abgerechnete Modellversuche können zum selben fachlichen Auftrag gehören.

Für Stückkosten daher je Versuch Nutzungsdaten und Herkunft erfassen: vom Anbieter gemeldet, geschätzt, unbekannt oder nachträglich abgerechnet. Der Auftragsstatus wird getrennt davon am Ergebnis geprüft. **Beispiel:** Der erste Versuch bricht ohne Usage-Antwort ab, der zweite liefert einen abgenommenen Bericht. Das sind zwei Versuche, ein abgenommener Auftrag und ein offener Kostenbeleg. Einen vorläufigen Stückpreis als solchen ausweisen; eine beobachtete 0 nicht ungeprüft als Abrechnungswert übernehmen. Kein Telemetrie- oder Abrechnungstest.

Für die praktische Zuordnung von Modellaufrufen und Subagenten siehe [Tokenverbrauch pro Projekt](claude-codex-tokenverbrauch-pro-projekt.md).

### Wer trägt den gemeinsam genutzten GPU-Server?

[Patrik Landolts Praxisbeitrag](https://lnkd.in/p/ezrJR5Ky) ist eine Checkliste, kein Kostenbeleg. Die [FinOps Foundation, Total Cost of AI](https://www.finops.org/wg/total-cost-of-ai-tca/) (Stand 18.11.2026; geprüft 13.12.2026) trennt gemeinsame Bereitstellungskosten, projektspezifische Aufwände und Leerkapazität. Für einen lokalen Agenten ist eine fehlende API-Rechnung kein Nachweis für null Betriebskosten. Umgekehrt ist eine interne Umlage keine neue Rechnung. Eine Entscheidung über eine zusätzliche Anwendung braucht **beide** Sichten: die zugeordneten Vollkosten zum Vergleich und die tatsächlich zusätzlich veranlassten Kosten gegenüber dem Weiterbetrieb.

**Synthetische Kontrollrechnung:** Ein gemeinsamer Kostenblock von 120 RE wird im Beispiel auf 60 Kapazitätsstunden verteilt: 30 für Agentenarbeit, 20 für andere Anwendungen, 10 ungenutzt. Bei 2 RE je Stunde sind das 60, 40 und 20 RE; zusammen weiterhin 120 RE. Die 20 RE ungenutzter Kapazität bleiben zunächst separat sichtbar, statt zugleich im Agentensatz und als Leerlauf zu erscheinen. Entstehen durch den Agenten 12 RE zusätzlicher Betriebsaufwand, ist dieser zusätzliche Posten getrennt von der 60-RE-Umlage auszuweisen. Das ist eine mögliche Zuordnungsregel, kein Marktpreis und keine Messung. Verdrängt der Agent bestehende Arbeit, zusätzlich Wartezeit und verdrängte Kapazität ausweisen, nicht ohne Beleg in eine Euro-Einsparung umdeuten.
