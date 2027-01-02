"""Independent, strict finite-value policy; not an emulation of ML.NET."""
import math

profiles = {
    "mixed": [0.0, 6.0, math.nan, math.inf, -math.inf],
    "nonfinite-only": [math.nan, math.inf, -math.inf],
    "real-zero": [0.0, 0.0],
    "heldout-extreme": [2.0, 6.0],
}
expected = {"mixed": 3.0, "nonfinite-only": None, "real-zero": 0.0, "heldout-extreme": 4.0}
incoming = [math.nan, math.inf, -math.inf, 0.0, 100.0]
for name, train in profiles.items():
    finite = [x for x in train if math.isfinite(x)]
    mean = math.fsum(finite) / len(finite) if finite else None
    assert mean == expected[name]
    if mean is None:
        print(f"{name}: reject-fit; finite={len(finite)}")
        continue
    # Deliberate host policy: NaN may be imputed; infinity is not an allowed input.
    accepted = [math.isnan(x) or math.isfinite(x) for x in incoming]
    assert accepted == [True, False, False, True, True]
    output = [mean if math.isnan(x) else x for x, ok in zip(incoming, accepted) if ok]
    assert output == [mean, 0.0, 100.0] and all(map(math.isfinite, output))
    print(f"{name}: mean={mean:g}; accepted=1,0,0,1,1; output={','.join(f'{x:g}' for x in output)}")
