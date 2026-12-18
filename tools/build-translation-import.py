#!/usr/bin/env python3
"""Builds the body of POST /api/v1/content/translations/import from the QuranEnc XML in Content/QuranSources.

Texts and footnotes are copied unchanged (the QuranEnc terms forbid changes). Usage:
python3 tools/build-translation-import.py <output.json>
"""
import json, sys
import xml.etree.ElementTree as ET
from pathlib import Path

SRC = Path(__file__).resolve().parent.parent / "Content" / "QuranSources" / "persian_ih_v1.1.3-xml.1.xml"
root = ET.parse(SRC).getroot()
meta = root.find("meta")
version = meta.findtext("updated_at").split("(")[1].rstrip(")")  # e.g. v1.1.3-xml.1
assert version == "v1.1.3-xml.1", version

verses = []
for sura in root.iter("sura"):
    for aya in sura.iter("aya"):
        footnotes = aya.findtext("footnotes")
        verses.append({
            "surah": int(sura.get("number")),
            "verse": int(aya.get("number")),
            "text": aya.findtext("translation"),
            "footnotes": footnotes if footnotes and footnotes.strip() else None,
        })

assert len(verses) == 6236 and len({(v["surah"], v["verse"]) for v in verses}) == 6236
body = {
    "language": "fa",
    "name": "Translation of the meanings of the Noble Qur'an (Persian)",
    "publisher": "Rowad Translation Center",
    "sourceName": "QuranEnc.com",
    "sourceUrl": "https://quranenc.com/en/browse/persian_ih",
    "version": version,
    "verses": verses,
}
Path(sys.argv[1]).write_text(json.dumps(body, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
print(len(verses), "verses;", sum(1 for v in verses if v["footnotes"]), "with footnotes")
