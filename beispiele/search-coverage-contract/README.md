# Strikter Suchabdeckungsvertrag (synthetische Gegenprobe)

Diese kleine Probe verwendet dieselben 24 künstlichen Antwort- und Auftragsfälle in Python und C#.
Sie startet weder Elasticsearch noch ein Modell. Die Antwortfelder orientieren sich an der synchronen
[Elasticsearch 8.19 Search API](https://www.elastic.co/guide/en/elasticsearch/reference/8.19/search-search.html)
und der [aktuellen Search API](https://www.elastic.co/docs/api/elasticsearch/operation/operation-search).
Der Host-Plan (erwartete Shards/Cluster, bereits verifizierter Scope, Seitenoffset und Anzahl) ist in der
Fixture vorgegeben, stammt **nicht** aus der Suchantwort und ist keine Implementierung der Autorisierung.

## Ausführung

Im Verzeichnis dieses Beispiels:

```sh
python3 probe.py
dotnet run --project Probe.csproj -- cases.json
```

Benötigt Python 3 und .NET 10; keine zusätzlichen Bibliotheken. Beide Programme prüfen für jeden
Fall den erwarteten Status. In einem Produkt müssen Suchplan, Zugriff, Identität, Dokumentrevision,
Index-Aktualität und Top-k/Recall zusätzlich geprüft werden.

| Status | Bedeutung in dieser bewusst engen Probe |
| --- | --- |
| complete_no_hit | Erste Seite, positive Größe, verifizierter Umfang, alle erwarteten Shards/Cluster erfolgreich, exakte Gesamtzahl 0. |
| hits | Nichtleere Ergebnisliste innerhalb des kontrollierten Antwortformats; kein Wahrheits- oder Recall-Nachweis. |
| empty_page | Leere spätere Seite; kein globaler Nichttreffer. |
| count_only | Keine Trefferliste angefordert; die Zählung separat auswerten. |
| no_exact_count | Keine exakte Gesamtzahl in der leeren ersten Seite; dieser Host fordert sie für einen globalen Nichttreffer. |
| partial_or_unknown | Unvollständige Abdeckung, vorzeitiger Abbruch oder ungeprüfter Scope; kein globaler Nichttreffer. |
| invalid | Antwortform passt nicht zum vereinbarten Vertrag. |

Die Probe prüft nur diese kontrollierten JSON-Daten; sie ist kein vollständiger Elasticsearch-Schema-
oder SDK-Validator, kein Schutz gegen unzuverlässige Server und keine Netzwerk-, Last- oder Modellprobe.
