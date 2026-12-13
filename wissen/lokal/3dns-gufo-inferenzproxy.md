---
title: "3DNS LLM: Inferenz, Dashboard und Tool-Aufrufe sauber trennen"
kind: guide
updated: 2026-12-13
tags: [lokal, inference, monitoring, tool-calling, proxy]
---

# 3DNS LLM: Inferenz, Dashboard und Tool-Aufrufe sauber trennen

**Kurzurteil:** Interessant ist nicht das Nachbauen der konkreten Installation, sondern eine überprüfbare Aufteilung: Die Modelllaufzeit erzeugt Antworten, der Proxy regelt den Zugriff und die Tool-Schleife, der Sammler versorgt das Dashboard. Für eine eigene lokale Plattform lässt sich diese Trennung auch mit einer anderen Modelllaufzeit umsetzen.

**Geprüft am 13.12.2026:** Öffentlicher [Quellstand `ca27da2a`](https://git.3dns.eu/3DNS/LLM/src/commit/ca27da2a08de0f337b44d27c33f923e5535bc0fd/README.md), kein eigener Betrieb, kein Aufruf der produktiven Inferenz. Die Angaben zu AMD Strix Halo und Qwen4 35B-A3B sind die konkrete Betreiberkonfiguration, keine Hardwareempfehlung oder vergleichbare Durchsatzmessung.

## Was der Quellstand zeigt

| Baustein | Belegter Befund | Was wir daraus ableiten können |
| --- | --- | --- |
| Metriken und Anfragepfad | Ein Python-Programm wird als [Sammler](https://git.3dns.eu/3DNS/LLM/src/commit/ca27da2a08de0f337b44d27c33f923e5535bc0fd/dienst/gufo-dash.service) und als [Proxy](https://git.3dns.eu/3DNS/LLM/src/commit/ca27da2a08de0f337b44d27c33f923e5535bc0fd/dienst/gufo-proxy.service) mit getrennten systemd-Units gestartet. Der [Deploy-Ablauf](https://git.3dns.eu/3DNS/LLM/src/commit/ca27da2a08de0f337b44d27c33f923e5535bc0fd/deploy.sh#L45-L56) kann den Sammler allein aktualisieren; für den Proxy ist ein eigener Pfad mit Warteprüfung dokumentiert. | Dashboard oder Sammler sollen kein Bestandteil einer laufenden Anfrage sein. Ein Proxy-Neustart ist laut Betreiber **nicht** transparent; die Warteprüfung ist keine belegte Garantie gegen Abbrüche. |
| Zuständigkeit für Tools | Die [Werkzeugschleife](https://git.3dns.eu/3DNS/LLM/src/commit/ca27da2a08de0f337b44d27c33f923e5535bc0fd/dienst/gufo-dash#L6211-L6305) unterscheidet Proxy-eigene von Client-eigenen Tools. Letztere gehen an den Client zurück. Für eine Folgeanfrage wird ein Zwischenstand abgelegt; das README beschreibt eine Stunde, nicht dauerhaften Run-State. Der [Testquellcode](https://git.3dns.eu/3DNS/LLM/src/commit/ca27da2a08de0f337b44d27c33f923e5535bc0fd/dienst/test_werkzeuge.py#L64-L94) enthält Fälle für gemischte Aufrufe, Namensgleichheit, Stream-Abschluss und begrenzte Runden. | Tool-Ausführung und Wiederanlauf sind verschiedene Verträge. Im eigenen Host muss für jeden Aufruf klar sein, **wer** ihn ausführen darf, welchen Zustand der Host sichert und wie ein Fehler sichtbar endet. Die Repo-Tests wurden hier nicht ausgeführt. |
| Sicht auf Betriebsdaten | Das [README](https://git.3dns.eu/3DNS/LLM/src/commit/ca27da2a08de0f337b44d27c33f923e5535bc0fd/README.md#aufbau) dokumentiert einen vollständigen und einen reduzierten Metrikpfad. | Eine solche Trennung lässt sich als Abnahmekriterium übernehmen. Die tatsächliche Zugriffstrennung der veröffentlichten Installation wurde nicht geprüft; keine Sicherheitsfreigabe daraus ableiten. |

## Kleinster sinnvoller Prüfaufbau

Zwei künstliche Tool-Namen reichen: eines gehört dem Host, das andere dem Client. Die Antworten kommen aus einem lokalen Modell-Stub. Beim gemischten Aufruf muss der Host nur sein Tool ausführen; der Client bekommt ausschließlich seinen Aufruf zurück. Beim Fortsetzen darf das bereits ausgeführte Tool nicht ein zweites Mal laufen. Ohne gültigen Zwischenstand darf die App keinen Erfolg melden. Dieselben erwarteten Ereignisse gelten für Python und C#; erst danach einen echten Modellserver anschließen.

**Was sollte man sich merken?** Ein Dashboard ist keine Job-Historie, ein Proxy-Zwischenstand kein dauerhafter Agentenstatus und ein zweiter Prozess keine Zusage über freie GPU-Kapazität. Übernehmen würde ich die Zuständigkeitsgrenzen und die Testfälle, nicht das Betriebsskript. Im geprüften Dateibaum war keine Lizenzdatei für das Gesamtprojekt erkennbar. Daher hier nur verlinkt und eigenständig beschrieben; kein Code und keine Assets übernommen.

Weiterlesen: [Lokale API-Verträge](openai-python-lokale-api-vertraege.md) · [Tool Calling mit kleinen Modellen](../agentic/tool-calling-kleine-modelle.md) · [Geteilte GPU und Inferenzmetriken](../dotnet/lokale-inferenz-prefill-und-kv-cache.md).
