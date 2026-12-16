# Quran content sources (OD4)

Files here are used verbatim. They must not be edited, reformatted or corrected by hand (both licences forbid it).

## Arabic text: Tanzil Uthmani Minimal, version 1.1
- File: quran-uthmani-min.xml (114 surahs, 6236 verses). Source: https://tanzil.net
- Licence: Creative Commons Attribution 3.0. Verbatim copies only; Tanzil must be credited in the app with a link to https://tanzil.net; the copyright block in the file must stay.
- Check for updates: https://tanzil.net/updates

## Persian translation: QuranEnc "persian_ih", version v1.1.3-xml.1 (updated 2026-02-24)
- File: persian_ih_v1.1.3-xml.1.xml. Source: https://quranenc.com/en/browse/persian_ih
- Terms of QuranEnc (as shown on the translation page, 2026-12-16): no modification, addition or deletion of the content; clearly refer to the publisher and the source (QuranEnc.com); mention the version number when re-publishing; keep the transcript information inside the document; notify the source of any note on the translation; update to the latest version issued by the source; no inappropriate advertisements next to the translation.
- The file itself holds no licence text. The owner could not find a separate terms page; the terms above come from the page of the translation. The owner should re-read them before the public release.

## Hashes (SHA-256)
e77654ca916889e9a5e2f1ee7135f4ecda210ad0bd876d48fa5ac73f23a0500c  persian_ih_v1.1.3-xml.1.xml
51ec08ba4e8febbed9f0ee2f145c784c6c1d79d2d47e4900a696915c11eb60ad  quran-uthmani-min.xml

## Metadata: Tanzil quran-data.xml (version 1.0, licence cc-by)
- File: quran-data.xml. Holds surah names, revelation type and order, and the start positions of juz, hizb quarters, pages and rukus. Credit: Tanzil Project.
- tools/build-quran-import.py turns the text and this file into the UC-48 import body. Checksum expected from the import of the Tanzil Uthmani text: 0f2765253eeed796ff8eab4c2c64950baf1498e462131aa7e476bc1f8021212c
8867c1d88191472adec9db694b3cd9f135b1a2ef580574d32cf888dcb22c5c7a  quran-data.xml
