"""Validate stored probe evidence; no model/network call."""
import json
from pathlib import Path
import sys

def unique_pairs(pairs):
    result = {}
    for key, value in pairs:
        assert key not in result, 'duplicate key in stored response'
        result[key] = value
    return result


path = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).with_name('report-2026-12-26.json')
r = json.loads(path.read_text(encoding='utf-8'))
assert r['warmup']['quality_pass']
assert len(r['runs']) == 8
assert {(t['rep'], t['topology'], t['mode']) for t in r['runs']} == {
    (rep, topology, mode) for rep in range(2) for topology in ('independent', 'dependent')
    for mode in ('serial', 'parallel2')
}
for t in r['runs']:
    assert t['requests'] == 3 and t['retries'] == 0
    assert t['work_quality_pass'] and t['short_chat_pass']
    a, b, short = t['calls']
    assert [c['name'] for c in t['calls']] == ['A', 'B', 'short_chat']
    for c in t['calls']:
        assert c['error'] is None and c['quality_pass'] and c['finish_reason'] == 'stop'
        assert json.loads(c['raw_text'], object_pairs_hook=unique_pairs) == c['answer'] == {'answer': c['expected']}
        assert c['request_started_ms'] <= c['first_visible_content_ms'] <= c['response_finished_ms']
    if t['topology'] == 'dependent' or t['mode'] == 'serial':
        assert b['request_started_ms'] >= a['response_finished_ms']
    else:
        assert b['request_started_ms'] < a['response_finished_ms']
        assert a['request_started_ms'] < b['response_finished_ms']
    assert t['time_to_quality_ms'] == max(a['response_finished_ms'], b['response_finished_ms'])
    assert t['total_wall_ms'] == max(c['response_finished_ms'] for c in t['calls'])
    assert t['aggregate_reported_tokens_including_short_chat'] == {
        k: sum(c['provider_metrics'][k] for c in t['calls']) for k in ('prompt_eval_count', 'eval_count')
    }
    assert abs(t['short_chat_ttft_ms'] - (short['first_visible_content_ms'] - short['request_started_ms'])) < 0.002
    print(t['rep'] + 1, t['topology'], t['mode'],
          f"{t['time_to_quality_ms']/1000:.3f}s", f"{t['short_chat_ttft_ms']/1000:.3f}s",
          t['aggregate_reported_tokens_including_short_chat'])
print('8/8 Versuche, 24/24 gemessene Antworten, 1 Warm-up; gespeicherte Messdaten konsistent.')
