from ipaddress import IPv4Address
from urllib.parse import urlsplit

CASES = (
    ("127.0.0.1", True), ("127.1", False), ("2130706433", False),
    ("0x7f000001", False), ("0177.0.0.1", False), ("127.0.00.1", False),
    ("192.168.1.1", True), ("192.168.01.1", False), ("localhost", False),
    ("[::1]", False), ("[::ffff:127.0.0.1]", False),
)

for raw, expected in CASES:
    parsed_host = urlsplit(f"http://{raw}:11434/").hostname
    assert parsed_host == raw.strip("[]")
    try:
        accepted = str(IPv4Address(raw)) == raw
    except ValueError:
        accepted = False
    assert accepted == expected, raw
    print(f"{raw} | parsed host={parsed_host} | strict={accepted}")

print(f"{len(CASES)}/{len(CASES)} passed; no network.")
