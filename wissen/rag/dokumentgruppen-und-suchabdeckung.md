---
title: "RAG: Dokumentgruppen, Teilergebnisse und belegbare Suchabdeckung"
kind: guide
updated: 2026-12-24
tags: [rag, hybrid-search, qdrant, elasticsearch, evaluation]
description: "Warum Top-k-Ausschnitte keine Top-k-Dokumente sind und ein erfolgreiches Such-HTTP-Ergebnis keine vollständige Suche belegt."
---

# RAG: Dokumentgruppen, Teilergebnisse und belegbare Suchabdeckung

Eine Suchanfrage kann zwölf passende Ausschnitte liefern, die alle aus demselben Dokument stammen. Die Benutzeroberfläche braucht möglicherweise aber vier unterschiedliche Dokumente mit jeweils zwei Fundstellen. Und selbst vier korrekt angezeigte Dokumente belegen nicht, dass alle vorgesehenen Suchquellen erreichbar waren.

Drei Dinge müssen deshalb getrennt abgenommen werden: **welche Kandidaten zulässig sind, wie diese zu Dokumenten gruppiert werden und welche Teile der Suche tatsächlich ausgeführt wurden**. Die Grundlagen zu Chunking, Revisionen und RRF stehen in [Chunking und Hybrid Search](chunking-und-hybrid-search.md).

## Dokumentgruppe statt Ausschnittlimit

Bei den sortierten Ausschnitten A1, A2, A3, B1, C1 ergibt Top 3 zunächst nur Dokument A. Gruppiert man hinreichend viele zulässige Kandidaten, können dagegen A, B und C erscheinen. Ein größeres Fenster ist deshalb eine bewusste Ressourcenentscheidung, keine Garantie für bessere Relevanz.

Eine dokumentbezogene Gruppierungs-ID sollte eindeutig, skalar und stabil sein, beispielsweise aus Workspace- und Dokumentidentität. Titel können mehrfach vorkommen; ein Array ist kein einzelner Dokumentschlüssel. Vor der Rangbildung sind die erwartete Revision, das Modellschema und der erlaubte Quellenumfang zu prüfen. Nach dem Abruf eines übergeordneten Dokumentes (Parent) muss die Anwendung dessen Identität, Revision und aktuelle Freigabe erneut prüfen. Ein gültiger Ausschnitt allein autorisiert nicht die Übertragung des gesamten Elterninhalts.

### Qdrant: Ausgabegrenze und Suchbudget

Die [Query Points Groups API](https://api.qdrant.tech/api-reference/search/query-points-groups) und die [Qdrant-Grouping-Dokumentation](https://qdrant.tech/documentation/search/search/) unterscheiden `limit` (Gruppen) und `group_size` (Treffer je Gruppe). Die gewünschte Gruppengröße ist keine Garantie, dass genügend Punkte vorhanden sind. Ein mehrwertiges Gruppierungsfeld kann denselben Punkt mehreren Gruppen zuordnen.

Die Implementierung am Commit [9195906](https://github.com/qdrant/qdrant/blob/9195906acdca6701c8cff9e348e3779ba7be4a9e/lib/shard/src/grouping/driver.rs#L7-L25) erlaubt standardmäßig jeweils bis zu fünf Suchanläufe zum Sammeln und Auffüllen. [Der Driver](https://github.com/qdrant/qdrant/blob/9195906acdca6701c8cff9e348e3779ba7be4a9e/lib/shard/src/grouping/driver.rs#L61-L86) multipliziert Gruppenanzahl und Gruppengröße für das Hauptkandidatenlimit; [die Gruppierung](https://github.com/qdrant/qdrant/blob/9195906acdca6701c8cff9e348e3779ba7be4a9e/lib/shard/src/grouping/mod.rs#L60-L88) passt außerdem die Kandidatenlimits verschachtelter Vorabfragen (`prefetch`) an. Vier Gruppen mit zwei Punkten bedeuten rechnerisch acht Hauptkandidaten pro Driver-Anfrage, ein Vorablimit von 20 würde in diesem Beispiel 40. Das sind weder zehn HTTP-Anfragen des Clients noch eine absolute Grenze für Rechenaufwand, Shards oder Latenz. Die [Abbruchkriterien des Drivers](https://github.com/qdrant/qdrant/blob/9195906acdca6701c8cff9e348e3779ba7be4a9e/lib/shard/src/grouping/driver.rs#L172-L211) können die Suche vorher beenden.

Beim optionalen [Lookup nach der Gruppierung](https://github.com/qdrant/qdrant/blob/9195906acdca6701c8cff9e348e3779ba7be4a9e/lib/collection/src/grouping/builder.rs#L101-L141) ruft der [geprüfte Lookup-Pfad](https://github.com/qdrant/qdrant/blob/9195906acdca6701c8cff9e348e3779ba7be4a9e/lib/collection/src/lookup/mod.rs#L46-L78) Records per ID und Nutzlast-/Vektorauswahl ab; der ursprüngliche Chunk-Filter wird dort nicht als Filter an den Lookup weitergegeben. Das belegt keine Umgehung einer Datenbankberechtigung. Es ist aber ein Grund, die fachlichen Berechtigungs- und Revisionsbedingungen des Elternrecords separat zu prüfen.

### Elasticsearch: Collapse und zusätzliche Abfragen

[Field collapsing](https://www.elastic.co/docs/reference/elasticsearch/rest-apis/collapse-search-results) gruppiert ausgewählte Suchtreffer anhand eines Feldes. Die Gesamttrefferzahl vor der Gruppierung ist nicht die Zahl eindeutiger Gruppen. Zusätzliche `inner_hits` können weitere Suchen pro Gruppe auslösen; die Parallelität lässt sich separat begrenzen. Auch Paging ist zu prüfen: `scroll` ist mit Collapse nicht kombinierbar; `search_after` verlangt unter anderem dieselbe Sortier- und Collapse-Spalte.

## Erfolgreiche HTTP-Antwort ist keine vollständige Suche

Die [Elasticsearch Search API](https://www.elastic.co/docs/api/elasticsearch/operation/operation-search) dokumentiert `allow_partial_search_results`, standardmäßig wahr. Der [Such-API-Leitfaden](https://www.elastic.co/docs/solutions/search/the-search-api) unterscheidet den Shard-Timeout vom umfassenden Zeitbudget der Anwendung. Selbst eine Antwort mit HTTP 200 und `_shards.failed: 0` kann `timed_out: true` enthalten.

Weitere ausdrücklich unterschiedliche Fälle:

- Ein gemeinsamer Point in Time bei [RRF](https://www.elastic.co/docs/reference/elasticsearch/rest-apis/reciprocal-rank-fusion) dient der konsistenten Sicht; er garantiert weder das Auffinden aller relevanten Chunk-Kandidaten noch die vollständige Ausführung aller Teilabfragen.
- Der [Text-Similarity-Reranker](https://www.elastic.co/docs/reference/elasticsearch/rest-apis/retrievers/text-similarity-reranker-retriever) kann mit `allow_rerank_failures` fehlgeschlagene Nachsortierung tolerieren. Die ursprüngliche Reihenfolge und der ausgewiesene Phasenfehler sind getrennt zu behandeln. Dies ist nicht der allgemeine RRF-Vertrag.
- Bei [Cross-Cluster Search](https://www.elastic.co/docs/explore-analyze/cross-cluster-search#optional-remote-clusters) können optionale, nicht erreichbare Cluster übersprungen werden; seit Version 8.15 ist `skip_unavailable` standardmäßig wahr. Das kann trotz HTTP 200 eine unvollständige Suchabdeckung bedeuten.

Ein Host sollte aus dem vereinbarten Suchplan, den erwarteten Quellen und den zurückgelesenen Statusmerkmalen einen eigenen Suchabdeckungsstatus bilden. Keine Treffer bei abgeschlossener Suche, teilweise Suche, Rückfall auf eine andere Rangliste und Zugriffsablehnung sind verschiedene Resultate. Eine leere Trefferliste aus einer nicht vollständig ausgeführten Suche ist kein Beleg dafür, dass in allen Quellen nichts vorhanden ist.

## Praxischeck: vier synthetische Gegenproben

Das folgende kleine Python-Programm modelliert **nur** einen Anwendungsvertrag. Es benutzt weder Qdrant noch Elasticsearch, keine SDKs und kein Modell. Das `hits`-Feld ist hier bewusst eine vereinfachte Liste und nicht die verschachtelte Elasticsearch-Antwort. In einem Produkt muss der Adapter die tatsächlich vereinbarte Antwortstruktur und die erwartete Abdeckung zuerst vollständig validieren. Die Funktion ist kein allgemeiner Vollständigkeitsvalidator für Elasticsearch.

```python
from dataclasses import dataclass
import unittest


@dataclass(frozen=True)
class Hit:
    workspace: str
    document: str
    revision: int
    model: str
    score: float


def eligible_groups(hits, allowed, model, limit):
    # This is an application-side model, not a database query.
    best = {}
    for hit in hits:
        key = (hit.workspace, hit.document)
        if allowed.get(key) != hit.revision or hit.model != model:
            continue
        if key not in best or hit.score > best[key].score:
            best[key] = hit
    return sorted(best.values(),
                  key=lambda h: (-h.score, h.workspace, h.document))[:limit]


def status(response, *, expect_remote=False):
    # Deliberately strict contract for this test fixture.
    if response.get("timed_out") is not False:
        return "unknown_or_partial"
    shards = response.get("_shards", {})
    if shards.get("failed") != 0:
        return "unknown_or_partial"
    clusters = response.get("_clusters")
    if expect_remote and clusters is None:
        return "unknown_or_partial"
    if clusters is not None:
        total = clusters.get("total")
        if (type(total) is not int or clusters.get("successful") != total
                or any(clusters.get(k, 0) != 0
                       for k in ("skipped", "running", "partial", "failed"))):
            return "unknown_or_partial"
    if response.get("phase_failures"):
        return "fallback_or_partial"
    return "no_hit" if response["hits"] == [] else "hits"


class ContractTests(unittest.TestCase):
    def setUp(self):
        self.allowed = {("w", "A"): 2, ("w", "B"): 1, ("w", "C"): 1}
        self.hits = [Hit("w", "A", 2, "m", .99),
                     Hit("w", "A", 2, "m", .98),
                     Hit("w", "A", 2, "m", .97),
                     Hit("w", "B", 1, "m", .90),
                     Hit("w", "C", 1, "m", .80)]

    def test_group_before_output_limit(self):
        self.assertEqual(len(eligible_groups(self.hits[:3], self.allowed, "m", 3)), 1)
        self.assertEqual([h.document for h in eligible_groups(
            self.hits, self.allowed, "m", 3)], ["A", "B", "C"])

    def test_invalid_candidates_do_not_win(self):
        invalid = [Hit("w", "A", 1, "m", 1.0),
                   Hit("w", "A", 2, "other", 1.0),
                   Hit("other", "A", 2, "m", 1.0)]
        self.assertEqual(eligible_groups(
            invalid + self.hits, self.allowed, "m", 3), [self.hits[0], *self.hits[3:]])

    def test_parent_needs_fresh_authorization(self):
        group = eligible_groups(self.hits, self.allowed, "m", 1)[0]
        self.assertEqual(group.revision, 2)
        current_parent_revision = {("w", "A"): 3}
        self.assertNotEqual(current_parent_revision.get(
            (group.workspace, group.document)), group.revision)
        self.assertEqual(eligible_groups([group], {}, "m", 1), [])

    def test_search_response_is_not_completion(self):
        complete = {"timed_out": False, "_shards": {"failed": 0}, "hits": []}
        self.assertEqual(status(complete), "no_hit")
        self.assertEqual(status({**complete, "hits": ["A"]}), "hits")
        self.assertEqual(status({**complete, "timed_out": True}), "unknown_or_partial")
        self.assertEqual(status({**complete, "_shards": {"failed": 1}}), "unknown_or_partial")
        self.assertEqual(status({**complete, "phase_failures": [{"phase": "rank-feature"}]}),
                         "fallback_or_partial")
        self.assertEqual(status({**complete, "_clusters": {"total": 2, "successful": 1, "skipped": 1}},
                                expect_remote=True), "unknown_or_partial")
        self.assertEqual(status(complete, expect_remote=True), "unknown_or_partial")


if __name__ == "__main__":
    unittest.main()
```

**Tatsächlich ausgeführt am 22.12.2026:** CPython 3.13.5, vier Tests in zwei Läufen erfolgreich. Der Test belegt den Unterschied zwischen einem Ausschnittlimit und gruppierten Ausgabedokumenten, die Ausfilterung nicht passender Revisionen, Modellprofile und Workspaces, die erneute Elternprüfung im Modell und unterschiedliche Statuswerte bei Teilergebnissen. Keine Datenbank-, SDK-, C#-, Netzwerk-, Modell- oder Lastmessung.

### Dieselbe Abnahme in C# planen

Der C#-Client sollte dieselben vier Fixtures mit xUnit prüfen: Filterung vor `GroupBy`, zusammengesetzter stabiler Schlüssel, eindeutige Reihenfolge und Elternprüfung gegen den aktuellen Freigabestand. Ein gemeinsames Testmanifest ermöglicht den Vergleich beider Clients, ohne dass die Semantik der Ergebniszustände von der jeweiligen SDK-Klasse abhängt. Bei einer komponenteninternen Vorschau muss ein statusbehaftetes Ergebnis den reinen `IReadOnlyList<Hit>`-Rückgabewert ersetzen oder zu diesem hinzukommen; eine Liste allein kann die Fehlerzustände nicht darstellen.

## Folgeprobe: Eine leere Seite ist nicht zwingend ein globaler Nichttreffer

**Quellenprüfung und eigener synthetischer Test am 24.12.2026.** Die vorherige Vier-Fälle-Probe modelliert eine vereinfachte Antwort. Für einen konkreten Adapter muss man zusätzlich die vereinbarte Request-Form und tatsächliche Antwortstruktur berücksichtigen. Dafür sind drei Grenzen besonders wichtig:

- In der [Search API von Elasticsearch 8.19](https://www.elastic.co/guide/en/elasticsearch/reference/8.19/search-search.html#search-api-response-body) zählt `_shards.total` auch nicht zugeteilte Shards. Wenn `successful + failed < total` gilt, fehlen Shards, obwohl `failed` null sein kann. `skipped` auf Shard-Ebene bezeichnet dagegen eine Vorprüfung, die dort keine passenden Dokumente erwartet; ein übersprungener **Cluster** ist davon zu unterscheiden. Siehe [Cross-Cluster Search](https://www.elastic.co/docs/explore-analyze/cross-cluster-search#optional-remote-clusters).
- Die [Search API (v9)](https://www.elastic.co/docs/api/elasticsearch/operation/operation-search) erlaubt standardmäßig Suchausdrücke ohne aufgelöste Indizes (`allow_no_indices: true`). Null Shards und leere Treffer können deshalb eine andere Bedeutung haben als ein geprüfter Nichttreffer in der vorgesehenen Quelle. `terminate_after` beendet die Sammlung pro Shard vorzeitig; `timed_out` und `terminated_early` separat betrachten.
- `hits.hits` ist die zurückgegebene Seite, nicht die Gesamtzahl passender Dokumente. Bei `size: 0` wird keine Trefferliste angefordert, bei `from > 0` kann eine spätere Seite leer sein. `track_total_hits: false` lässt `hits.total` weg; `relation: gte` ist nur eine Untergrenze. Das Anfrageziel, die Seitenparameter und die exakte Gesamtzahl gehören daher in den Auswertungsvertrag. Eine Zählung mit exakten null Treffern kann natürlich aussagekräftig sein, auch wenn keine Trefferliste angefordert wurde; der hier getestete Host unterscheidet absichtlich Zähl- und Retrieval-Abläufe.

**Ausgeführte Gegenprobe:** [Gemeinsames Testmanifest und zwei Implementierungen](../../beispiele/search-coverage-contract/README.md), Python 3.12.16 und .NET SDK 10.0.404 unter Linux. Alle 24 synthetischen Fälle je zweimal erfolgreich, die vier vollständigen Statusausgaben waren bytegleich. Die Beispiele prüfen reale JSON-Formen (Objekte, verschachtelte Trefferliste, numerische Statuszähler) ohne Elasticsearch-SDK oder laufenden Server.

| Synthetischer Fall | Status im Beispiel |
| --- | --- |
| Erwartete Shards erfolgreich, echte erste Seite, Gesamtzahl exakt 0 | `complete_no_hit` |
| `failed=0`, aber nicht alle erwarteten Shards erfolgreich; null Shards; unerwartet übersprungener Cluster | `partial_or_unknown` |
| `timed_out` oder `terminated_early` wahr | `partial_or_unknown` |
| `size=0` mit vier gezählten Treffern | `count_only` |
| Leere spätere Seite bei vier Treffern | `empty_page` |
| Leere Seite ohne exakte Gesamtzahl oder Relation `gte` | `no_exact_count` |
| Doppelt vorkommender Zähler, Bool statt Integer, fehlender Zähler, Trefferliste mit falschem Datentyp | `invalid` |

Python unterscheidet ausdrücklich `type(x) is int` von `bool` (sonst gilt beispielsweise `False == 0`). C# prüft `JsonValueKind.Number` und die ganzzahlige Grenze; `JsonDocumentOptions.AllowDuplicateProperties = false` verwirft doppelte Namen, Python benutzt `object_pairs_hook` dafür. Ein wiederholter JSON-Schlüssel wird nicht dadurch verlässlich, dass der Parser den letzten Wert zurückgibt.

Die Probe ist **kein allgemeiner Elasticsearch-Validator**. Erwarteter Scope, Shard- und Clusterzahlen sind vorher vom Testhost festgelegte Daten, kein Autorisierungsnachweis aus der Antwort. Auch eine vollständige Suche mit null Treffern im gewählten Scope belegt weder vollständigen Indexbestand noch semantischen Recall oder dass die zugrunde liegende Fachinformation nicht existiert. Produktion: tatsächliche Index-/Aliasauflösung, konkrete Revisions-/Grant-Prüfung, Ausfall- und Paging-Verhalten sowie SDK-Deserialisierung am eingesetzten Versionsstand separat abnehmen. Keine echten Server-, Netzwerk-, Modell- oder Lastmessungen.

## .NET-Praxis: Kandidatenlimit, FTS-Rückfall und Widerruf unterscheiden

**Quellenbefund (25.12.2026):** Im öffentlichen [MaiksB-Studio-Stand `baebc69b`](https://github.com/MaikHo/MaiksB-Studio/tree/baebc69b61b6976a89429034a1088950609ef5a3) sind drei Grenzen getrennt: Der [abgeleitete SQLite-Cache](https://github.com/MaikHo/MaiksB-Studio/blob/baebc69b61b6976a89429034a1088950609ef5a3/src/MaiksB.Studio.Infrastructure/Persistence/Roles/DerivedEmbeddingCacheStore.cs#L11-L16) speichert höchstens 128 Einträge; der [Cache-Ranker](https://github.com/MaikHo/MaiksB-Studio/blob/baebc69b61b6976a89429034a1088950609ef5a3/src/MaiksB.Studio.Core/Search/RankCachedSemanticDocuments.cs#L55-L89) akzeptiert höchstens 100 Quellen und insgesamt höchstens [100 Kandidaten](https://github.com/MaikHo/MaiksB-Studio/blob/baebc69b61b6976a89429034a1088950609ef5a3/src/MaiksB.Studio.Core/Search/RankTransientSemanticDocuments.cs#L53-L55). Die gewünschte Trefferzahl ist noch einmal ein eigenes Limit. Diese Zahlen sind Produktvorgaben, keine empfohlenen universellen Grenzwerte.

Die [Hybrid-Suche](https://github.com/MaikHo/MaiksB-Studio/blob/baebc69b61b6976a89429034a1088950609ef5a3/src/MaiksB.Studio.Core/Search/SearchCachedHybridDocuments.cs#L42-L92) führt zuerst FTS aus und prüft die aktuelle Scope-Bindung vor Suchbeginn und vor Rückgabe. Der semantische Beitrag wird nur aus einer akzeptierten Cache-Rangliste übernommen. Der Unterschied zwischen einer verfügbaren Volltextsuche und einem ungültigen Zugriff ist entscheidend:

| Synthetischer Prüffall | Beobachtetes Ergebnis am Produktstand |
| --- | --- |
| 101 zulässige Cache-Kandidaten für eine Anfrage | Ranking meldet InputLimitExceeded und liefert keine semantischen Treffer; der weiterhin autorisierte FTS-Treffer bleibt mit UsedSemanticCache=false erhalten. |
| Freigabe während des zweiten semantischen Quellscans entzogen | Hybrid-Suche liefert Unavailable, keine Treffer; selbst der vorher ermittelte FTS-Beitrag wird verworfen. |

Beide Fälle sind als [SQLite-/Stub-Integrationstests](https://github.com/MaikHo/MaiksB-Studio/blob/baebc69b61b6976a89429034a1088950609ef5a3/tests/MaiksB.Studio.Tests/WorkspaceEmbeddingCacheTests.cs#L317-L361) versioniert und Teil der [erfolgreichen CI am integrierten Commit](https://github.com/MaikHo/MaiksB-Studio/actions/runs/51761403064). Die Überlaufprobe verwendet synthetische feste Vektoren und löst keine Inferenz aus; die zweite Probe verwendet einen gezielten Widerruf im Scan. Es handelt sich nicht um eine Modell-, ANN-, Netzwerk- oder Lastmessung und nicht um eine Garantie atomarer Ausgabe bei konkurrierenden Änderungen.

**Übertragbarer Entwurf:** Cache-Aufnahmegrenze, Ranking-Kandidatenobergrenze, gewünschtes Top-k und aktuelle Berechtigung als separate Zustände modellieren. Bei einer Ressourcen- oder Verfügbarkeitsgrenze darf ein unabhängig erfolgreicher und weiterhin autorisierter Suchzweig erhalten bleiben. Bei einem erkannten Zugriffsverlust oder ungültigen Workspace dagegen keine alte Trefferliste als Ersatz ausliefern. Einen vollständigen Ranking-Status nur für die tatsächlich geprüfte Kandidatenmenge verwenden, nicht als Aussage über die gesamte Wissensbasis. Teste beide Fehlerarten separat, auch wenn sie in der Oberfläche zunächst ähnlich aussehen.

## Abnahmekriterien für die echte Suchpipeline

| Fall | Zu prüfen |
| --- | --- |
| Mehrere starke Ausschnitte aus demselben Dokument | Dokumentabdeckung und Fundstellen pro Dokument getrennt messen. |
| Falsche Revision oder falsches Modell am Spitzenrang | Kein Beitrag zu einer gültigen Gruppe. |
| Elternrecord fehlt, ist geändert oder widerrufen | Kein unberechtigter Text in Kontext oder Export. |
| Timeout, ausgefallener Shard oder übersprungener Cluster | Unvollständige Abdeckung kennzeichnen; keinen sicheren Nichttreffer behaupten. |
| Reranker fehlt oder scheitert | Rückfallstatus und verwendete Rangfolge sichtbar halten. |
| Kontrolllauf mit tatsächlich vollständiger, aber leerer Suche | Belegbaren Nichttreffer im vereinbarten Suchumfang anzeigen. |

Zusätzlich das echte Kandidatenfenster, die Anzahl der angefragten Gruppen, die gefüllten Gruppen, Laufzeit bis zur ersten sichtbaren Antwort und Gesamtlaufzeit getrennt erfassen. Den ausgewiesenen Suchabdeckungsstatus niemals mit fachlicher Richtigkeit der generierten Antwort gleichsetzen.

**Quellenstand:** Referenzdokumentation und Qdrant-Quellcode mit angegebenem Commit am 22.12.2026 geprüft. Die synthetische Gegenprobe ist ein Testvorschlag für eine eigene Host-Grenze; die Produktkonfiguration und die realen Datenbankeffekte müssen separat abgenommen werden.
