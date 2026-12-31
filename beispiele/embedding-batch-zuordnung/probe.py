import base64
import json
import math
import struct
from pathlib import Path

IDS = ("A", "B")  # captured input IDs, in request order
DIM = 2


def decode(value):
    if isinstance(value, str):
        raw = base64.b64decode(value, validate=True)
        if len(raw) != 4 * DIM:
            raise ValueError("width")
        vector = struct.unpack("<2f", raw)
    elif isinstance(value, list) and len(value) == DIM:
        if any(type(x) not in (int, float) for x in value):
            raise ValueError("number")
        vector = tuple(struct.unpack("<f", struct.pack("<f", x))[0] for x in value)
    else:
        raise ValueError("dimension")
    if not all(math.isfinite(x) for x in vector) or not any(x != 0 for x in vector):
        raise ValueError("invalid vector")
    return vector


def associate(mode, data):
    if len(data) != len(IDS):
        raise ValueError("count")
    slots = {}
    for position, row in enumerate(data):
        if mode == "indexed":
            index, value = row["index"], row["embedding"]
            if type(index) is not int:
                raise ValueError("index type")
        else:
            index, value = position, row
        if not 0 <= index < len(IDS) or index in slots:
            raise ValueError("index")
        slots[index] = decode(value)
    # Construct the entire result only after all items have passed.
    return {key: slots[i] for i, key in enumerate(IDS)}


def run(case):
    try:
        result = associate(case["mode"], case["data"])
        return ";".join(k + "=" + ",".join(format(x, "g") for x in v) for k, v in result.items())
    except (ValueError, KeyError, TypeError, OverflowError, struct.error):
        return "reject"


for case in json.loads(Path(__file__).with_name("cases.json").read_text()):
    actual = run(case)
    assert actual == case["expected"], (case["name"], actual)
    print(case["name"], actual)
    if case["name"] == "indexed-reversed-mixed-format":
        # Deliberately wrong control: zip request IDs with response order.
        naive = associate("native", [row["embedding"] for row in case["data"]])
        assert naive == {"A": (0.0, 1.0), "B": (1.0, 0.0)}
        print("negative-zip A=0,1;B=1,0")
