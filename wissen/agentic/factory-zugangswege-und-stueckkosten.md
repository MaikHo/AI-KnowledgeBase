---
title: "Software Factory: Zugangsrechte, Kapazität und Kosten je abgenommenem Ticket"
kind: guide
updated: 2026-12-12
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
