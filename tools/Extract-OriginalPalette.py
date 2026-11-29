"""Extract the statically linked selection palette; never execute game code.

Produces explicitly conditional NORMAL and INVERTED portrait previews, not game
screenshots. The default runtime mode, intervening writers and analog monitor
response are not established. Inputs: only MAIN.EXE and previously decoded local
portrait indices. Standard library only; no original saves or directory scans.
"""
import argparse
import json
from pathlib import Path
import struct
import zlib

from importlib.util import module_from_spec, spec_from_file_location

# Load the adjacent project's own pure extraction functions, without its CLI.
_spec = spec_from_file_location("original_portraits", Path(__file__).with_name("Extract-OriginalPortraits.py"))
_portraits = module_from_spec(_spec)
_spec.loader.exec_module(_portraits)
require, sha = _portraits.require, _portraits.sha


def packed_to_dac(packed):
    """0x1160a: packed word has G,R,B nibbles; port 3c9 receives R,G,B."""
    return ((packed & 0xf0) >> 2, ((packed >> 8) & 15) << 2, (packed & 15) << 2)


def table_to_dac(data, inverted=False):
    """0x19918: source triples are B,R,G; nonzero c2d6 selects 15-value."""
    require(len(data) == 48 and max(data) <= 15, "expected 16 B,R,G nibble triples")
    output = []
    for offset in range(0, 48, 3):
        blue, red, green = data[offset:offset + 3]
        if inverted:
            blue, red, green = 15 - blue, 15 - red, 15 - green
        output.append(packed_to_dac((green << 8) | (red << 4) | blue))
    return output


def dac_to_rgb(dac):
    # Explicit linear digital visualization of 6-bit DAC, not measured CRT RGB.
    return tuple((component * 255 + 31) // 63 for component in dac)


def indexed_png(width, height, pixels, dac, mode):
    require(width > 0 and height > 0 and len(pixels) == width * height,
            "PNG dimensions mismatch")
    require(len(dac) == 16 and all(len(c) == 3 and all(0 <= v <= 63 for v in c) for c in dac),
            "expected 16 DAC triples")
    require(max(pixels) < len(dac), "palette index outside table")
    def chunk(kind, data):
        return (struct.pack(">I", len(data)) + kind + data +
                struct.pack(">I", zlib.crc32(kind + data) & 0xffffffff))
    rows = b"".join(b"\0" + pixels[y * width:(y + 1) * width] for y in range(height))
    palette = bytes(component for color in dac for component in dac_to_rgb(color))
    return (b"\x89PNG\r\n\x1a\n" +
            chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 3, 0, 0, 0)) +
            chunk(b"PLTE", palette) +
            chunk(b"tEXt", ("Warning\0STATIC " + mode + " PALETTE PREVIEW - NOT GAME SCREENSHOT").encode("ascii")) +
            chunk(b"IDAT", zlib.compress(rows)) + chunk(b"IEND", b""))


def self_test():
    checks = 0
    # Exhaustive packed word against independent component arithmetic.
    for red in range(16):
        for green in range(16):
            for blue in range(16):
                source = bytes([blue, red, green] * 16)
                normal = table_to_dac(source)[0]
                inverse = table_to_dac(source, True)[0]
                require(normal == (4 * red, 4 * green, 4 * blue), "normal channel order")
                require(inverse == (60 - 4 * red, 60 - 4 * green, 60 - 4 * blue),
                        "inverted channel order")
                checks += 2
    require(dac_to_rgb((0, 60, 63)) == (0, 243, 255), "DAC normalization endpoints")
    checks += 1
    palette = table_to_dac(bytes([13, 0, 4] * 16))
    image = indexed_png(2, 1, bytes([0, 7]), palette, "NORMAL")
    require(struct.unpack_from(">IIBBBBB", image, 16) == (2, 1, 8, 3, 0, 0, 0), "indexed PNG IHDR")
    checks += 1
    offset, rows, colors = 8, None, None
    while offset < len(image):
        length = struct.unpack_from(">I", image, offset)[0]
        kind, data = image[offset + 4:offset + 8], image[offset + 8:offset + 8 + length]
        require(struct.unpack_from(">I", image, offset + 8 + length)[0] ==
                zlib.crc32(kind + data) & 0xffffffff, "PNG CRC")
        checks += 1
        if kind == b"PLTE":
            colors = data
        if kind == b"IDAT":
            rows = zlib.decompress(data)
        offset += 12 + length
    require(offset == len(image) and rows == b"\0\0\x07", "unchanged PNG indices")
    require(colors == bytes([0, 65, 210] * 16), "PNG palette channel conversion")
    checks += 2
    for action in (
        lambda: table_to_dac(bytes(47)),
        lambda: table_to_dac(bytes([16] * 48)),
        lambda: indexed_png(1, 1, bytes([16]), palette, "TEST"),
        lambda: indexed_png(1, 2, bytes(1), palette, "TEST"),
        lambda: indexed_png(1, 1, bytes(1), [(64, 0, 0)] * 16, "TEST"),
    ):
        try:
            action()
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid palette/PNG input accepted")
    print("PASS palette self-test: %d assertions (all 4096 component combinations, both modes)" % checks)


def extract(root, indices_directory, output):
    main = (root / "MAIN.EXE").read_bytes()
    require(sha(main) == _portraits.MAIN_SHA, "MAIN source hash mismatch")
    anchors = (
        (0x26581, "8d 1e ac a2 9a ce 99 00 00"),
        (0x199d2, "80 3e ea 03 00 75 0b"),
        (0x199d9, "8b 5e fe 0e e8 38 ff"),
        (0x19943, "80 7e ff 30 72 e2"),
        (0x19957, "80 3e d6 c2 00 74 24"),
        (0x19982, "8a 64 02 2a c0 8b f8 b1 04 8a 44 01 2a e4 d3 e0 0b f8 8a 04 2a e4"),
        (0x19998, "0b f8 83 c6 03 57 8a 46 ff 2a e4 50 90 0e e8 61 7c"),
        (0x199ab, "fe 46 ff 80 7e ff 10 72 a3"),
        (0x11614, "8b 46 06 83 e0 0f ba c8 03 ee"),
        (0x11622, "8b 46 08 8a d8 24 f0 d0 e8 d0 e8 ba c9 03 ee"),
        (0x11635, "8a c4 24 0f d0 e0 d0 e0 ba c9 03 ee"),
        (0x11645, "8a c3 24 0f d0 e0 d0 e0 ba c9 03 ee"),
    )
    for address, text in anchors:
        expected = bytes.fromhex(text)
        require(main[address - 0xae00:address - 0xae00 + len(expected)] == expected,
                "MAIN palette anchor mismatch at %x" % address)
    table = main[0x475fc:0x475fc + 48]
    palettes = {mode: table_to_dac(table, inverted) for mode, inverted in
                (("NORMAL", False), ("INVERTED", True))}
    source_manifest = json.loads((indices_directory / "manifest.json").read_text(encoding="utf-8"))
    require(source_manifest["mainSha256"] == _portraits.MAIN_SHA and
            source_manifest["kaoSha256"] == _portraits.KAO_SHA, "portrait source identity mismatch")
    require(len(source_manifest["records"]) == 6, "expected six portrait records")
    images = []
    for slot in range(6):
        record = source_manifest["records"][slot]
        pixels = (indices_directory / ("kao-slot-%d.indices" % slot)).read_bytes()
        require(record["slot"] == slot and len(pixels) == 5120 and max(pixels) <= 7 and
                sha(pixels) == record["indicesSha256"], "portrait indices mismatch")
        images.append(pixels)
    require(not output.resolve().is_relative_to(root.resolve()), "output inside original directory")
    output.mkdir(parents=True, exist_ok=True)
    files = []
    for mode, palette in palettes.items():
        for slot, pixels in enumerate(images):
            name = "kao-slot-%d-STATIC-%s.png" % (slot, mode)
            png = indexed_png(64, 80, pixels, palette, mode)
            (output / name).write_bytes(png)
            files.append(dict(file=name, sha256=sha(png), mode=mode, slot=slot))
    manifest = dict(mainSha256=_portraits.MAIN_SHA, sourceTableFileOffset=0x475fc,
                    sourceTableDsOffset=0xa2ac, sourceTableBytes=list(table),
                    sourceComponentOrder="B,R,G", dacComponentOrder="R,G,B",
                    dac6=palettes, rgb8={m: [dac_to_rgb(c) for c in p] for m, p in palettes.items()},
                    rgbVisualization="linear nearest integer: (DAC6 * 255 + 31) // 63; not CRT measurement",
                    branch="c2d6 == 0 NORMAL; nonzero INVERTED (15-component before shift)",
                    entryGuard="199ce skips updates when DS:03ea is nonzero; default state not established",
                    evidenceAnchors=len(anchors),
                    limitations=["Static conditional palette application, not original game screenshots",
                                 "Runtime mode, guard and intervening/asynchronous palette writers not closed",
                                 "No full-screen layout, display aspect or monitor response established"],
                    files=files)
    (output / "palette-manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print("PASS static palette extraction: 12 MAIN anchors; 16 source entries; 6 portraits x 2 conditional modes")
    print("Output: " + str(output))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--original-directory", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--indices-directory", type=Path, default=Path("Builds/OriginalUiEvidence"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        extract(args.original_directory, args.indices_directory, args.output)
