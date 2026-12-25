"""Small chat-only contract; no Discord login or network I/O in this module."""
import json
from dataclasses import dataclass
from typing import Callable

MAX_RESPONSE_BYTES = 64 * 1024


@dataclass(frozen=True)
class Caller:
    guild: int | None
    channel: int
    user: int


def utf16_length(text: str) -> int:
    return len(text.encode("utf-16-le")) // 2


def request_body(allowed: Caller, caller: Caller, model: str, prompt: str) -> bytes:
    if allowed.guild is None or min(allowed.guild, allowed.channel, allowed.user) <= 0:
        raise ValueError("Invalid trusted configuration")
    if caller != allowed:
        raise PermissionError("Caller not authorized")
    if not model.strip() or not prompt.strip() or utf16_length(prompt) > 1000:
        raise ValueError("Invalid model or input")
    return json.dumps({
        "model": model,
        "stream": False,
        "options": {"num_ctx": 4096, "num_predict": 240},
        "messages": [
            {"role": "system", "content": "Antworte kurz auf Deutsch. Du hast keine Werkzeuge."},
            {"role": "user", "content": prompt},
        ],
    }, ensure_ascii=False).encode("utf-8")


def answer_text(body: bytes) -> str:
    if len(body) > MAX_RESPONSE_BYTES:
        raise ValueError("Response exceeds buffer")
    data = json.loads(body.decode("utf-8"))
    if not isinstance(data, dict) or data.get("done") is not True:
        raise ValueError("Response incomplete")
    if data.get("done_reason", "stop") != "stop" or "error" in data:
        raise ValueError("Response did not finish normally")
    message = data.get("message")
    if not isinstance(message, dict) or message.get("role") != "assistant" or message.get("tool_calls"):
        raise ValueError("Expected text-only assistant response")
    content = message.get("content")
    if not isinstance(content, str) or not content.strip():
        raise ValueError("Empty response")
    if utf16_length(content) <= 1800:
        return content
    result = []
    remaining = 1799
    for char in content:
        width = utf16_length(char)
        if width > remaining:
            break
        result.append(char)
        remaining -= width
    return "".join(result) + "…"


def ask(allowed: Caller, caller: Caller, model: str, prompt: str,
        transport: Callable[[bytes], bytes]) -> str:
    # Only the constructed body is passed to the configured transport.
    return answer_text(transport(request_body(allowed, caller, model, prompt)))
