"""Read-only extraction of six source-backed KAO portraits, never game execution.

Python standard library only. PNGs are explicitly grayscale diagnostics, NOT the
original palette or full UI. Production output is uncolored 0..7 index bytes.
Codec reference: delivered dhh2/og-lzw.py; display anchors: MAIN 17cdd,
1047c, 1012e, 26532. Only MAIN.EXE and KAO.LZW are admitted inputs.
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct
import zlib

MAIN_SHA = "16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806"
KAO_SHA = "ffd3fb6660f92fef089861aa42bc7c2a4a50370cb27017f3cd2149361580ef87"
PORTRAIT_SHA = (
    "3dbb9fbed4be243b4b099d3b1de8946680eb474ad9e232d881fb883a0bc68003",
    "95696032d224f64fbf7180b027783ec51bbe2a3c746e39470ed588469dedaa46",
    "9234e04fa512de9f3c3992d87a5feec2358639aeeed70ea6098f3a91ccb96022",
    "3cdd535c8530f1a6c5d8dff3d5e49a993040ef0b8de8efed34e903ec27a0e247",
    "1cd0801e33c6410ced8bfe4e6b113181ab42c4c2354254338576e3473c99ca37",
    "43e6d22fb9e95e2d1bf6e1c3655db830abde53fb2c847da0080abe45169423e4",
)


def require(ok, message):
    if not ok:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def decode(source, size, dictionary):
    require(0 < size <= 1920, "portrait output size outside proven bound")
    require(len(dictionary) == 256 and len(set(dictionary)) == 256,
            "invalid LS dictionary")
    if len(source) == size:
        return bytes(source)
    bit_offset = 0

    def bit():
        nonlocal bit_offset
        require(bit_offset < len(source) * 8, "truncated bitstream")
        value = (source[bit_offset // 8] >> (7 - bit_offset % 8)) & 1
        bit_offset += 1
        return value

    def code():
        prefix = count = 0
        while True:
            value = bit()
            prefix = prefix * 2 + value
            count += 1
            require(count <= 24, "overlong code")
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
            require(0 < distance <= len(output), "invalid backreference")
            require(len(output) + length <= size, "output overrun")
            for _ in range(length):
                output.append(output[-distance])
    while bit_offset < len(source) * 8:
        require(bit() == 0, "nonzero trailing padding")
    return bytes(output)


def indices(planes, width=64, height=80):
    require(width > 0 and width % 8 == 0 and height > 0, "invalid dimensions")
    require(len(planes) == width * height * 3 // 8, "plane length mismatch")
    output = bytearray(width * height)
    for y in range(height):
        for column in range(width // 8):
            offset = (y * (width // 8) + column) * 3
            for x in range(8):
                mask = 128 >> x
                output[y * width + column * 8 + x] = sum(
                    (1 << plane) if planes[offset + plane] & mask else 0
                    for plane in range(3))
    return bytes(output)


def grayscale_png(width, height, pixels):
    """Diagnostic index-order view: index 0 black, 7 white; not original RGB."""
    require(len(pixels) == width * height, "PNG dimensions mismatch")
    def chunk(kind, data):
        return (struct.pack(">I", len(data)) + kind + data +
                struct.pack(">I", zlib.crc32(kind + data) & 0xffffffff))
    rows = b"".join(b"\0" + bytes(v * 255 // 7 for v in pixels[y * width:(y + 1) * width])
                    for y in range(height))
    return (b"\x89PNG\r\n\x1a\n" +
            chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 0, 0, 0, 0)) +
            chunk(b"tEXt", b"Warning\0GRAYSCALE DIAGNOSTIC ONLY - ORIGINAL PALETTE UNKNOWN") +
            chunk(b"IDAT", zlib.compress(rows)) + chunk(b"IEND", b""))


def self_test():
    count = 0
    for color in range(8):
        p = bytes(255 if color & (1 << n) else 0 for n in range(3))
        require(indices(p, 8, 1) == bytes([color] * 8), "plane significance")
        count += 1
    for x in range(8):
        for plane in range(3):
            p = bytearray(3)
            p[plane] = 128 >> x
            expected = bytearray(8)
            expected[x] = 1 << plane
            require(indices(p, 8, 1) == expected, "MSB-first pixel position")
            count += 1
    require(indices(bytes([128, 0, 0, 0, 128, 0]), 8, 2) ==
            bytes([1] + [0] * 7 + [2] + [0] * 7), "row stride")
    count += 1
    dictionary = bytes(range(256))
    require(decode(b"\0", 2, dictionary) == b"\0\0", "literal bitcodes")
    count += 1
    require(decode(b"\x12\x34", 2, dictionary) == b"\x12\x34", "raw block")
    count += 1
    require(decode(bytes.fromhex("7f80c0"), 4, dictionary) == bytes([1] * 4),
            "overlapping backreference uses newly written bytes")
    count += 1
    for action in (
        lambda: decode(bytes.fromhex("fe02"), 3, dictionary),
        lambda: decode(bytes.fromhex("7f80c0"), 2, dictionary),
        lambda: decode(b"", 2, dictionary),
        lambda: decode(b"\xff", 2, dictionary),
        lambda: decode(b"\x01", 2, dictionary),
        lambda: decode(b"\0", 1921, dictionary),
        lambda: decode(b"\0", 2, bytes(256)),
        lambda: indices(bytes(3), 7, 1),
        lambda: indices(bytes(2), 8, 1),
        lambda: grayscale_png(2, 2, bytes(3)),
    ):
        try:
            action()
        except ValueError:
            count += 1
        else:
            raise AssertionError("malformed input accepted")
    image = grayscale_png(2, 1, bytes([0, 7]))
    require(image[:8] == b"\x89PNG\r\n\x1a\n", "PNG signature")
    require(struct.unpack_from(">II", image, 16) == (2, 1), "PNG dimensions")
    count += 2
    offset, payload = 8, None
    while offset < len(image):
        size = struct.unpack_from(">I", image, offset)[0]
        kind = image[offset + 4:offset + 8]
        data = image[offset + 8:offset + 8 + size]
        crc = struct.unpack_from(">I", image, offset + 8 + size)[0]
        require(crc == zlib.crc32(kind + data) & 0xffffffff, "PNG chunk CRC")
        count += 1
        if kind == b"IDAT":
            payload = zlib.decompress(data)
        offset += 12 + size
    require(offset == len(image) and payload == b"\0\0\xff", "PNG decoded scanline")
    count += 1
    print("PASS portrait extraction self-test: %d assertions" % count)


def extract(root, output):
    # No directory scan, launcher, dynamic analysis or save access.
    main = (root / "MAIN.EXE").read_bytes()
    data = (root / "KAO.LZW").read_bytes()
    require(sha(main) == MAIN_SHA and sha(data) == KAO_SHA, "source hash mismatch")
    require(data[:16] == b"LS11" + bytes(12), "unexpected KAO header")
    # Ghidra linear coordinates -> immutable original MZ file bytes.
    for address, expected in (
        (0x17cf3, "b8 80 07"), (0x17d20, "b8 50 00 50 b8 08 00"),
        (0x26534, "be 05 00"), (0x26559, "9a dd 7c 00 00"),
        (0x1014b, "3d 8f 01"), (0x1015d, "3d 90 01"),
        (0x10164, "83 c0 28"),
        (0x10490, "b0 01 ee a4 4f d0 e0 ee a4 4f d0 e0 ee a4"),
    ):
        expected = bytes.fromhex(expected)
        offset = address - 0xae00
        require(main[offset:offset + len(expected)] == expected,
                "MAIN drawing anchor mismatch at %x" % address)
    entries, p = [], 272
    while p + 4 <= len(data) and struct.unpack_from(">I", data, p)[0]:
        require(p + 12 <= len(data), "truncated FAT")
        entries.append(struct.unpack_from(">III", data, p))
        p += 12
        require(len(entries) <= 256, "unexpected FAT count")
    require(len(entries) == 256 and p + 4 == entries[0][2], "FAT boundaries")
    portraits = []
    for slot in range(6):
        compressed, size, offset = entries[slot]
        require(size == 1920 and 0 < compressed <= size and
                p + 4 <= offset <= len(data) - compressed, "portrait FAT range")
        planes = decode(data[offset:offset + compressed], size, data[16:272])
        require(sha(planes) == PORTRAIT_SHA[slot], "decoded portrait hash mismatch")
        pixels = indices(planes)
        require(len(pixels) == 5120 and max(pixels) <= 7, "pixel count/index range")
        portraits.append((slot, compressed, offset, planes, pixels))
    # Validate everything before any output. Never write under original root.
    root_resolved, out_resolved = root.resolve(), output.resolve()
    require(not out_resolved.is_relative_to(root_resolved), "output inside original directory")
    output.mkdir(parents=True, exist_ok=True)
    records = []
    for slot, compressed, offset, planes, pixels in portraits:
        stem = "kao-slot-%d" % slot
        (output / (stem + ".planes")).write_bytes(planes)
        (output / (stem + ".indices")).write_bytes(pixels)
        (output / (stem + "-GRAYSCALE.png")).write_bytes(grayscale_png(64, 80, pixels))
        records.append(dict(slot=slot, kaoRecord=slot, compressedBytes=compressed,
                            sourceOffset=offset, decodedSha256=sha(planes),
                            indicesSha256=sha(pixels), width=64, height=80))
    manifest = dict(mainSha256=MAIN_SHA, kaoSha256=KAO_SHA,
                    warning="GRAYSCALE PNGs are diagnostics, NOT original RGB or UI screenshots",
                    codec="delivered static LS dictionary/backreference decoder",
                    pixelLayout="per row: 8 byte-columns; each column has plane 1,2,4; MSB first",
                    blitterLogicalBounds=[640, 400], blitterVramRowBias=40,
                    fullCanvasAndDisplayAspect="not established by these blitter bounds alone",
                    palette="unknown; indices 0..7 only", records=records)
    (output / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print("PASS static extraction: 6 portraits, 11520 decoded bytes, 30720 palette indices; original palette UNKNOWN")
    print("Output: " + str(output))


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
