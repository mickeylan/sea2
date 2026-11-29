"""Static GRAPH2 selection-background decoder, not original program execution.

Scope: hash-pinned MAIN.EXE, GRAPH2.DAT record 1, and existing local portrait /
palette extraction artifacts. Outputs conditional source compositions, never a
purported original screenshot. Does not access save files or scan directories.
"""
import argparse
from collections import Counter
import json
from pathlib import Path
import struct

from importlib.util import module_from_spec, spec_from_file_location

_spec = spec_from_file_location("original_palette", Path(__file__).with_name("Extract-OriginalPalette.py"))
_palette = module_from_spec(_spec)
_spec.loader.exec_module(_palette)
require, sha = _palette.require, _palette.sha
GRAPH2_SHA = "7617b12d0ab65080f3be5e16c0ec3f491b0b9fbbbe0a9e71fec89a7309390332"


def decode_graph(data, encoding="dictionary"):
    """Format transcription of MAIN 10bcc..10fb7; output palette indices.

    10fb8 selects dictionary literals and a16-byte table;10fcc selects packed
    two-byte literals and NO dictionary. Selection uses the former, choices the
    latter. Shared backreferences use160-group VGA stride. Never invent VRAM.
    Restricted to widths divisible by four; output is an isolated resource.
    """
    require(encoding in ("dictionary", "packed"), "unsupported graphics encoding")
    require(len(data) >= (20 if encoding == "dictionary" else 4), "truncated graphics header/dictionary")
    width, height = struct.unpack_from("<HH", data)
    require(0 < width <= 640 and width % 4 == 0 and 0 < height <= 400,
            "unsupported resource dimensions")
    dictionary = struct.unpack_from("<8H", data, 4) if encoding == "dictionary" else ()
    position = 20 if encoding == "dictionary" else 4
    groups, stats = {}, Counter()
    pixels = bytearray(width * height)

    def byte():
        nonlocal position
        require(position < len(data), "truncated graphics command")
        result = data[position]
        position += 1
        return result

    for y in range(height):
        column = 0
        while column < width // 4:
            command = byte()
            if command & 0x80:
                length = (command & 15) + 1
                vertical = bool(command & 0x40)
                distance = (((command & 0x30) + 16) * 10 if vertical else
                            ((command >> 4) & 3) + 1)
                stats["vertical_copy" if vertical else "horizontal_copy"] += 1
                pattern = None
            elif encoding == "packed":
                # MAIN10e48..10e67: BH=command&15,BL=next byte;
                # run=((command>>4)&7)+1. This is NOT a table-based literal.
                length = ((command >> 4) & 7) + 1
                pattern = ((command & 15) << 8) | byte()
                stats["packed_literal"] += 1
            else:
                length = (command & 7) + 1
                kind = command & 0x78
                stats["literal_%02x" % kind] += 1
                if kind == 0:
                    pattern = 0
                elif kind >= 0x40:
                    pattern = dictionary[(kind >> 3) & 7]
                elif kind == 0x38:
                    pattern = (byte() << 8) | byte()
                else:
                    value = byte()
                    low, high = value & 15, value >> 4
                    if kind == 0x08:
                        pattern = value
                    elif kind == 0x10:
                        pattern = low | (high << 8)
                    elif kind == 0x18:
                        pattern = low | (high << 12)
                    elif kind == 0x20:
                        pattern = value << 4
                    elif kind == 0x28:
                        pattern = (low << 4) | (high << 12)
                    elif kind == 0x30:
                        pattern = value << 8
                    else:
                        raise ValueError("unknown literal mode")
            require(column + length <= width // 4, "command extends beyond resource row")
            for _ in range(length):
                address = y * 160 + column
                if pattern is None:
                    require(address - distance in groups, "copy from unwritten graphics group")
                    value = groups[address - distance]
                else:
                    value = pattern
                groups[address] = value
                for x in range(4):
                    pixels[y * width + column * 4 + x] = sum(
                        (1 << plane) if value & (1 << (plane * 4 + 3 - x)) else 0
                        for plane in range(4))
                column += 1
    require(position == len(data), "unconsumed graphics bytes")
    return width, height, bytes(pixels), dict(stats)


def overlay_portrait(composition, width, height, portrait, x, y):
    require(len(composition) == width * height and len(portrait) == 5120 and
            max(portrait) <= 7 and 0 <= x <= width - 64 and 0 <= y <= height - 80,
            "invalid portrait overlay dimensions/indices")
    # VGA writes only planes 1/2/4. Preserve existing plane 8, even for black.
    for row in range(80):
        for column in range(64):
            target = (y + row) * width + x + column
            composition[target] = (composition[target] & 8) | portrait[row * 64 + column]


def self_test():
    checks = 0
    dictionary = (0x000f, 0x00f0, 0x0f00, 0xf000, 0xffff, 0x8421, 0x1248, 0xaaaa)
    def resource(width, height, commands):
        return struct.pack("<HH8H", width, height, *dictionary) + commands
    def expected(pattern):
        return bytes(sum((1 << plane) if pattern & (1 << (4 * plane + 3 - x)) else 0
                         for plane in range(4)) for x in range(4))
    # Every dictionary entry, all literal channel-pair variants and full word.
    for index, pattern in enumerate(dictionary):
        require(decode_graph(resource(4, 1, bytes([0x40 + index * 8])))[2] == expected(pattern),
                "dictionary index/bit significance")
        checks += 1
    # Actual MAIN 10e6a jump table: f0a,ec5,eda,ee7,ef1,f06.
    # A previous draft omitted the first no-transform target and shifted all
    # six expectations. These independent plane-pair vectors replace that error.
    for kind, (low_plane, high_plane) in zip(range(0x08, 0x38, 8),
            ((0, 1), (0, 2), (0, 3), (1, 2), (1, 3), (2, 3))):
        for value in range(256):
            vector = bytes(((1 << low_plane) if value & (1 << (3 - x)) else 0) |
                           ((1 << high_plane) if value & (1 << (7 - x)) else 0)
                           for x in range(4))
            require(decode_graph(resource(4, 1, bytes([kind, value])))[2] == vector,
                    "literal channel-pair source jump-table mapping")
            checks += 1
    require(decode_graph(resource(4, 1, bytes.fromhex("38 84 21")))[2] == expected(0x8421),
            "full word is big endian")
    require(decode_graph(resource(32, 1, bytes([7])))[2] == bytes(32), "zero run")
    checks += 2
    for distance in range(1, 5):
        commands = bytes([0x44]) + bytes([0x80 + ((distance - 1) << 4) + 2])
        result = decode_graph(resource(32, 1, commands))[2]
        require(result == bytes([1] * 32), "horizontal overlapping group copy")
        checks += 1
    for rows_back in range(1, 5):
        commands = bytes([0x40]) * rows_back + bytes([0xc0 + ((rows_back - 1) << 4)])
        require(decode_graph(resource(4, rows_back + 1, commands))[2] ==
                bytes([1] * 4 * (rows_back + 1)), "vertical fixed VGA stride")
        checks += 1
    # Different groups ensure history is not flattened to a constant color.
    require(decode_graph(resource(16, 1, bytes([0x40, 0x48, 0x91])))[2] ==
            bytes([1] * 4 + [2] * 4 + [1] * 4 + [2] * 4), "nonconstant backreference")
    checks += 1
    for data in (b"", resource(3, 1, bytes([0])), resource(4, 1, b""),
                 resource(4, 1, bytes([1])), resource(4, 1, bytes([0x38, 0])),
                 resource(4, 1, bytes([0x80])), resource(4, 1, bytes([0xc0])),
                 resource(4, 1, bytes([0, 0]))):
        try:
            decode_graph(data)
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid graphics stream accepted")
    # Source10fcc selects a distinct literal ABI. Exhaust every12-bit packed
    # pattern against independent per-plane pixels, plus all8 run lengths.
    for word in range(4096):
        stream = struct.pack("<HH", 4, 1) + bytes([word >> 8, word & 255])
        require(decode_graph(stream, "packed")[2] == expected(word), "packed12-bit literal")
        checks += 1
    for run in range(1, 9):
        stream = struct.pack("<HH", run * 4, 1) + bytes([((run - 1) << 4) | 5, 0xa3])
        require(decode_graph(stream, "packed")[2] == expected(0x5a3) * run, "packed run length")
        checks += 1
    for stream, pixels in ((struct.pack("<HH", 12, 1) + bytes.fromhex("00 0f 81"), bytes([1] * 12)),
                            (struct.pack("<HH", 4, 2) + bytes.fromhex("00 0f c0"), bytes([1] * 8))):
        require(decode_graph(stream, "packed")[2] == pixels, "shared packed copy paths")
        checks += 1
    for stream, encoding in ((struct.pack("<HH", 4, 1) + b"\x00", "packed"),
                              (struct.pack("<HH", 4, 1) + b"\x80", "packed"),
                              (struct.pack("<HH", 4, 1) + b"\xc0", "packed"),
                              (struct.pack("<HH", 4, 1) + b"\x10\x00", "packed"),
                              (struct.pack("<HH", 4, 1) + b"\x00\x00\x00", "packed"),
                              (resource(4, 1, b"\x00"), "unknown")):
        try:
            decode_graph(stream, encoding)
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid packed graphics accepted")
    for background in range(16):
        for foreground in range(8):
            canvas = bytearray([background] * 5120)
            overlay_portrait(canvas, 64, 80, bytes([foreground] * 5120), 0, 0)
            require(all(v == (background & 8) + foreground for v in canvas),
                    "portrait preserves background plane8")
            checks += 1
    print("PASS original background self-test: %d assertions" % checks)


def extract(root, evidence, output):
    main = (root / "MAIN.EXE").read_bytes()
    graph = (root / "GRAPH2.DAT").read_bytes()
    require(sha(main) == _palette._portraits.MAIN_SHA and sha(graph) == GRAPH2_SHA,
            "original source identity mismatch")
    anchors = (
        (0x271f5, "8d 1e a4 09 90 0e e8 b6 ed a3 d8 03"),
        (0x26572, "2b c0 99 bb 01 00 9a 5d 5b 00 00"),
        (0x15bc1, "c7 06 b4 bd 00 00"),
        (0x10fbb, "b8 76 0e a3 64 8a b8 01 00 a3 62 8a"),
        (0x10c43, "d1 e8 d1 e8 03 c2 8b f8 83 c3 03 d1 eb d1 eb"),
        (0x10cb3, "40 8b f7 2b f0 83 e1 0f 41"),
        (0x10d83, "83 c0 10 8b d8 d1 e0 d1 e0 03 c3 d1 e0"),
        (0x10fa5, "b8 a0 00 03 f8"),
        (0x10e6a, "0a 0f c5 0e da 0e e7 0e f1 0e 06 0f"),
        (0x10eb1, "2c 08 d0 e8 d0 e8 50"),
    )
    for address, text in anchors:
        expected = bytes.fromhex(text)
        require(main[address - 0xae00:address - 0xae00 + len(expected)] == expected,
                "MAIN graphics anchor mismatch at %x" % address)
    require(main[0x3d350 + 0x9a4:0x3d350 + 0x9a4 + 13] == b"C:GRAPH2.DAT\0",
            "frontend graphics path mismatch")
    require(struct.unpack_from(">II", graph) == (8, 1629), "GRAPH2 record boundaries mismatch")
    width, height, pixels, stats = decode_graph(graph[1629:])
    require((width, height) == (640, 400), "selection background dimensions mismatch")
    manifest = json.loads((evidence / "palette-manifest.json").read_text(encoding="utf-8"))
    require(manifest["mainSha256"] == sha(main), "palette source identity mismatch")
    table = main[0x475fc:0x475fc + 48]
    expected_palettes = {mode: _palette.table_to_dac(table, inverted) for mode, inverted in
                         (("NORMAL", False), ("INVERTED", True))}
    require(manifest["dac6"] == {m: [list(c) for c in p] for m, p in expected_palettes.items()},
            "palette values do not match original source table")
    # These are original hit-test/drawing anchors, not arbitrary layout values.
    coordinates = [struct.unpack_from("<HH", main, 0x3d350 + 0xa33c + slot * 4)
                   for slot in range(6)]
    require(coordinates == [(56, 184), (104, 280), (184, 56), (280, 80), (328, 256), (512, 168)],
            "portrait coordinate table mismatch")
    composition = bytearray(pixels)
    for slot in reversed(range(6)):
        portrait = (evidence / ("kao-slot-%d.indices" % slot)).read_bytes()
        planes = (evidence / ("kao-slot-%d.planes" % slot)).read_bytes()
        require(sha(planes) == _palette._portraits.PORTRAIT_SHA[slot] and
                portrait == _palette._portraits.indices(planes), "portrait source pixels mismatch")
        x, y = coordinates[slot]
        overlay_portrait(composition, width, height, portrait, x, y)
    require(not output.resolve().is_relative_to(root.resolve()), "output inside original directory")
    output.mkdir(parents=True, exist_ok=True)
    (output / "selection-background.indices").write_bytes(pixels)
    (output / "selection-composition.indices").write_bytes(composition)
    for mode, palette in manifest["dac6"].items():
        (output / ("selection-background-STATIC-%s.png" % mode)).write_bytes(
            _palette.indexed_png(width, height, pixels, palette, mode))
        (output / ("selection-composition-STATIC-%s.png" % mode)).write_bytes(
            _palette.indexed_png(width, height, composition, palette, mode))
    report = dict(mainSha256=sha(main), graph2Sha256=sha(graph), graph2Record=1,
                  recordOffset=1629, width=width, height=height,
                  backgroundIndicesSha256=sha(pixels), compositionIndicesSha256=sha(composition),
                  commands=stats, portraitCoordinates=coordinates, instructionAnchors=len(anchors),
                  limitations=["Static source composition, NOT original runtime screenshot",
                               "No cursor, labels, prompt, frame or text claimed here",
                               "Palette mode and original display aspect remain conditional"])
    (output / "background-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS static selection background: 640x400; %d commands; exact record consumption; six source-position portraits" % sum(stats.values()))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--original-directory", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--evidence-directory", type=Path, default=Path("Builds/OriginalUiEvidence"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        extract(args.original_directory, args.evidence_directory, args.output)
