"""Synthetic normalized observations, not a wire parser or retry engine."""
import json
from pathlib import Path

def classify(c):
    failed = c['http'] != 200 or c['eventError'] or c['error'] is not None
    if failed and c['effectPossible']:
        return 'review-required'
    if c['provider'] == 'basalt' and failed:
        if c['http'] == 429 and c['error'] == 'rate_limit_exceeded':
            return 'queue-full'
        if c['error'] == 'queue_timeout' and (c['http'] == 503 or c['eventError']):
            return 'queue-timeout'
        if c['error'] == 'overloaded_error':
            return 'overload-unclassified'
    if failed:
        return 'failure-unclassified'
    return 'protocol-complete' if c['terminal'] else 'incomplete'

cases = json.loads((Path(__file__).parent / 'cases.json').read_text())
for case in cases:
    actual = classify(case)
    assert actual == case['expected'], case['id']
    print(f"{case['id']}: {actual}")
print(f'{len(cases)}/{len(cases)}')
