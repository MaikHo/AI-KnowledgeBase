"""Lokale Open-Graph-Karten (1200 × 627), ohne Browser oder externe Assets."""

import argparse
import hashlib
import json
import os
import re
import unicodedata
from functools import lru_cache
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


WIDTH, HEIGHT = 1200, 627
INK = "#F2F6FB"
MUTED = "#B7C7D8"
ACCENT = "#7EDDD7"
GRID = "#21434D"
FONT_PATH = Path(os.environ.get(
    "KB_SOCIAL_FONT",
    Path(__file__).with_name("vendor") / "DejaVuSans-Bold.ttf",
))
SLUG = r"[a-z0-9]+(?:-[a-z0-9]+)*"
ASSET_PATH = re.compile(rf"assets/social/wissen/(?:{SLUG}/{SLUG}|http/{SLUG}/{SLUG})\.png\Z")
CATEGORY_NAMES = {
    "agentic": "Agentic AI Engineering",
    "dotnet": ".NET & C#",
    "rag": "RAG & Projektgedächtnis",
    "lokal": "Lokale KI",
    "mcp": "Model Context Protocol",
}


@lru_cache(maxsize=32)
def font(size):
    return ImageFont.truetype(FONT_PATH, size, layout_engine=ImageFont.Layout.BASIC)


def clean_text(text, limit):
    if not isinstance(text, str):
        raise ValueError("Titel und Kategorie müssen Zeichenketten sein.")
    value = unicodedata.normalize("NFC", text)
    value = " ".join("".join(
        " " if char.isspace() else char
        for char in value
        if not unicodedata.category(char).startswith("C") or char.isspace()
    ).split())
    if not value or len(value) > limit:
        raise ValueError("Leerer oder zu langer Titel bzw. Kategorie.")
    return value


def line_width(face, text):
    left, _, right, _ = face.getbbox(text)
    return right - min(0, left)


def wrap(face, text, width):
    lines, line = [], ""
    for word in text.split():
        trial = f"{line} {word}" if line else word
        if line_width(face, trial) <= width:
            line = trial
            continue
        if line:
            lines.append(line)
        line = ""
        for char in word:
            if line and line_width(face, line + char) > width:
                lines.append(line)
                line = ""
            line += char
    if line:
        lines.append(line)
    return lines


def title_layout(title):
    for size in range(63, 37, -2):
        face = font(size)
        lines = wrap(face, title, 795)
        if len(lines) <= 4:
            return face, lines, size + 8
    face = font(37)
    lines = wrap(face, title, 795)
    if len(lines) > 4:
        lines = lines[:4]
        tail = lines[-1]
        while line_width(face, tail + "…") > 795:
            tail = tail[:-1]
        lines[-1] = tail.rstrip() + "…"
    return face, lines, 47


def render(title, category, seed):
    image = Image.new("RGB", (WIDTH, HEIGHT), "#111F34")
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, WIDTH - 1, 7), fill="#176B70")
    draw.rectangle((894, 8, WIDTH - 1, HEIGHT - 1), fill="#12323F")
    draw.line((894, 8, 894, HEIGHT), fill=GRID, width=2)
    for x in range(917, WIDTH, 28):
        draw.line((x, 8, x, HEIGHT), fill=GRID, width=1)
    for y in range(33, HEIGHT, 28):
        draw.line((895, y, WIDTH, y), fill=GRID, width=1)
    code = hashlib.sha256(seed.encode("utf-8")).digest()
    points = [(931 + index * 42, 153 + (code[index] % 6) * 55)
              for index in range(6)]
    draw.line(points, fill="#51A4A6", width=4, joint="curve")
    for x, y in points:
        draw.ellipse((x - 6, y - 6, x + 6, y + 6), fill=ACCENT)
    draw.rounded_rectangle((62, 61, 93, 92), radius=7, fill=ACCENT)
    draw.text((77, 77), "K", fill="#111F34", font=font(18), anchor="mm")
    draw.text((108, 76), "AI-KNOWLEDGEBASE", fill=INK, font=font(24), anchor="lm")
    label = category.upper()
    label_face = font(20)
    if line_width(label_face, label) > 750:
        label = wrap(label_face, label, 720)[0] + "…"
    draw.text((64, 145), label, fill=ACCENT, font=label_face, anchor="lt")
    face, lines, leading = title_layout(title)
    for index, line in enumerate(lines):
        draw.text((62, 189 + index * leading), line, fill=INK,
                  font=face, anchor="lt")
    draw.line((62, 530, 834, 530), fill=GRID, width=2)
    draw.text((62, 568), "Technische Wissensbasis", fill=MUTED,
              font=font(20), anchor="lm")
    draw.text((832, 568), "maikho.github.io", fill=MUTED,
              font=font(18), anchor="rm")
    return image


def inputs(manifest):
    if not isinstance(manifest, list):
        raise ValueError("Das Manifest muss ein JSON-Array sein.")
    seen = set()
    for entry in manifest:
        if not isinstance(entry, dict):
            raise ValueError("Ungültiger Manifesteintrag.")
        asset = entry.get("path")
        allowed = isinstance(asset, str) and (
            asset == "assets/social/index.png" or ASSET_PATH.fullmatch(asset)
        )
        if not allowed or asset in seen:
            raise ValueError(f"Unzulässiger oder doppelter Kartenpfad: {asset!r}")
        seen.add(asset)
        title = clean_text(entry.get("title"), 400)
        raw_category = clean_text(entry.get("category"), 80)
        category = CATEGORY_NAMES.get(raw_category, raw_category)
        yield asset, title, category


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path)
    parser.add_argument("dist", type=Path)
    args = parser.parse_args()
    try:
        cards = list(inputs(json.loads(args.manifest.read_text(encoding="utf-8"))))
        dist = args.dist.resolve()
        for asset, title, category in sorted(cards):
            output = (dist / asset).resolve()
            if output != dist / asset:
                raise ValueError(f"Symlink im Kartenziel: {asset!r}")
            output.parent.mkdir(parents=True, exist_ok=True)
            render(title, category, asset).save(output, "PNG", compress_level=9)
    except (OSError, ValueError) as error:
        parser.exit(1, f"Social Cards: {error}\n")


if __name__ == "__main__":
    main()
