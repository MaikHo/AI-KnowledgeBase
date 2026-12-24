"""Synthetische Prüfung, nur Python-Standardbibliothek."""
import json

CASES = (
    ("BMP", "Grüße", '"Grüße"', True),
    ("Pair", "\U0001f680", r'"\uD83D\uDE80"', True),
    ("High", chr(0xD800), r'"\uD800"', False),
    ("Low", chr(0xDC00), r'"\uDC00"', False),
    ("Literal replacement", "\ufffd", r'"\uFFFD"', True),
)

def valid_scalar_text(value: str) -> bool:
    try:
        value.encode("utf-8", errors="strict")
    except UnicodeEncodeError:
        return False
    return True

def main() -> None:
    passed = 0
    for name, value, raw, expected in CASES:
        # ASCII escaping preserves an isolated surrogate inside the str.
        encoded = json.dumps(value, ensure_ascii=True)
        equal = json.loads(encoded) == value
        decoded = json.loads(raw)
        read_ok = decoded == value and valid_scalar_text(decoded)
        write_ok = valid_scalar_text(value)
        print(f"{name}: parse=True; dumps={encoded}; equal={equal}; read + text gate={read_ok}; write gate={write_ok}")
        passed += equal and read_ok == expected and write_ok == expected
    print(f"{passed}/{len(CASES)}")
    if passed != len(CASES):
        raise SystemExit(1)

if __name__ == "__main__":
    main()
