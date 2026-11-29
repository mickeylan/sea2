"""Recover the candidate-selection outline from pinned MAIN instructions.

Static NORMAL-palette slice only. Never executes original code, reads saves,
scans the original directory, or claims original runtime/CRT verification.
"""
import argparse
import hashlib
from importlib.util import module_from_spec, spec_from_file_location
import json
from pathlib import Path
import struct
import zlib

_spec = spec_from_file_location("selection_palette", Path(__file__).with_name("Extract-OriginalPalette.py"))
_palette = module_from_spec(_spec)
_spec.loader.exec_module(_palette)
MAIN_SHA = "16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806"
COMPOSITION_SHA = "64904bcb7fb267b3bbdcd12ba3b2cb15c4316e7f256e2f38cf96bf688f02e46b"
POSITIONS = ((56, 184), (104, 280), (184, 56), (280, 80), (328, 256), (512, 168))
BODIES = (
    (0x265a2, 0x265f1, "67a8da5926c944b7c27e78ce20c364d17d24ac19a006e8d886105d0ca8535740"),
    (0x24524, 0x24567, "bd0489994d09621b45f6545364585301d6bd4a750239c8eba24e5fae615338b6"),
    (0x242e8, 0x242fd, "9135d7e18c8c4ded91f822a2546ace8f9c0d9eaee83bd1f42d82982922cb17f8"),
    (0x23278, 0x23374, "f356245b40aa41fbc75ed1be036709e7e4704ee2480cd7fc5ff62d592224734e"),
    (0x31d2d, 0x31d7d, "bde20471500ddaf18f7f9b9a744fa1f901f56db898ebc4be6eb5ac2678623b1c"),
    (0x31b63, 0x31cba, "fec529ad61e688bdddf88b28a1deb0b77e2ad4b1e1ca4c281476d40d1e9601f5"),
    (0x31896, 0x318a5, "e7af1e2360d1eec93b3740001b6285f75d55bcab648feabbeeb74a37cc5e961e"),
    (0x10ad1, 0x10b33, "65aad586a0bc8f4ec3e11ab0ff7c3c305f54fb18804e69930d0bf655cda6f0fa"),
)


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def mask():
    result = bytearray(75 * 91)
    # Source i0..3, inclusive line endpoints; origin portraitX-5,Y-5.
    for i in range(4):
        left, right, top, bottom = 3 - i, 71 + i, 3 - i, 87 + i
        for x in range(left, right + 1):
            result[top * 75 + x] = result[bottom * 75 + x] = 1
        for y in range(top, bottom + 1):
            result[y * 75 + left] = result[y * 75 + right] = 1
    return bytes(result)


def png_rgba(pixels, color):
    require(len(pixels) == 75 * 91 and set(pixels) <= {0, 1}, "cursor mask dimensions/values")
    require(len(color) == 3 and all(0 <= v <= 255 for v in color), "cursor RGB")
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xffffffff)
    rows = b"".join(b"\0" + b"".join(bytes(color) + b"\xff" if value else bytes(4)
                    for value in pixels[y * 75:(y + 1) * 75]) for y in range(91))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", 75, 91, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(rows)) + chunk(b"IEND", b""))


def self_test():
    pixels = mask()
    # Independent closed rectangle-band predicate instead of replaying loops.
    expected = bytes(int(not (4 <= x <= 70 and 4 <= y <= 86) and
                         (x < 4 or x > 70 or y < 4 or y > 86))
                     for y in range(91) for x in range(75))
    require(pixels == expected, "four adjoining inclusive outline rectangles")
    require(sum(pixels) == 1264, "analytical perimeter count304+312+320+328")
    require(pixels[4 * 75 + 4] == 0 and pixels[3 * 75 + 4] == 1, "inner boundary/gap")
    checks = 3
    encoded = png_rgba(pixels, (11, 22, 33))
    at, rows = 8, None
    while at < len(encoded):
        size = struct.unpack_from(">I", encoded, at)[0]
        kind, payload = encoded[at + 4:at + 8], encoded[at + 8:at + 8 + size]
        require(zlib.crc32(kind + payload) & 0xffffffff == struct.unpack_from(">I", encoded, at + 8 + size)[0], "PNG CRC")
        checks += 1
        if kind == b"IDAT":
            rows = zlib.decompress(payload)
        at += size + 12
    require(rows[:5] == b"\0\x0b\x16\x21\xff" and rows[4 * 301 + 17:4 * 301 + 21] == bytes(4),
            "opaque outline/transparent center")
    checks += 1
    for x, y in POSITIONS:
        require(x - 5 >= 0 and x + 69 < 640 and y - 5 >= 0 and y + 85 < 400, "all outlines in logical canvas")
        checks += 1
    print("PASS selection outline self-test: %d assertions; independent mask,1264 pixels,RGBA CRC/alpha,6 positions" % checks)


def extract(root, output):
    require(not output.resolve().is_relative_to(root.resolve()), "output inside originals")
    main = (root / "MAIN.EXE").read_bytes()
    require(sha(main) == MAIN_SHA, "MAIN identity mismatch")
    for start, end, expected in BODIES:
        require(sha(main[start - 0xae00:end - 0xae00]) == expected, "selection body mismatch at%x" % start)
    coordinates = tuple(struct.iter_unpack("<hh", main[0x3d350 + 0xa33c:0x3d350 + 0xa354]))
    require(coordinates == POSITIONS, "candidate coordinates changed")
    source = (output / "selection-composition.indices").read_bytes()
    require(sha(source) == COMPOSITION_SHA and len(source) == 640 * 400, "decoded base composition identity")
    palette = _palette.table_to_dac(main[0x475fc:0x475fc + 48])
    color = _palette.dac_to_rgb(palette[4])
    pixels = mask()
    image = png_rgba(pixels, color)
    output.mkdir(parents=True, exist_ok=True)
    (output / "selection-cursor-STATIC-NORMAL.png").write_bytes(image)
    previews = []
    for slot, (x, y) in enumerate(POSITIONS):
        composition = bytearray(source)
        for py in range(91):
            for px in range(75):
                if pixels[py * 75 + px]:
                    composition[(y - 5 + py) * 640 + x - 5 + px] = 4
        preview = _palette.indexed_png(640, 400, composition, palette, "NORMAL-SELECTION-OUTLINE")
        path = output / ("selection-selected%d-STATIC-NORMAL.png" % slot)
        path.write_bytes(preview)
        previews.append(dict(slot=slot, sha256=sha(preview)))
    report = dict(mainSha256=MAIN_SHA, verifiedBodyHashes=len(BODIES), portraitCoordinates=POSITIONS,
                  selectorModeBit="BL bit80 -> a162=1 ->232f1", colorIndex=4, rgbNormal=color,
                  cursorWidth=75, cursorHeight=91, cursorOffset=[-5, -5], opaquePixels=sum(pixels),
                  pngSha256=sha(image), previews=previews,
                  rectangleFormula="i=0..3 inclusive: x-2-i..x+64+2+i, y-2-i..y+80+2+i",
                  pixelOperation="10ad1 replaces all4 planes (not XOR), row bias40 as portraits",
                  limitations=["Static NORMAL digital palette, not runtime/CRT observation",
                               "Assumes ordinary full logical clipping bounds; dynamic palette/timing not restored",
                               "No original program execution or saves access"])
    (output / "selection-cursor-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS source selection outline:8 body hashes,6 coordinate records;75x91,1264 opaque index4 pixels;sha=" + sha(image))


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
