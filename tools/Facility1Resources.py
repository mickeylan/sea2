"""Facility1 raw resource prerequisite, not a renderer or gameplay implementation.

export: read ONLY the three pinned originals, write a new standalone package.
verify: read ONLY the local package; no original/save/cache access.
self-test: synthetic bytes only; never opens the originals.
No Unicode decoding, printf substitution, trimming, layout inference or execution.
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct

ROOT = Path("F:/test/DHH2")
OUT = Path("Assets/StreamingAssets/Facility1Resources")
SOURCES = (
    ("MENU.DAT", "dcf2391a8724ed8edb237952bf6723b412f48567fd2adca611408c16e4217001"),
    ("MESSAGE.DAT", "f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8"),
    ("1.PAT", "c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c"),
)
MENU_IDS = (0x0f, 0x0e, 0x0d, 0x0c, 0x0b, 0x0a, 0x2c, 0x2d)
MESSAGE_GROUPS = {
    "service-entry": (0x92, 0x93),
    "gift": (*range(0x141, 0x146), 0x14a, 0x14b),
    # Keep the whole resource window, without claiming the unimplemented 26F2F
    # owner uses each neighbor or inferring its runtime dispatch/parameters.
    "information-resource-window": tuple(range(0x18e, 0x199)),
    "appointment": tuple(range(0x215, 0x21b)),
}
MESSAGE_IDS = tuple(i for group in MESSAGE_GROUPS.values() for i in group)
MAGIC = b"S2F1RES1"
BANK_NAME = "facility1-resources.bytes"
MANIFEST_NAME = "manifest.json"


def require(ok, message):
    if not ok:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def font_slot(code):
    """Existing verified 1.PAT mapping, fail closed outside supported pages."""
    hi, lo = code >> 8, code & 255
    if hi == 0x82 and 0xa0 <= lo <= 0xf3:
        return ((lo + 0x60) & 255) + 0xeb
    require(hi == 0x81 or (0x92 <= hi <= 0xaf and code <= 0xaf68),
            "unsupported PAT page: %04x" % code)
    if 0x30 <= lo <= 0x39:
        tail = lo - 0x30 + 1
    elif 0x41 <= lo <= 0x5a:
        tail = lo - 0x41 + 11
    elif 0x61 <= lo <= 0x7a:
        tail = lo - 0x61 + 37
    elif 0x80 <= lo <= 0xfd:
        tail = lo - 0x80 + 63
    else:
        raise ValueError("unsupported PAT low byte: %04x" % code)
    return tail if hi == 0x81 else (hi - 0x92) * 188 + 590 + tail


def font_offset(slot):
    require(1 <= slot <= 6086, "PAT slot bounds")
    return 28 * (slot - 1) + 8 * ((slot - 1) // 18)


def codes_in(raw):
    """ASCII/control bytes stay opaque, encoded high-byte pairs map to PAT."""
    codes = set()
    i = 0
    while i < len(raw):
        if raw[i] < 128:
            i += 1
        else:
            require(i + 1 < len(raw) and raw[i + 1] != 0, "truncated glyph pair")
            code = int.from_bytes(raw[i:i + 2], "big")
            font_slot(code)
            codes.add(code)
            i += 2
    return codes


def records_from(menu, message):
    records = []
    for ident in MENU_IDS:
        require(2 * ident + 4 <= len(menu), "MENU pointer bounds")
        pointer = menu[2 * ident:2 * ident + 4]
        start, end = struct.unpack(">HH", pointer)
        require(2 * (max(MENU_IDS) + 2) <= start < end <= len(menu), "MENU span bounds")
        raw = menu[start:end]
        require(len(raw) >= 3 and raw[-1] == 0, "MENU header/terminator")
        records.append((0, ident, start, pointer, raw))
    for ident in MESSAGE_IDS:
        require(2 * ident + 2 <= len(message), "MESSAGE pointer bounds")
        pointer = message[2 * ident:2 * ident + 2]
        start = int.from_bytes(pointer, "big")
        require(2 * (max(MESSAGE_IDS) + 1) <= start < len(message), "MESSAGE span bounds")
        end = message.find(b"\0", start)
        require(end >= start, "MESSAGE missing NUL")
        records.append((1, ident, start, pointer, message[start:end + 1]))
    return records


def build_bank(data):
    require(len(data) == 3 and len(data[2]) == 173112, "three resources/PAT size")
    records = records_from(data[0], data[1])
    bank = bytearray(MAGIC + struct.pack("<HH", len(MENU_IDS), len(MESSAGE_IDS)))
    for (_, digest), source in zip(SOURCES, data):
        bank += bytes.fromhex(digest) + struct.pack("<I", len(source))
    codes = set()
    for kind, ident, start, pointer, raw in records:
        bank += struct.pack("<BHI", kind, ident, start) + pointer
        bank += struct.pack("<I", len(raw)) + raw
        codes.update(codes_in(raw[2:] if kind == 0 else raw))
    bank += struct.pack("<H", len(codes))
    for code in sorted(codes):
        slot = font_slot(code)
        offset = font_offset(slot)
        glyph = data[2][offset:offset + 28]
        require(len(glyph) == 28, "PAT glyph bounds")
        bank += struct.pack("<HHI", code, slot, offset) + glyph
    return bytes(bank)


def inspect_bank(bank):
    """Bounded, canonical bank parser; returns a lossless auditable manifest."""
    pos = 0

    def take(size):
        nonlocal pos
        require(0 <= size <= len(bank) - pos, "truncated bank")
        result = bank[pos:pos + size]
        pos += size
        return result

    def unpack(fmt):
        return struct.unpack(fmt, take(struct.calcsize(fmt)))

    require(take(8) == MAGIC, "bank magic")
    require(unpack("<HH") == (len(MENU_IDS), len(MESSAGE_IDS)), "record counts")
    sources = []
    for name, expected in SOURCES:
        digest = take(32).hex()
        size, = unpack("<I")
        require(digest == expected and size > 0, "source identity metadata")
        sources.append(dict(name=name, sha256=digest, bytes=size))
    require(sources[2]["bytes"] == 173112, "PAT metadata size")
    records, codes = [], set()
    expected_records = [(0, i) for i in MENU_IDS] + [(1, i) for i in MESSAGE_IDS]
    for expected_kind, expected_id in expected_records:
        kind, ident, start = unpack("<BHI")
        require((kind, ident) == (expected_kind, expected_id), "record order/ID")
        pointer = take(4 if kind == 0 else 2)
        size, = unpack("<I")
        raw = take(size)
        source_size = sources[kind]["bytes"]
        require(start == int.from_bytes(pointer[:2], "big"), "pointer/start mismatch")
        require(2 * (ident + (2 if kind == 0 else 1)) <= start
                and start + size <= source_size, "record source bounds")
        require(raw.endswith(b"\0"), "record terminator")
        if kind == 0:
            require(size >= 3 and int.from_bytes(pointer[2:], "big") == start + size,
                    "MENU complete span/header")
        else:
            require(0 not in raw[:-1], "MESSAGE embedded NUL")
        payload = raw[2:] if kind == 0 else raw
        codes.update(codes_in(payload))
        records.append(dict(source=SOURCES[kind][0], id="%04x" % ident,
                            sourceOffset=start, pointerHex=pointer.hex(), bytes=size,
                            sha256=sha(raw), rawHex=raw.hex(),
                            headerHex=raw[:2].hex() if kind == 0 else "",
                            asciiSpaceCount=payload.count(b" "), nulCount=raw.count(0)))
    count, = unpack("<H")
    require(count == len(codes), "glyph coverage count")
    glyphs = []
    for expected_code in sorted(codes):
        code, slot, offset = unpack("<HHI")
        raw = take(28)
        require(code == expected_code and slot == font_slot(code)
                and offset == font_offset(slot), "glyph code/slot/offset")
        require(offset + 28 <= sources[2]["bytes"], "glyph source bounds")
        glyphs.append(dict(code="%04x" % code, slot=slot, sourceOffset=offset,
                           rawHex=raw.hex(), sha256=sha(raw)))
    require(pos == len(bank), "trailing bank bytes")
    return dict(schema="sea2-facility1-raw-v1", bank=BANK_NAME, bankBytes=len(bank),
                bankSha256=sha(bank), sources=sources, records=records, glyphs=glyphs,
                messageGroups={k: ["%04x" % i for i in v] for k, v in MESSAGE_GROUPS.items()},
                limitations=["Resource prerequisite only; no Player/render/input/layout acceptance",
                             "MENU headers, spaces, all span bytes and source NUL retained",
                             "MESSAGE includes its source NUL; no printf/Unicode conversion",
                             "Information 018f..0192 are opaque neighboring resources, not a 26F2F contract",
                             "ASCII/control bytes retained, not replaced with invented PAT glyphs",
                             "PAT glyphs are exact 28-byte MSB-left 16x14 bitmaps; group padding not rendered",
                             "No original execution, save/cache access or sea/minigame helpers"])


def verify(output):
    bank = (output / BANK_NAME).read_bytes()
    manifest = json.loads((output / MANIFEST_NAME).read_text(encoding="utf-8"))
    actual = inspect_bank(bank)
    require(manifest == actual, "manifest/bank identity or content mismatch")
    print("PASS local package: menus=%d messages=%d glyphs=%d bytes=%d SHA256=%s" %
          (len(MENU_IDS), len(MESSAGE_IDS), len(actual["glyphs"]), len(bank), sha(bank)))
    return actual


def export(output):
    workspace = Path(__file__).resolve().parent.parent
    target = output.resolve()
    require(target.is_relative_to(workspace) and not target.is_relative_to(ROOT.resolve()),
            "output must be inside workspace and outside originals")
    # Never silently overwrite an existing package or unrelated files.
    require(not output.exists(), "output already exists; choose a new package directory")
    data = []
    for name, digest in SOURCES:
        path = ROOT / name
        require(not path.is_symlink(), "original resource symlink rejected")
        source = path.read_bytes()
        require(sha(source) == digest, name + " fixed SHA256 mismatch")
        data.append(source)
    bank = build_bank(data)
    manifest = inspect_bank(bank)
    # No write occurs before every source/record/glyph check has succeeded.
    output.mkdir(parents=True)
    (output / BANK_NAME).write_bytes(bank)
    (output / MANIFEST_NAME).write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    verify(output)


def self_test():
    checks = 0

    def check(ok, message):
        nonlocal checks
        require(ok, message)
        checks += 1

    def rejects(action):
        nonlocal checks
        try:
            action()
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid input accepted")

    for code, slot in ((0x8130, 1), (0x8180, 63), (0x82a0, 235),
                       (0x82f3, 318), (0x9230, 591), (0xaf68, 6086)):
        check(font_slot(code) == slot, "font slot vector")
    for slot, offset in ((1, 0), (18, 476), (19, 512), (6086, 173084)):
        check(font_offset(slot) == offset, "font offset vector")
    menu = bytearray(512)
    for ident in sorted(MENU_IDS):
        start = len(menu)
        raw = bytes.fromhex("0802923020200058256400")
        menu += raw
        struct.pack_into(">HH", menu, 2 * ident, start, len(menu))
    message = bytearray(2048)
    for ident in MESSAGE_IDS:
        struct.pack_into(">H", message, 2 * ident, len(message))
        message += bytes.fromhex("202592302025640a00")
    pat = bytes((i * 7 + 3) & 255 for i in range(173112))
    bank = build_bank((menu, message, pat))
    parsed = inspect_bank(bank)
    check(bank == build_bank((menu, message, pat)), "deterministic bank")
    check(len(parsed["records"]) == 34 and len(parsed["glyphs"]) == 1, "coverage")
    for record in parsed["records"]:
        raw = bytes.fromhex(record["rawHex"])
        source = menu if record["source"] == "MENU.DAT" else message
        start = record["sourceOffset"]
        check(raw == source[start:start + record["bytes"]], "exact source span")
        check(raw.endswith(b"\0") and b"  " in raw if record["headerHex"] else raw.endswith(b"\0"),
              "spaces/NUL kept")
    check(parsed["glyphs"][0]["rawHex"] == pat[font_offset(591):font_offset(591) + 28].hex(),
          "exact PAT bytes")
    check(codes_in(b" %d\n\0") == set(), "opaque ASCII/control/printf")
    for code in (0x9130, 0xaf69, 0x817f, 0x82ff):
        rejects(lambda code=code: font_slot(code))
    rejects(lambda: codes_in(b"\x92"))
    rejects(lambda: codes_in(b"\x92\0"))
    rejects(lambda: inspect_bank(bank + b"\0"))
    for cut in (0, 7, 11, 47, 119, 120, len(bank) - 1):
        rejects(lambda cut=cut: inspect_bank(bank[:cut]))
    bad = bytearray(bank)
    bad[12] ^= 1
    rejects(lambda: inspect_bank(bytes(bad)))
    bad = bytearray(menu)
    struct.pack_into(">HH", bad, 2 * MENU_IDS[0], 20, 21)
    rejects(lambda: records_from(bad, message))
    print("PASS facility1 synthetic self-test: %d assertions; no originals opened" % checks)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("export", "verify", "self-test"))
    parser.add_argument("--output", type=Path, default=OUT)
    args = parser.parse_args()
    if args.action == "export":
        export(args.output)
    elif args.action == "verify":
        verify(args.output)
    else:
        self_test()
