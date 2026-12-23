"""Synthetische Framing-Gegenprobe: Read-Grenzen sind keine Nachrichtengrenzen.

Kein MCP-SDK, keine externen Systeme. Nur Encoding, LF-Rahmen und Byte-Limit.
"""
import json
import unittest


def wrong_block_decode(chunks):
    """Negativkontrolle: Ein Read wird vor der Übergabe als Ganzes decodiert."""
    for chunk in chunks:
        yield from chunk.decode("utf-8", errors="strict").splitlines()


def validated_frames(chunks, max_frame_bytes=256):
    """LF beendet einen Frame; das Limit zählt Bytes vor LF, inkl. optionalem CR."""
    buf = bytearray()
    for chunk in chunks:
        for byte in chunk:
            if byte == 10:
                payload = bytes(buf)
                buf.clear()
                if payload.endswith(b"\r"):
                    payload = payload[:-1]
                # Fail-fast: keine Auslieferung des defekten Frames.
                yield payload.decode("utf-8", errors="strict")
            else:
                if len(buf) >= max_frame_bytes:
                    raise ValueError("frame too large")
                buf.append(byte)
    if buf:
        raise ValueError("incomplete frame")


def request(req_id, label):
    return json.dumps(
        {"jsonrpc": "2.0", "id": req_id, "method": "test", "params": {"label": label}},
        ensure_ascii=False, separators=(",", ":"),
    ).encode("utf-8") + b"\n"


VALID = request(1, "café 🚀")
BAD = request(2, "BAD").replace(b"BAD", b"\xff")


class FrameTests(unittest.TestCase):
    def test_negative_control_chunk_decoding_discards_valid_prefix(self):
        gen = wrong_block_decode([VALID + BAD])
        with self.assertRaises(UnicodeDecodeError):
            next(gen)

    def test_valid_prefix_survives_invalid_later_frame(self):
        for split in range(len(VALID + BAD) + 1):
            with self.subTest(split=split):
                stream = VALID + BAD
                gen = validated_frames([stream[:split], stream[split:]])
                self.assertEqual(json.loads(next(gen))["id"], 1)
                with self.assertRaises(UnicodeDecodeError):
                    next(gen)
                with self.assertRaises(StopIteration):
                    next(gen)

    def test_invalid_prefix_does_not_deliver_later_valid_frame(self):
        gen = validated_frames([BAD + VALID])
        with self.assertRaises(UnicodeDecodeError):
            next(gen)
        with self.assertRaises(StopIteration):
            next(gen)

    def test_all_two_chunk_splits_and_individual_bytes(self):
        data = VALID + request(2, "\ufffd")
        expected = [1, 2]
        for split in range(len(data) + 1):
            with self.subTest(split=split):
                self.assertEqual([json.loads(f)["id"] for f in
                                  validated_frames([data[:split], data[split:]])], expected)
        one_byte_chunks = (bytes([b]) for b in data)
        values = [json.loads(f) for f in validated_frames(one_byte_chunks)]
        self.assertEqual(values[0]["params"]["label"], "café 🚀")
        self.assertEqual(values[1]["params"]["label"], "\ufffd")

    def test_negative_control_partial_multibyte(self):
        split = VALID.index("é".encode("utf-8")) + 1
        with self.assertRaises(UnicodeDecodeError):
            next(wrong_block_decode([VALID[:split], VALID[split:]]))

    def test_limit_is_bytes_not_characters_and_cr_counts(self):
        four_bytes = "éé".encode("utf-8")
        self.assertEqual(list(validated_frames([four_bytes + b"\n"], 4)), ["éé"])
        with self.assertRaisesRegex(ValueError, "too large"):
            list(validated_frames([four_bytes + b"\r\n"], 4))
        self.assertEqual(list(validated_frames([four_bytes + b"\r", b"\n"], 5)), ["éé"])

    def test_incomplete_frame_at_eof_is_not_delivered(self):
        gen = validated_frames([VALID + b'{"bad":"' + b"\xc3"])
        self.assertEqual(json.loads(next(gen))["id"], 1)
        with self.assertRaisesRegex(ValueError, "incomplete frame"):
            next(gen)

    def test_incomplete_utf8_at_lf_is_rejected(self):
        gen = validated_frames([b'"\xc3\n'])
        with self.assertRaises(UnicodeDecodeError):
            next(gen)


if __name__ == "__main__":
    unittest.main(verbosity=2)

