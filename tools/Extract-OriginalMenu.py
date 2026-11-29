"""Read-only static original menu frame extraction, never game execution.

Inputs pinned MAIN.EXE and DATA1.LZW record14 only. Produces raw four-plane
frame indices and grayscale diagnostic PNG, not an original runtime screenshot.
No palette, menu text, selection highlight or full-screen background is guessed.
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct
import zlib
from importlib.util import module_from_spec, spec_from_file_location

_spec = spec_from_file_location("original_palette", Path(__file__).with_name("Extract-OriginalPalette.py"))
_palette = module_from_spec(_spec)
_spec.loader.exec_module(_palette)

# Full immutable source identity (kept separately from instruction anchors).
MAIN_SHA = "16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806"
DATA_SHA = "00e9bcbeff65a5978d26c902715d1fc29b0a3f073c45153080e22267376f2572"
MENU_SHA = "dcf2391a8724ed8edb237952bf6723b412f48567fd2adca611408c16e4217001"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def decode(source, size, dictionary):
    # Same LS11 format as portrait extractor, separately bounded to this record.
    require(0 < size <= 16032 and len(dictionary) == 256 and len(set(dictionary)) == 256,
            "invalid UI LS11 dimensions/dictionary")
    if len(source) == size:
        return bytes(source)
    position = 0

    def bit():
        nonlocal position
        require(position < len(source) * 8, "truncated LS11 stream")
        result = (source[position // 8] >> (7 - position % 8)) & 1
        position += 1
        return result

    def code():
        prefix = count = 0
        while True:
            value = bit()
            prefix = prefix * 2 + value
            count += 1
            require(count <= 24, "overlong LS11 code")
            if not value:
                break
        suffix = 0
        for _ in range(count):
            suffix = suffix * 2 + bit()
        return prefix + suffix

    output = bytearray()
    while len(output) < size:
        value = code()
        if value < 256:
            output.append(dictionary[value])
        else:
            distance, length = value - 256, code() + 3
            require(0 < distance <= len(output) and len(output) + length <= size,
                    "invalid LS11 backreference")
            for _ in range(length):
                output.append(output[-distance])
    while position < len(source) * 8:
        require(bit() == 0, "nonzero LS11 trailing padding")
    return bytes(output)


def tile(data):
    """8x8 four-plane bytes interleaved by row, MAIN103d2/102a7/108a6."""
    require(len(data) == 32, "frame tile requires 32 bytes")
    return bytes(sum((1 << plane) if data[y * 4 + plane] & (128 >> x) else 0
                     for plane in range(4)) for y in range(8) for x in range(8))


def compose_frame(tiles, width=256, height=144):
    require(set(tiles) == set(range(8)) and all(len(t) == 64 for t in tiles.values()),
            "expected eight original 8x8 frame pieces")
    require(width >= 16 and width % 8 == 0 and height >= 16, "frame dimensions")
    output = bytearray([7] * (width * height))
    for y in range(height):
        for x in range(width):
            piece = (0 if x < 8 else 2 if x >= width - 8 else 1) if y < 8 else (
                (5 if x < 8 else 7 if x >= width - 8 else 6) if y >= height - 8 else
                (3 if x < 8 else 4 if x >= width - 8 else None))
            if piece is not None:
                # 108a6 repeats vertical patterns relative to absolute Y; all
                # pinned original frame edges start on an 8-pixel boundary.
                output[y * width + x] = tiles[piece][(y % 8) * 8 + x % 8]
    return bytes(output)


def diagnostic_png(width, height, pixels):
    require(len(pixels) == width * height and max(pixels) <= 15, "diagnostic pixels")
    def chunk(kind, payload):
        return struct.pack(">I", len(payload)) + kind + payload + struct.pack(">I", zlib.crc32(kind + payload) & 0xffffffff)
    rows = b"".join(b"\0" + bytes(v * 17 for v in pixels[y * width:(y + 1) * width]) for y in range(height))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 0, 0, 0, 0)) +
            chunk(b"tEXt", b"Warning\0GRAYSCALE STATIC FRAME DIAGNOSTIC - NOT ORIGINAL PALETTE OR SCREENSHOT") +
            chunk(b"IDAT", zlib.compress(rows)) + chunk(b"IEND", b""))


def self_test():
    checks = 0
    for plane in range(4):
        for y in range(8):
            for x in range(8):
                source = bytearray(32)
                source[y * 4 + plane] = 128 >> x
                expected = bytearray(64)
                expected[y * 8 + x] = 1 << plane
                require(tile(source) == expected, "four-plane bit/row ordering")
                checks += 1
    for color in range(16):
        require(tile(bytes([255 if color & (1 << p) else 0 for p in range(4)] * 8)) == bytes([color] * 64),
                "solid four-plane colors")
        checks += 1
    pieces = {p: bytes([p] * 64) for p in range(8)}
    frame = compose_frame(pieces, 32, 24)
    for x, y, expected in ((0, 0, 0), (8, 0, 1), (31, 0, 2), (0, 8, 3),
                           (31, 8, 4), (0, 23, 5), (8, 23, 6), (31, 23, 7), (8, 8, 7)):
        require(frame[y * 32 + x] == expected, "frame source-piece placement/interior")
        checks += 1
    # Nonconstant edges expose transposition and incorrect repeat origin.
    edge = bytes(range(8)) * 8
    varied = compose_frame({p: edge for p in range(8)}, 32, 24)
    require(varied[0:32] == bytes(range(8)) * 4 and varied[8 * 32:8 * 32 + 8] == bytes(range(8)),
            "frame horizontal repeat and row orientation")
    checks += 1
    dictionary = bytes(range(256))
    for source, size, expected in ((b"\0", 2, b"\0\0"), (b"ab", 2, b"ab"),
                                    (bytes.fromhex("7f80c0"), 4, bytes([1] * 4))):
        require(decode(source, size, dictionary) == expected, "LS11 literals/raw/overlap")
        checks += 1
    for action in (lambda: decode(b"", 2, dictionary), lambda: decode(b"\0", 16033, dictionary),
                   lambda: decode(b"\0", 2, bytes(256)), lambda: decode(bytes.fromhex("fe02"), 3, dictionary),
                   lambda: decode(b"\1", 2, dictionary), lambda: tile(bytes(31)),
                   lambda: compose_frame(pieces, 15, 24), lambda: compose_frame({}, 32, 24)):
        try:
            action()
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid UI decoder input accepted")
    print("PASS original menu frame self-test: %d assertions" % checks)


def extract(root, output):
    require(not output.resolve().is_relative_to(root.resolve()), "output inside original directory")
    main, data = (root / "MAIN.EXE").read_bytes(), (root / "DATA1.LZW").read_bytes()
    menu = (root / "MENU.DAT").read_bytes()
    require(sha(main) == MAIN_SHA and sha(data) == DATA_SHA and sha(menu) == MENU_SHA,
            "original source identity mismatch")
    anchors = (
        (0x27080, "b8 90 00 50 2a c0 50 b8 18 00 ba 30 00 bb 20 00"),
        (0x27438, "8d 1e e4 09"),
        (0x2744c, "b8 a0 3e 50 b8 0e 00 50"),
        (0x27459, "a1 86 0c 9a b4 7c 09 2e 8b d0 8b c6 2b db 9a f4 71 09 2e"),
        (0x17752, "8b 46 f0 03 46 ec 2d 03 00 a3 22 8a 8b 46 ec 40 40 a3 20 8a"),
        (0x17395, "b1 07 8b 46 06 d3 e0 05 a0 2c"),
        (0x108ea, "83 c6 04 59 5f 83 c7 50 42 83 e2 07"),
        (0x16a76, "b8 80 02 50 a1 86 0c 9a b4 7c 09 2e 50"),
        (0x271ab, "9a e8 99 00 00"),
        (0x199e8, "8d 1e 36 8c 0e e8 de ff"),
        (0x238cf, "83 c7 10"),
        (0x24325, "85 06 4c a1 75 d2"),
        (0x232ad, "b8 07 01"),
    )
    for address, text in anchors:
        expected = bytes.fromhex(text)
        require(main[address - 0xae00:address - 0xae00 + len(expected)] == expected,
                "MAIN menu instruction anchor mismatch at %x" % address)
    require(main[0x3d350 + 0x9e4:0x3d350 + 0x9e4 + 12] == b"C:DATA1.LZW\0", "UI source path mismatch")
    require(data[:16] == b"LS11" + bytes(12), "UI LS11 header")
    compressed, size, offset = struct.unpack_from(">III", data, 272 + 14 * 12)
    require((compressed, size, offset) == (7922, 16032, 78491), "UI record14 descriptor mismatch")
    decoded = decode(data[offset:offset + compressed], size, data[16:272])
    offsets = (0x2c20, 0x2ca0, 0x2c40, 0x2cc0, 0x2ce0, 0x2c60, 0x2d00, 0x2c80)
    pieces = {i: tile(decoded[start:start + 32]) for i, start in enumerate(offsets)}
    frame = compose_frame(pieces)
    start, end = struct.unpack_from(">HH", menu, 0x38 * 2)
    require((start, end) == (0x8b6, 0x92b), "MENU record38 boundaries")
    rows = menu[start + 2:end].split(b"\0")[:4]
    require([len(r) for r in rows] == [22, 28, 20, 20], "MENU first four byte lengths")
    require(decoded[:480] == bytes([255] * 480), "selected-row XOR source is not all-ones")
    require(decoded[0x280:0x290] == bytes([0xaa, 0x55] * 8), "disabled-item stipple mask changed")
    palette = _palette.table_to_dac(main[0x3d350 + 0x8c36:0x3d350 + 0x8c66])
    output.mkdir(parents=True, exist_ok=True)
    (output / "menu-frame-STATIC-NORMAL.png").write_bytes(_palette.indexed_png(256, 144, frame, palette, "MENU-NORMAL"))
    (output / "menu-ui-record14.decoded").write_bytes(decoded)
    (output / "menu-frame.indices").write_bytes(frame)
    (output / "menu-frame-GRAYSCALE.png").write_bytes(diagnostic_png(256, 144, frame))
    (output / "menu-disabled-stipple.mask").write_bytes(decoded[0x280:0x290])
    report = dict(mainSha256=MAIN_SHA, data1Sha256=DATA_SHA, record=14,
                  recordOffset=offset, decodedBytes=size, decodedSha256=sha(decoded),
                  frameWidth=256, frameHeight=144, frameX=192, frameY=48,
                  frameIndicesSha256=sha(frame), tileSourceOffsets=offsets,
                  textIndentColumns=26, textRightBoundaryColumns=53,
                  disabledStippleMask=list(decoded[0x280:0x290]), anchors=len(anchors),
                  menuSha256=MENU_SHA, rowByteLengths=[len(r) for r in rows], rowY=[64 + 32 * i for i in range(4)],
                  rowTextX=[(26 + (28 - len(r)) // 2) * 8 for r in rows],
                  rowHitX=200, rowHitWidth=240, rowHitHeight=16,
                  selectedOperation="XOR low planes7 using all-ones source; NOT checkerboard stipple",
                  dac6Normal=palette, sourcePaletteDs=0x8c36,
                  limitations=["Static frame only, not full original screenshot", "NORMAL conditional digital palette, not CRT or runtime observation",
                               "No original text glyphs or original full-screen background claimed", "No animation timing or runtime validation"])
    (output / "menu-frame-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS original menu static frame: DATA1 record14, 16032 bytes; 8 source tiles; frame256x144 at192,48; indent26 right53")
    print("Disabled-item stipple mask (NOT selected cursor): " + decoded[0x280:0x290].hex(" "))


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
