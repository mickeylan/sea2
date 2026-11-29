"""Check the rebuilt Player's static selection slice, not original-game fidelity.

Standard-library PNG reader restricted to 8-bit, non-interlaced RGB/RGBA/indexed
images. Verifies CRCs and every screen pixel, with deliberate negative controls.
"""
import argparse
from hashlib import sha256
from pathlib import Path
import struct
import zlib

SOURCE_SHA = "c0c92b594797f43912f40140487214d726359200743aab401d4a7ea1c639e300"
CURSOR_SHA = "ec5b1fecbc5161c72218b1f67afdfec0dd42ae6cc4b584a8c2464977e6f1f870"
POSITIONS = ((56, 184), (104, 280), (184, 56), (280, 80), (328, 256), (512, 168))
# MAIN a2ac NORMAL palette index4, independently pinned by cursor extractor.
CURSOR_RGB = bytes((0, 162, 97))


def require(condition, message):
    if not condition:
        raise AssertionError(message)


def paeth(a, b, c):
    p = a + b - c
    distances = (abs(p - a), abs(p - b), abs(p - c))
    return (a, b, c)[distances.index(min(distances))]


def read_png(data):
    require(data[:8] == b"\x89PNG\r\n\x1a\n", "PNG signature")
    offset, compressed, palette, header = 8, bytearray(), None, None
    ended = False
    while offset < len(data):
        require(offset + 12 <= len(data), "truncated PNG chunk")
        size = struct.unpack_from(">I", data, offset)[0]
        kind = data[offset + 4:offset + 8]
        payload = data[offset + 8:offset + 8 + size]
        require(len(payload) == size and offset + size + 12 <= len(data), "truncated PNG payload")
        require(zlib.crc32(kind + payload) & 0xffffffff ==
                struct.unpack_from(">I", data, offset + 8 + size)[0], "PNG CRC")
        if kind == b"IHDR":
            require(header is None and offset == 8 and size == 13, "PNG header")
            header = struct.unpack(">IIBBBBB", payload)
        elif kind == b"PLTE":
            palette = payload
        elif kind == b"IDAT":
            compressed.extend(payload)
        elif kind == b"IEND":
            ended = True
            offset += size + 12
            break
        offset += size + 12
    require(ended and offset == len(data) and header is not None, "PNG end")
    width, height, depth, kind, compression, filtering, interlace = header
    require(width > 0 and height > 0 and depth == 8 and kind in (2, 3, 6)
            and (compression, filtering, interlace) == (0, 0, 0), "unsupported PNG mode")
    bpp = {2: 3, 3: 1, 6: 4}[kind]
    stride = width * bpp
    rows = zlib.decompress(compressed)
    require(len(rows) == height * (stride + 1), "PNG scanline dimensions")
    previous = bytearray(stride)
    rgb = bytearray()
    for y in range(height):
        start = y * (stride + 1)
        filter_kind = rows[start]
        require(filter_kind <= 4, "PNG filter")
        row = bytearray(rows[start + 1:start + 1 + stride])
        for i in range(stride):
            left = row[i - bpp] if i >= bpp else 0
            up = previous[i]
            upper_left = previous[i - bpp] if i >= bpp else 0
            predictor = (0, left, up, (left + up) // 2, paeth(left, up, upper_left))[filter_kind]
            row[i] = (row[i] + predictor) & 255
        for x in range(width):
            pixel = row[x * bpp:(x + 1) * bpp]
            if kind == 3:
                index = pixel[0] * 3
                require(palette is not None and index + 3 <= len(palette), "PNG palette index")
                rgb.extend(palette[index:index + 3])
            else:
                if kind == 6:
                    require(pixel[3] == 255, "screen/resource alpha must be opaque")
                rgb.extend(pixel[:3])
        previous = row
    return width, height, bytes(rgb)


def mismatches(source, screen, scale):
    width, height, pixels = source
    sw, sh, actual = screen
    require((sw, sh) == (width * scale, height * scale), "screen must be exact integer expansion")
    return sum(actual[(y * sw + x) * 3:(y * sw + x + 1) * 3] !=
               pixels[((y // scale) * width + x // scale) * 3:((y // scale) * width + x // scale + 1) * 3]
               for y in range(sh) for x in range(sw))


def selected_source(original, slot):
    require(original[:2] == (640, 400) and 0 <= slot < 6, "selection expected image/slot")
    rgb = bytearray(original[2])
    x, y = POSITIONS[slot]
    # Independent closed rectangular band, not loading/replaying the runtime
    # cursor mask. All pixels, including transparent center, stay checked.
    for py in range(y - 5, y + 86):
        for px in range(x - 5, x + 70):
            if x - 1 <= px <= x + 65 and y - 1 <= py <= y + 81:
                continue
            start = (py * 640 + px) * 3
            rgb[start:start + 3] = CURSOR_RGB
    return 640, 400, bytes(rgb)


def self_test():
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xffffffff)
    def png(raw, kind, palette=b""):
        return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", 2, 2, 8, kind, 0, 0, 0))
                + (chunk(b"PLTE", palette) if palette else b"") + chunk(b"IDAT", zlib.compress(raw)) + chunk(b"IEND", b""))
    # Hand-calculated filters of the same two RGB scanlines.
    first, second = bytes([10, 20, 30, 40, 50, 60]), bytes([15, 25, 35, 45, 55, 65])
    filtered_second = (second, bytes([15, 25, 35, 30, 30, 30]), bytes([5] * 6),
                       bytes([10, 15, 20, 18, 18, 18]), bytes([5] * 6))
    for mode in range(5):
        require(read_png(png(b"\0" + first + bytes([mode]) + filtered_second[mode], 2)) ==
                (2, 2, first + second), "hand-calculated PNG filter %d" % mode)
    colors = bytes([10, 20, 30, 40, 50, 60])
    expected = (2, 2, colors * 2)
    require(read_png(png(bytes([0, 0, 1, 0, 0, 1]), 3, colors)) == expected, "indexed RGB conversion")
    require(read_png(png(bytes([0, 10, 20, 30, 255, 40, 50, 60, 255] * 2), 6)) == expected,
            "RGBA conversion")
    require(mismatches((1, 1, colors[:3]), (2, 2, colors[:3] * 4), 2) == 0, "exact scale")
    require(mismatches((1, 1, colors[:3]), (2, 2, bytes([11, 20, 30]) + colors[:3] * 3), 2) == 1,
            "reject one altered pixel")
    try:
        read_png(png(b"\0" + first + b"\0" + second, 2)[:-1] + b"x")
    except AssertionError:
        pass
    else:
        raise AssertionError("accepted damaged PNG CRC")
    empty = (640, 400, bytes(640 * 400 * 3))
    selected = selected_source(empty, 0)
    require(mismatches(empty, selected, 1) == 1264, "only1264 original outline pixels change")
    require(selected[2][(184 * 640 + 56) * 3:(184 * 640 + 56) * 3 + 3] == bytes(3), "portrait interior preserved")
    require(selected[2][(179 * 640 + 51) * 3:(179 * 640 + 51) * 3 + 3] == CURSOR_RGB, "outer corner included")
    require(mismatches(selected, selected_source(empty, 1), 1) == 2528, "wrong selected slot rejected")
    print("PASS selection pixel checker: 14 assertions; altered-pixel/CRC and wrong-slot controls; no pixels excluded")


def check(source, screen, selected=0):
    data = source.read_bytes()
    require(sha256(data).hexdigest() == SOURCE_SHA, "embedded source identity changed")
    cursor = Path("Assets/Resources/OriginalUi/SelectionCursor.bytes")
    require(sha256(cursor.read_bytes()).hexdigest() == CURSOR_SHA, "cursor identity changed")
    require(screen.stat().st_mtime_ns >= max(source.stat().st_mtime_ns, cursor.stat().st_mtime_ns), "stale Player screenshot")
    original, actual = read_png(data), read_png(screen.read_bytes())
    require(original[:2] == (640, 400) and actual[:2] == (1280, 800), "selection dimensions")
    count = mismatches(selected_source(original, selected), actual, 2)
    require(count == 0, "%d / 1024000 screen pixels differ from the static slice" % count)
    print("PASS Player selection%d: 1024000 RGB pixels match source+instruction-derived outline at2x; 0 differences; NOT original runtime verification" % selected)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--source", type=Path, default=Path("Assets/Resources/OriginalUi/Selection.bytes"))
    parser.add_argument("--screen", type=Path, default=Path("Builds/Validation/characters.png"))
    parser.add_argument("--selected", type=int, choices=range(6), default=0)
    parser.add_argument("--all-selections", action="store_true", help="check six fresh selection0..5.png beside --screen")
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        check(args.source, args.screen, args.selected)
        if args.all_selections:
            for slot in range(6):
                check(args.source, args.screen.with_name("selection%d.png" % slot), slot)
