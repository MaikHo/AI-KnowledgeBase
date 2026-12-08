"""PdfPig und OCR-Routing auf synthetischen Testseiten; keine Modell- oder Netzwerkaufrufe."""
import json
import sqlite3
from pathlib import Path
from tempfile import TemporaryDirectory

from pdf_ocr_probe import FALSE_TERM, VISIBLE, fixture, raster_ocr, run


def main():
    dll = Path(__file__).with_name("bin") / "Release" / "net10.0" / "PdfPigRouting.dll"
    with TemporaryDirectory() as work:
        folder = Path(work)
        pdf = folder / "mixed-logo.pdf"
        fixture(pdf, include_logo=True)
        pages = json.loads(run("dotnet", str(dll), str(pdf)))
        assert [p["Number"] for p in pages] == [1, 2, 3, 4]
        assert [p["ImageCount"] for p in pages] == [0, 1, 1, 1]
        assert [round(p["LargestImageFraction"], 4) for p in pages] == [0, 1, 1, 0.0139]
        assert pages[1]["Text"] == "" and FALSE_TERM in pages[2]["Text"]
        expected_terms = (*VISIBLE.values(), "HARBORSIDE", FALSE_TERM)
        policies = (
            ("text-only", lambda p: False, [], ([1], [], [], [4], [3])),
            ("image-present", lambda p: p["ImageCount"] > 0, [2, 3, 4], None),
            ("largest-image-at-least-half", lambda p: p["LargestImageFraction"] >= 0.5,
             [2, 3], ([1], [2], [3], [4], [])),
        )
        ocr = {}
        for name, needs_ocr, expected_route, expected_hits in policies:
            route = [p["Number"] for p in pages if needs_ocr(p)]
            assert route == expected_route, name
            for number in route:
                if number not in ocr:
                    ocr[number] = raster_ocr(pdf, number, folder)
            with sqlite3.connect(":memory:") as db:
                db.execute("CREATE VIRTUAL TABLE pages USING fts5(text)")
                db.executemany("INSERT INTO pages(rowid,text) VALUES (?,?)", [
                    (p["Number"], ocr[p["Number"]] if p["Number"] in route else p["Text"])
                    for p in pages
                ])
                hits = {term: [r[0] for r in db.execute(
                    "SELECT rowid FROM pages WHERE pages MATCH ? ORDER BY rowid", (term,)
                )] for term in expected_terms}
            print(f"{name}: OCR {route}, Treffer: {hits}")
            if expected_hits is not None:
                assert tuple(hits.values()) == expected_hits, name


if __name__ == "__main__":
    main()

