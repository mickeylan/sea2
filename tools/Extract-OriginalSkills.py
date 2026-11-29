"""Read five candidate skill strings from pinned MAIN and render 1.PAT glyphs.

Static resource transcription evidence, not original execution or a runtime
screenshot. Does not import/run research scripts, read saves or scan originals.
Only the validated 0x92..0xaf subset needed here is implemented; no Unicode
codec or invented glyph is used, and Simplified font coverage is not claimed.
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct
import zlib

MAIN_SHA = "16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806"
FONT_SHA = "c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c"
BODIES = (
    (0x14554, 0x146e0, "269750ca5b8341ae6f4aa27080d5a0242835210c49179b61e637e5886aa18edb"),
    (0x146e0, 0x14762, "5edf570d5638543756c732dd5071999765309e76f8b36670548d2a05b22898a4"),
    (0x26471, 0x26491, "0b4ab73ded0977c6690b4a79ae3cd1e1fae79a05e20a3abca98d11e993794455"),
)
POINTERS = (620, 625, 634, 639, 644)
SOURCE_HEX = ("a0c0 a1d7", "9483 a4b6 a5fa 9531", "9c37 9f4a", "a2c3 9a6f", "9437 9bc3")
SLOT_INDICES = (4, 2, 2, 1, 0, 3)


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def number(code):
    # MAIN145da..1466b: restrict to the ordinary later 1.PAT pages used here.
    hi, lo = code >> 8, code & 255
    require(0x92 <= hi <= 0xaf and code <= 0xaf68, "unsupported skill glyph page")
    base = (hi - 0x92) * 188
    if 0x30 <= lo <= 0x39:
        tail = lo - 0x30 + 1
    elif 0x41 <= lo <= 0x5a:
        tail = lo - 0x41 + 11
    elif 0x61 <= lo <= 0x7a:
        tail = lo - 0x61 + 37
    elif 0x80 <= lo <= 0xfd:
        tail = lo - 0x80 + 63
    else:
        raise ValueError("unsupported skill glyph low byte")
    return base + 590 + tail


def offset(slot):
    require(1 <= slot <= 6086, "1.PAT slot outside verified bounds")
    n = slot - 1
    # MAIN14705..14743 plus137bc multiplication,13722 division,1388e shift:
    # 28*n + ((n/18)<<3). Eight bytes separate every18 glyphs, not stride32.
    return n * 28 + (n // 18) * 8


def bits(data):
    require(len(data) == 28, "16x14 glyph requires28 bytes")
    return bytes(int(bool(data[y * 2 + x // 8] & (128 >> (x % 8))))
                 for y in range(14) for x in range(16))


def image(rows, scale=4):
    require(len(rows) == 5 and all(2 <= len(row) <= 4 for row in rows), "five original skill rows")
    width, height = 72 * scale, 5 * 20 * scale
    pixels = bytearray([255] * (width * height))
    for row, glyphs in enumerate(rows):
        for col, glyph in enumerate(glyphs):
            mask = bits(glyph)
            for y in range(14):
                for x in range(16):
                    if not mask[y * 16 + x]:
                        continue
                    for dy in range(scale):
                        at = ((row * 20 + y + 3) * scale + dy) * width + (col * 16 + x + 4) * scale
                        pixels[at:at + scale] = bytes(scale)
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xffffffff)
    raw = b"".join(b"\0" + pixels[y * width:(y + 1) * width] for y in range(height))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 0, 0, 0, 0))
            + chunk(b"tEXt", b"Warning\0STATIC ORIGINAL GLYPHS, ARTIFICIAL GRAYSCALE/4X GRID - NOT ORIGINAL SCREEN")
            + chunk(b"IDAT", zlib.compress(raw)) + chunk(b"IEND", b""))


def self_test():
    checks = 0
    # Hand-evaluated source formulas, including all four low-byte ranges.
    for code, expected in ((0x9230, 591), (0x9241, 601), (0x9261, 627), (0x9280, 653),
                           (0xa0c0, 3349), (0xa1d7, 3560), (0x9c37, 2478),
                           (0x9a6f, 2145), (0x9437, 974), (0x9bc3, 2412), (0xaf68, 6086)):
        require(number(code) == expected, "source slot calculation")
        checks += 1
    for slot, expected in ((1, 0), (18, 476), (19, 512), (36, 988), (37, 1024), (6086, 173084)):
        require(offset(slot) == expected, "28-byte bitmap/group512 boundary")
        checks += 1
    for y in range(14):
        for x in range(16):
            source = bytearray(28)
            source[y * 2 + x // 8] = 128 >> (x % 8)
            expected = bytearray(224)
            expected[y * 16 + x] = 1
            require(bits(source) == expected, "MSB-left glyph row/byte order")
            checks += 1
    for action in (lambda: number(0x9130), lambda: number(0xaf69), lambda: number(0x947b),
                   lambda: offset(0), lambda: offset(6087), lambda: bits(bytes(27))):
        try:
            action()
        except ValueError:
            checks += 1
        else:
            raise AssertionError("unsupported input accepted")
    print("PASS skill extraction self-test:%d assertions;source slots/group boundaries/all224 glyph bits/invalid inputs" % checks)


def extract(root, output):
    require(not output.resolve().is_relative_to(root.resolve()), "output inside originals")
    main, font = (root / "MAIN.EXE").read_bytes(), (root / "1.PAT").read_bytes()
    require(sha(main) == MAIN_SHA and sha(font) == FONT_SHA and len(font) == 173112, "MAIN/1.PAT identity")
    for a, b, expected in BODIES:
        require(sha(main[a - 0xae00:b - 0xae00]) == expected, "skill/font instruction body at%x" % a)
    ds = 0x3d350
    indices = tuple(main[ds + 0xa374:ds + 0xa37a])
    require(indices == SLOT_INDICES, "candidate skill selector order")
    pointers = struct.unpack_from("<5H", main, ds + 0x8ec)
    require(pointers == POINTERS, "skill string pointer table")
    rows, records = [], []
    for pointer, expected in zip(pointers, SOURCE_HEX):
        raw = main[ds + pointer:ds + pointer + 16].split(b"\0", 1)[0]
        require(raw == bytes.fromhex(expected), "original skill string bytes")
        codes = [int.from_bytes(raw[i:i + 2], "big") for i in range(0, len(raw), 2)]
        glyphs = [font[offset(number(c)):offset(number(c)) + 28] for c in codes]
        require(all(len(g) == 28 for g in glyphs), "source glyph bounds")
        rows.append(glyphs)
        records.append(dict(dsPointerDecimal=pointer, glyphCodes=["%04x" % c for c in codes],
                            fontSlots=[number(c) for c in codes], fontOffsets=[offset(number(c)) for c in codes],
                            glyphSha256=[sha(g) for g in glyphs]))
    output.mkdir(parents=True, exist_ok=True)
    path = output / "skills-original-GLYPH-GRID.png"
    path.write_bytes(image(rows))
    report = dict(mainSha256=MAIN_SHA, fontSha256=FONT_SHA, fontBytes=len(font),
                  verifiedBodyHashes=len(BODIES), slotSkillIndices=indices,
                  slotDsPointers=[pointers[i] for i in indices], skillPosition=[44, 128],
                  fontBitmap=[16, 14], fontOffsetFormula="28*(slot-1)+8*((slot-1)//18)", records=records,
                  glyphGridSha256=sha(path.read_bytes()),
                  limitations=["Artificial monochrome grid/spacing/scale, not original screenshot or color/layout evidence",
                               "Original Traditional glyphs only; no Unicode or Simplified-font coverage claim",
                               "Static resource decoding, no original execution, CPU emulation or save access"])
    (output / "skills-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS source skills:MAIN/1.PAT hashes,3 body hashes,5 source strings,12 glyphs;6 original slot bindings at44cols,128")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--original-directory", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        extract(args.original_directory, args.output)
