---
title: "Externe Sandboxes für Coding-Agenten: Was ist pro Werkzeug isoliert?"
kind: guide
updated: 2026-12-12
tags: [agentic, security, sandbox, opencode, codex]
---

# Externe Sandboxes für Coding-Agenten: Was ist pro Werkzeug isoliert?

Eine Shell in einer VM bedeutet noch nicht, dass der Agent keine Dateien auf dem Host lesen kann. Entscheidend ist, **wo jedes einzelne Werkzeug läuft**, welche Daten es sieht und wer Schreibzugriffe nach außen freigibt. „Extern“ bedeutet im Beispiel von Prime Radiant vom Agentenprozess getrennt, nicht zwangsläufig auf einem zweiten Rechner.

## Was die Adapter tatsächlich abdecken

| Agent | Im Gast laut Dokumentation | Auf dem Host oder nicht belegt | Was passiert, wenn der Gast nicht erreichbar ist? |
| --- | --- | --- | --- |
| Pi | Shell, Lesen, Schreiben, Bearbeiten, Suchen und Auflisten über die Erweiterung; auch die beiden interaktiven Shell-Kürzel werden umgeleitet. | Der Pi-Prozess bleibt auf dem Host. Andere Erweiterungen, Modellzugriffe oder zusätzlich installierte Werkzeuge sind nicht von diesem Nachweis erfasst. | Im dokumentierten Startprofil sind die eingebauten Werkzeuge abgeschaltet. Die ersetzten Werkzeuge melden einen Verbindungsfehler statt auf die lokale Ausführung zurückzufallen. |
| Claude Code | Der gezeigte Adapter leitet nur Befehle des Bash-Tools weiter. | Native Read- und Edit-Tools bleiben ausdrücklich auf dem Host. Für weitere Werkzeuge, Hooks oder MCP behauptet der Bericht keine Umleitung. | Der gelesene Client beendet den Bash-Aufruf bei einem Transportfehler als Fehler; er startet keinen lokalen Ersatz für den übergebenen Befehl. Die nicht umgeleiteten Werkzeuge bleiben davon unberührt. |
| Codex | Der External Executor übernimmt Prozesse und Dateisystemoperationen, einschließlich nativem `apply_patch`. | Authentifizierung, Modellanfragen und Host-Erweiterungen werden nicht in den Gast verlagert. PTY und Shell-Snapshot des Executors sind in dieser Integration nicht abgedeckt. | In der gezeigten CLI-Version bleibt bei explizit abgeschalteter lokaler Umgebung nur der externe Executor. Das ist eine Eigenschaft dieses Profils, keine Garantie für beliebige Starts, Versionen oder alternative Werkzeuge. |
| OpenCode | Für Prime Radiants Adapter wurde keine OpenCode-Anbindung belegt. | OpenCode-Berechtigungen steuern, ob ein Werkzeug aufgerufen werden darf. Sie belegen für sich keine OS-Isolation. | In diesem Muster offen. Docker dokumentiert separat, OpenCode **als Prozess innerhalb** seiner Sandbox auszuführen; das ist keine Anbindung an Prime Radiants Executor. |

Quellen: [Projektbericht](https://blog.primeradiant.com/external-sandboxes-for-coding-agents/), [Claude-Client im Quellcode](https://github.com/prime-radiant-inc/external-sandbox/blob/0681c98a08b2bbdbd9f59fa5bef21c38caccbccf/claude-code/external_sandbox_exec.py), [Codex-Adapter und Grenzen](https://github.com/prime-radiant-inc/external-sandbox/blob/0681c98a08b2bbdbd9f59fa5bef21c38caccbccf/codex/README.md), [OpenCode Permissions](https://opencode.ai/docs/permissions/), [OpenCode in Docker Sandboxes](https://docs.docker.com/ai/sandboxes/agents/opencode/).

## Drei Backends, unterschiedliche Nachweise

Die Prototypen teilen sich eine API. Der [Projektbericht](https://blog.primeradiant.com/external-sandboxes-for-coding-agents/) und die [versionierten Konformitätsberichte](https://github.com/prime-radiant-inc/external-sandbox/blob/0681c98a08b2bbdbd9f59fa5bef21c38caccbccf/verification/README.md) beschreiben unterschiedliche historische Stände:

| Backend | Technische Basis | Veröffentlichtes Ergebnis der Projektautoren |
| --- | --- | --- |
| v86 | x86-Emulation in WebAssembly unter Node.js; Alpine-Gast. | 115 von 116 Prüfungen auf dem dokumentierten Stand bestanden; eine Browser-Autorisierungsprüfung schlug fehl. |
| Apple Container | Python-Adapter vor Apples Linux-Containern; dokumentiertes Setup auf Apple Silicon. | 116 von 116 Prüfungen im dokumentierten Lauf bestanden. |
| Quicksand | Python-Adapter vor Microsoft Quicksand mit QEMU; dokumentierte Läufe auf Apple Silicon. | Je 116 von 116 Prüfungen mit Alpine und Ubuntu auf dem dokumentierten Stand bestanden. |

Die Konformitätstests verwenden echte Gäste, aber kein Coding-Modell. Davon getrennt dokumentiert das Projekt Tests mit der echten Codex CLI 0.164.0 und simulierten Modellantworten. Das prüft bestimmte Schnittstellen; es ist weder ein Sicherheitsaudit noch ein Beleg für andere CLI-Versionen, beliebige Tool-Kombinationen oder Produktionsreife. [Simon Willisons Beitrag](https://simonwillison.net/2026/Nov/17/external-sandboxes-for-coding-agents/) stammt von einem Mitwirkenden, nicht von einer unabhängigen Prüfinstanz.

## Rootless Docker ist etwas anderes als Docker Sandboxes

Ein gewöhnlicher Linux-Container teilt den Kernel des Linux-Hosts. [Rootless Docker](https://docs.docker.com/engine/security/rootless/) führt Daemon und Container in einem User Namespace ohne Root-Rechte aus; es ergänzt keinen Gastkernel und nimmt dem Container keine ausdrücklich gewährten Dateirechte. [Bind-Mounts](https://docs.docker.com/engine/storage/bind-mounts/) sind standardmäßig schreibbar. Auch eine gemeinsame Docker-Desktop-VM ist nicht dasselbe wie eine eigene VM je Sandbox.

[Docker Sandboxes](https://docs.docker.com/ai/sandboxes/security/isolation/) beschreibt für lokale Sandboxes eine MicroVM je Sandbox mit eigenem Linux-Kernel und privatem Docker-Daemon. Ein direkt eingebundener Workspace bleibt beschreibbar. Im Clone-Modus arbeitet der Agent an einer privaten Kopie; ohne Mount erhält er keinen Host-Workspace. Die [Standardregeln](https://docs.docker.com/ai/sandboxes/security/defaults/) für Netz, Skills und Zugangsdaten sind getrennt zu prüfen. Dokumentiert ist außerdem, dass über den Gateway registrierte lokale stdio-MCP-Server auf dem Host laufen können. Die VM-Grenze erfasst diese Server nicht. Das ist ein Architekturvergleich, keine Werkzeugempfehlung oder Aussage über Lizenz und Edition.

**Signierberechtigung kann die Grenze überschreiten.** Für lokale Sandboxes dokumentiert Docker zusätzlich, dass bei gesetztem `SSH_AUTH_SOCK` der Socket des Host-SSH-Agents durchgereicht wird. Private Schlüssel bleiben auf dem Host; Prozesse im Gast können aber Signieranfragen an den Agenten richten. „Der Gast sieht keinen Schlüssel“ und „der Gast kann keine mit diesem Schlüssel autorisierte Aktion anfragen“ sind daher verschiedene Aussagen. Für einen reinen Lese- oder Review-Worker keinen persönlichen SSH-Agenten bereitstellen. Bei einem notwendigen Git-Zugriff zuerst die konkret eingeräumten Rechte und später die Zielwirkung prüfen. [Docker: Security model / MicroVM isolation](https://docs.docker.com/ai/sandboxes/security/#microvm-isolation), nachgelesen am 12.12.2026; keine eigene Runtime-Prüfung.

## Was ein Agent Host verbindlich entscheiden sollte

1. **Werkzeug für Werkzeug erfassen.** Shell, Datei-Tools, MCP, Browser, Hooks und Modellzugriff getrennt betrachten. Pro erlaubtem Werkzeug den Ausführungsort, die lesbaren Daten, Schreibrechte und externe Aktionen festlegen. Fehlt diese Zuordnung, das Werkzeug nicht anbieten.
2. **Bei Ausfall nicht still lokal ausführen.** Schreibende Arbeit pausieren, Fehler protokollieren und den letzten belegten Zustand behalten. Bei unterbrochenen Aktionen erst klären, ob sie bereits Wirkung hatten, bevor sie erneut gestartet werden.
3. **Kleine Arbeitskopie und explizite Mounts.** Nur benötigte Dateien bereitstellen, Referenzen schreibgeschützt, Arbeitskopie getrennt. Keine pauschalen Freigaben für Home-Verzeichnisse, Host-Sockets oder andere Projekte.
4. **Netz standardmäßig sperren.** Nur benötigte Ziele und Vorgänge zulassen. Ein Hostname und die HTTP-Methode allein sind keine fachliche Autorisierung; bei Bedarf Pfad, Operation und Eingabe begrenzen. Auch ein erlaubtes Ziel darf nicht beliebige Daten erhalten.
5. **Geschäftliche Schlüssel außerhalb von Agent und Gast halten.** Wenn ein Proxy eine Anfrage mit einem Schlüssel versieht, bleibt der Schlüssel verborgen, aber die erlaubte Aktion wird trotzdem mit seinen Rechten ausgeführt. Deshalb kleine Berechtigungen, kurze Gültigkeit und nachvollziehbare Protokolle; Modellanmeldung und Host-Zugangsdaten separat inventarisieren.
6. **Änderung und Freigabe trennen.** Der Gast erzeugt einen Diff oder ein Artefakt. Eine getrennte, berechtigte Instanz prüft und veröffentlicht es. Laufzeit-, CPU-, RAM- und Tool-Grenzen ergänzen die Sicherheitsgrenze, ersetzen sie aber nicht.

Weiterlesen: [Kontext- und Run-Budgets](kontext-und-run-budgets.md), [Wiederaufnahme und Checkpoints](workflow-checkpoints.md) und [Sandbox-Grundlagen im technischen Handbuch](https://github.com/MaikHo/Agentic-AI-Engineering-Technisches-Handbuch/blob/a0a06a943b6ab518344daf072d3dc32fd3bc8b52/10_Sicherheit_und_Governance/01_Sandbox.md).

**Prüfumfang:** Öffentliche Primärquellen und Adapter-Quellcode abgeglichen. Keiner der Prototypen wurde installiert oder gestartet; keine eigenen Laufzeit- oder Sicherheitstests.

## Modellverweigerung ist keine Zugriffskontrolle

**Quellenprüfung am 12.12.2026.** Der [Bericht des UK AI Security Institute vom 08.12.2026](https://www.aisi.gov.uk/blog/kimi-k3-1-pro-performs-comparably-to-claude-mythos-5-on-our-new-cyber-ranges) nennt rund 42 US-Dollar durchschnittliche Modell-API-Kosten für vier **erfolgreiche** Läufe in simulierten Umgebungen. Die Zahl erfasst weder Fehlversuche noch die Kosten eines Vorfalls in einem realen Unternehmensnetz. Die Ergebnisse sind auf die berichteten Szenarien und Konfigurationen begrenzt.

**Ableitung für den Betrieb:** Auch bei einem lokal gehosteten Modell muss außerhalb des Modells entschieden und erzwungen werden, welche Dateien, Dienste und Verbindungen ein Werkzeug erreichen darf. Unabhängig vom Modell prüfen: minimale Dienstrechte, begrenzte Ausführungsumgebung, freigegebene Netzwerkziele und Protokollierung. Eine sinnvolle Abnahme prüft mit synthetischen Testressourcen, dass fehlende Berechtigungen den Zugriff auch dann verhindern, wenn der Agent ihn anfordert. Quellenbefund, keine eigene Sicherheits- oder Laufzeitprüfung. Siehe [#93](https://github.com/MaikHo/AI-KnowledgeBase/issues/93).

## Honeytokens sind eine zusätzliche Erkennungsschicht

[Anthropic](https://www.anthropic.com/research/honeytokens) analysierte nachträglich 1.753 aufgezeichnete Sitzungen mit absichtlich schwacher Isolation. In 1.294 Sitzungen kam es laut Bericht zum Ausbruch; in 1.209 davon hätte der Marker einen nachfolgenden Modellaufruf gestoppt (rund 93 % **der Ausbrüche**, nicht aller Sitzungen). Der unerlaubte Zugriff war dann bereits passiert. In 11 der hypothetisch gestoppten Fälle hatte das Modell das Geheimnis laut Autorenauswertung zuvor schon gesehen. Das war keine gemessene Garantie im laufenden Betrieb.

Für einen Agent Host bleibt die Reihenfolge: Zugriff auf vertrauliche Ressourcen zuerst technisch beschränken, darüber hinaus Erkennung und Abbruch nutzen, und Ereignisse ohne echte Geheimnisse protokollieren. Eine Warnung nach dem Lesen ersetzt weder minimale Rechte noch Isolation. Kein eigener Sicherheitsversuch.
