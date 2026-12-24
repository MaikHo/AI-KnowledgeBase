"""Compare physical PDF pages with non-unique page labels on the same bytes."""

import json
from pathlib import Path
import subprocess
import tempfile

from pypdf import PdfReader, PdfWriter
from pypdf.constants import PageLabelStyle
from pypdf.generic import ContentStream, DecodedStreamObject, DictionaryObject, NameObject


TOKENS = ("ALPHA", "BRAVO", "CHARLIE")
LABELS = ("i", "1", "1")


def fixture(path: Path) -> None:
    writer = PdfWriter()
    font = DictionaryObject({
        NameObject("/Type"): NameObject("/Font"),
        NameObject("/Subtype"): NameObject("/Type1"),
        NameObject("/BaseFont"): NameObject("/Helvetica"),
    })
    for token in TOKENS:
        page = writer.add_blank_page(width=200, height=200)
        page[NameObject("/Resources")] = DictionaryObject({
            NameObject("/Font"): DictionaryObject({NameObject("/F1"): font}),
        })
        stream = DecodedStreamObject()
        stream.set_data(f"BT /F1 14 Tf 20 100 Td ({token}) Tj ET".encode("ascii"))
        page.replace_contents(ContentStream(stream, writer))
    writer.set_page_label(0, 0, style=PageLabelStyle.LOWERCASE_ROMAN, start=1)
    writer.set_page_label(1, 1, style=PageLabelStyle.DECIMAL, start=1)
    writer.set_page_label(2, 2, style=PageLabelStyle.DECIMAL, start=1)
    with path.open("wb") as handle:
        writer.write(handle)


def compare(pdf: Path, dll: Path) -> list[dict]:
    reader = PdfReader(pdf)
    labels = reader.page_labels
    assert tuple(labels) == LABELS, labels
    rows = json.loads(subprocess.run(
        ["dotnet", str(dll), str(pdf)], check=True, capture_output=True, text=True, timeout=30
    ).stdout)
    assert len(rows) == len(reader.pages) == len(TOKENS)
    output = []
    for index, (label, token, row) in enumerate(zip(labels, TOKENS, rows, strict=True)):
        physical = index + 1
        python_text = reader.get_page(index).extract_text().strip()
        assert row["Number"] == physical, row
        assert python_text == row["Text"] == token, (index, python_text, row)
        output.append({"physical_page": physical, "python_index": index, "label": label, "text": token})
    # A label alone is ambiguous: two distinct physical pages match it.
    assert [row["physical_page"] for row in output if row["label"] == "1"] == [2, 3]
    assert output[2]["text"] == "CHARLIE"
    return output


def main() -> None:
    dll = Path(__file__).parent / "bin/Release/net10.0/PdfPigRouting.dll"
    if not dll.is_file():
        raise SystemExit("Build PdfPigRouting.csproj in Release first.")
    with tempfile.TemporaryDirectory(prefix="page-label-probe-") as temp:
        pdf = Path(temp) / "labels.pdf"
        fixture(pdf)
        print(json.dumps(compare(pdf, dll), ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
