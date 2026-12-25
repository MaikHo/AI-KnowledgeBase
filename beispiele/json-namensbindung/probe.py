import json

def unique(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError("ambiguous JSON")
        result[key] = value
    return result

cases = [
    ("exact", r'{"Model":"wanted"}', True, True),
    ("camel", r'{"model":"wanted"}', True, False),
    ("alias-forward", r'{"Model":"other","model":"wanted"}', True, False),
    ("alias-reverse", r'{"model":"other","Model":"wanted"}', True, False),
    ("escaped-exact", r'{"Model":"other","M\u006fdel":"wanted"}', False, False),
    ("unknown", r'{"Model":"wanted","extra":1}', True, False),
]
for name, raw, expected_parse, expected_contract in cases:
    assert len(raw.encode("utf-8")) <= 1024
    try:
        value = json.loads(raw, object_pairs_hook=unique)
        parsed = True
        contract = type(value) is dict and set(value) == {"Model"} and type(value["Model"]) is str
    except ValueError:
        parsed = contract = False
    assert (parsed, contract) == (expected_parse, expected_contract), name
    print(f"{name}: parse={parsed}, exact contract={contract}")
print(f"{len(cases)}/{len(cases)} Sollfälle.")
