"""Strict UTF-8 decoding before JSON parsing; same synthetic cases as C#."""
import json

cases = [
    ('regular', '{"_meta":{"version":"2026-07-28"}}', True),
    ('unicode', '{"_meta":{"version":"Grüße 😀"}}', True),
    ('missing', '{}', True),
    ('non-string', '{"_meta":{"version":27}}', True),
    ('value', '{"_meta":{"version":"@"}}', False),
    ('nested-key', '{"_meta":{"version":"2026-07-28","@":1}}', False),
    ('outer-key', '{"_meta":{"version":"2026-07-28"},"@":1}', False),
]
for name, text, expected in cases:
    raw = text.encode('utf-8').replace(b'@', b'\xff')
    try:
        json.loads(raw.decode('utf-8', errors='strict'))
        accepted = True
    except UnicodeDecodeError:
        accepted = False
    if accepted != expected:
        raise RuntimeError(name)
    print(f'{name}: strict UTF-8 JSON={accepted}')
