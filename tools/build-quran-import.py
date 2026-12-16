#!/usr/bin/env python3
"""Builds the body of POST /api/v1/content/quran/import (UC-48) from the Tanzil files in Content/QuranSources.

The verse text is copied unchanged. Juz, hizb, page and ruku of a verse come from the last start position in
quran-data.xml that is not after the verse (hizb = the 60 ahzab, from the 240 quarters; ruku = number in the whole Quran).
Usage: python3 tools/build-quran-import.py <output.json>
"""
import hashlib, json, sys
import xml.etree.ElementTree as ET
from pathlib import Path

SRC = Path(__file__).resolve().parent.parent / "Content" / "QuranSources"
text = ET.parse(SRC / "quran-uthmani-min.xml").getroot()
meta = ET.parse(SRC / "quran-data.xml").getroot()


def starts(tag):
    """Sorted list of (sura, aya, index) for juz, quarter, page and ruku entries."""
    return sorted((int(e.get("sura")), int(e.get("aya")), int(e.get("index"))) for e in meta.iter(tag))


JUZ, QUARTER, PAGE, RUKU = starts("juz"), starts("quarter"), starts("page"), starts("ruku")
assert (len(JUZ), len(QUARTER), len(PAGE), len(RUKU)) == (30, 240, 604, 556)


def at(table, sura, aya):
    found = None
    for s, a, index in table:
        if (s, a) <= (sura, aya):
            found = index
        else:
            break
    return found


surahs, lines = [], []
for sura in text.iter("sura"):
    number = int(sura.get("index"))
    info = next(e for e in meta.iter("sura") if int(e.get("index")) == number)
    verses = []
    for aya in sura.iter("aya"):
        n = int(aya.get("index"))
        verses.append({
            "verseNumber": n,
            "arabicText": aya.get("text"),
            "juz": at(JUZ, number, n),
            "hizb": (at(QUARTER, number, n) - 1) // 4 + 1,
            "page": at(PAGE, number, n),
            "ruku": at(RUKU, number, n),
        })
        lines.append(f"{number}|{n}|{aya.get('text')}\n")
    assert len(verses) == int(info.get("ayas")), number
    surahs.append({
        "number": number,
        "arabicName": info.get("name"),
        "transliteratedName": info.get("tname"),
        "englishMeaning": info.get("ename"),
        "revelationType": info.get("type"),
        "orderOfRevelation": int(info.get("order")),
        "verses": verses,
    })

assert len(surahs) == 114 and sum(len(s["verses"]) for s in surahs) == 6236
body = {"source": "Tanzil Quran Text, Uthmani Minimal (https://tanzil.net)", "version": "1.1", "surahs": surahs}
Path(sys.argv[1]).write_text(json.dumps(body, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
# the same checksum UC-48 stores (SHA-256 of "surah|verse|text" lines)
print("expected checksum:", hashlib.sha256("".join(lines).encode("utf-8")).hexdigest())
