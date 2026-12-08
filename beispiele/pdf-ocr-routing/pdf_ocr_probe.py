"""Small synthetic page routing probe; no external documents or network."""
import re
import sqlite3
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory

from PIL import Image, ImageDraw, ImageFont
from reportlab.lib.utils import ImageReader
from reportlab.pdfgen.canvas import Canvas

FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
VISIBLE = {1: "ORBITAL", 2: "LANTERN", 3: "WILLOW"}
FALSE_TERM = "PAPERCLOUD"


def run(*args):
    return subprocess.run(args, check=True, capture_output=True, timeout=30).stdout.decode()


def fixture(path, include_logo=False):
    pdf = Canvas(str(path), pagesize=(504, 144), invariant=1)
    pdf.setFont("Helvetica", 26)
    pdf.drawString(30, 75, VISIBLE[1])
    pdf.showPage()
    for page in (2, 3):
        raster = Image.new("RGB", (1400, 400), "white")
        ImageDraw.Draw(raster).text(
            (80, 100), VISIBLE[page], fill="black", font=ImageFont.truetype(FONT, 110)
        )
        pdf.drawImage(ImageReader(raster), 0, 0, width=504, height=144)
        if page == 3:
            hidden = pdf.beginText(30, 75)
            hidden.setTextRenderMode(3)
            hidden.textLine(f"{FALSE_TERM} from an intentionally incorrect hidden layer")
            pdf.drawText(hidden)
        pdf.showPage()
    if include_logo:
        # Seite 4: Text plus dekoratives 42×24-pt-Rasterbild.
        pdf.setFont("Helvetica", 26)
        pdf.drawString(30, 75, "HARBORSIDE")
        logo = Image.new("RGB", (84, 48), "navy")
        pdf.drawImage(ImageReader(logo), 430, 20, width=42, height=24)
        pdf.showPage()
    pdf.save()


def read_page(pdf, page):
    return run("pdftotext", "-f", str(page), "-l", str(page), str(pdf), "-").strip()


def raster_ocr(pdf, page, folder):
    prefix = folder / f"ocr-{page}"
    run("pdftoppm", "-f", str(page), "-l", str(page), "-singlefile", "-r", "200", "-png",
        str(pdf), str(prefix))
    return run("tesseract", str(prefix.with_suffix(".png")), "stdout", "-l", "eng",
               "--psm", "7").strip()


def search(rows):
    with sqlite3.connect(":memory:") as db:
        db.execute("CREATE VIRTUAL TABLE pages USING fts5(text)")
        db.executemany("INSERT INTO pages(rowid,text) VALUES (?,?)", rows)
        return {
            term: [page for (page,) in db.execute(
                "SELECT rowid FROM pages WHERE pages MATCH ? ORDER BY rowid", (term,)
            )]
            for term in (*VISIBLE.values(), FALSE_TERM)
        }


def main():
    with TemporaryDirectory() as work:
        folder = Path(work)
        pdf = folder / "mixed.pdf"
        fixture(pdf)
        layers = {page: read_page(pdf, page) for page in VISIBLE}
        images = {
            int(line.split()[0])
            for line in run("pdfimages", "-list", str(pdf)).splitlines()
            if re.match(r"^\s*\d+\s+\d+\s+image\s", line)
        }
        assert images == {2, 3}
        assert layers[1] == "ORBITAL" and len(layers[1]) <= 16
        assert layers[2] == ""
        assert FALSE_TERM in layers[3] and len(layers[3]) > 16

        policies = {
            "text-only": set(),
            "at-most-16": {page for page, layer in layers.items() if len(layer) <= 16},
            "image-present": images,
        }
        expected_routes = {"text-only": set(), "at-most-16": {1, 2}, "image-present": {2, 3}}
        expected = {
            "text-only": ([1], [], [], [3]),
            "at-most-16": ([1], [2], [], [3]),
            "image-present": ([1], [2], [3], []),
        }
        for policy, route in policies.items():
            rows = [(page, raster_ocr(pdf, page, folder) if page in route else layer)
                    for page, layer in layers.items()]
            hits = search(rows)
            print(f"{policy}: OCR {sorted(route)}, Treffer: {hits}")
            assert tuple(hits.values()) == expected[policy], policy
            assert route == expected_routes[policy], policy

        print("Alle drei Such- und Routing-Orakel erfüllt.")


if __name__ == "__main__":
    main()

