"""Synthetic CPU preprocessing probe against Basalt v0.12.0, not model inference.

Run from the pinned upstream checkout using its locked Python environment.
Only public upstream test helpers are imported; no media or engine is accessed.
"""
from contextlib import redirect_stdout
from io import StringIO
import json
from serve.frontend import media_of
from serve.models.mistral5 import Mistral5, Mistral5Template
from serve.prompt_prefix_cache import CachedTokenIds
from serve.tests.test_service_prompt_prefix_routing import TestServicePromptPrefixRouting


def make_service():
    return TestServicePromptPrefixRouting()._make_service(Mistral5(), Mistral5Template())


def inspect(service, tokenizer, messages):
    tokenizer.chars_encoded = 0
    with redirect_stdout(StringIO()):
        ids = service._prompt_ids(messages, None, {}, None, None, media_of(messages))
    cache = getattr(service, "_prompt_prefix_cache", None)
    observed = {
        "chars_encoded": tokenizer.chars_encoded,
        "token_count": len(ids),
        "serialized_token_payload": isinstance(ids, CachedTokenIds),
        "cpu_prefix_hits": cache.hits if cache is not None else None,
        "cpu_prefix_misses": cache.misses if cache is not None else None,
        "gpu_kv_reuse": None,
    }
    if isinstance(ids, CachedTokenIds):
        assert ids.geni_str == ",".join(map(str, ids))
    return ids, observed


def main():
    system = {"role": "system", "content": "Synthetic fixture only."}
    text = [system, {"role": "user", "content": "x" * 1536}]
    svc, tok = make_service()
    t1, first = inspect(svc, tok, text)
    t2, repeat = inspect(svc, tok, text)
    assert t1 == t2 and first == repeat and first["cpu_prefix_hits"] is None

    media = [system, {"role": "user", "content": [
        {"type": "text", "text": "a" * 1536},
        {"type": "image", "source": "data:image/png;base64,AAAA"},
    ]}]
    svc, tok = make_service()
    # The placeholder is never decoded. This fake returns only image token counts.
    svc._encode_media = lambda entries, images, videos, access: ([12] * len(images), 0.1)
    a, cold = inspect(svc, tok, media)
    b, warm = inspect(svc, tok, media)
    assert a == b and warm["cpu_prefix_hits"] == 1 and warm["chars_encoded"] < cold["chars_encoded"]
    appended = media + [{"role": "assistant", "content": "Synthetic reply."},
                        {"role": "user", "content": "Synthetic follow-up."}]
    c, follow = inspect(svc, tok, appended)
    assert follow["cpu_prefix_hits"] == 2 and follow["chars_encoded"] < cold["chars_encoded"]
    ref = svc._expand_images(svc.encode_prompt(appended, None, {}, None, None), [12])
    assert list(c) == ref
    svc._prompt_prefix_cache.clear()
    d, cleared = inspect(svc, tok, appended)
    assert c == d and cleared["cpu_prefix_hits"] == 2 and cleared["cpu_prefix_misses"] == 2
    assert cleared["chars_encoded"] > follow["chars_encoded"]
    rows = {"text_first": first, "text_repeat": repeat, "media_first": cold,
            "media_repeat": warm, "media_append": follow, "media_after_clear": cleared}
    print(json.dumps(rows, sort_keys=True, indent=2))


if __name__ == "__main__":
    main()
