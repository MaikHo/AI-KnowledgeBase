"""Independent double-precision mathematical reference for the eight Float32 inputs."""
import json
import math
import struct
from pathlib import Path


def as_float32(value):
    return struct.unpack("<f", struct.pack("<f", value))[0]


def unit(vector):
    values = [as_float32(v) for v in vector]
    norm = math.sqrt(sum(v * v for v in values))
    return None if norm == 0 else [v / norm for v in values]


for case in json.loads(Path(__file__).with_name("norm-cases.json").read_text()):
    a, b = unit(case["a"]), unit(case["b"])
    if a is None or b is None:
        result = "undefined"
    else:
        dot = sum(x * y for x, y in zip(a, b, strict=True))
        distance = 1 - min(1.0, max(-1.0, dot))
        assert math.isclose(distance, float(case["reference"]), rel_tol=0, abs_tol=1e-12), case["id"]
        result = str(round(distance))
    assert result == case["reference"], case["id"]
    print(f'{case["id"]} reference={result}')
