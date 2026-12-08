"""Independent local facility1 package check; never opens any original resource.

Normal verification REQUIRES a trusted, separately recorded package SHA256.
--self-test creates only in-memory synthetic fixtures, not a real resource pack.
"""
import argparse
import copy
import hashlib
import importlib.util
import json
from pathlib import Path
import struct

MENU_IDS = (15, 14, 13, 12, 11, 10, 44, 45)
MESSAGE_IDS = (0x92, 0x93, *range(0x141, 0x146), 0x14a, 0x14b,
               *range(0x18e, 0x199), *range(0x215, 0x21b))
IDENTITIES = (
    ("MENU.DAT", "dcf2391a8724ed8edb237952bf6723b412f48567fd2adca611408c16e4217001"),
    ("MESSAGE.DAT", "f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8"),
    ("1.PAT", "c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c"),
)


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def check(ok, text):
    if not ok:
        raise ValueError(text)


def mapping(code):
    page, low = divmod(code, 256)
    if page == 0x82 and 160 <= low <= 243:
        slot = low - 160 + 235
    else:
        ranges = ((48, 57, 1), (65, 90, 11), (97, 122, 37), (128, 253, 63))
        matches = [low - first + base for first, last, base in ranges if first <= low <= last]
        check(len(matches) == 1, "unsupported glyph low byte")
        check(page == 129 or 146 <= page <= 175 and code <= 0xaf68, "unsupported glyph page")
        slot = matches[0] + (0 if page == 129 else (page - 146) * 188 + 590)
    group, index = divmod(slot - 1, 18)
    return slot, group * 512 + index * 28


def validate(bank, manifest, trusted_sha):
    check(len(trusted_sha) == 64 and sha(bank) == trusted_sha, "trusted package SHA256 mismatch")
    check(manifest["schema"] == "sea2-facility1-raw-v1", "manifest schema")
    check(manifest["bank"] == "facility1-resources.bytes" and manifest["bankBytes"] == len(bank)
          and manifest["bankSha256"] == trusted_sha, "manifest package identity")
    check(len(manifest["sources"]) == 3, "source count")
    rebuilt = bytearray(b"S2F1RES1" + struct.pack("<HH", 8, 26))
    sizes = []
    for entry, (name, digest) in zip(manifest["sources"], IDENTITIES):
        check((entry["name"], entry["sha256"]) == (name, digest) and entry["bytes"] > 0,
              "pinned source metadata")
        sizes.append(entry["bytes"])
        rebuilt += bytes.fromhex(digest) + struct.pack("<I", entry["bytes"])
    check(sizes[2] == 173112, "PAT source size")
    expected = [(0, i) for i in MENU_IDS] + [(1, i) for i in MESSAGE_IDS]
    check(len(manifest["records"]) == len(expected), "record count")
    codes = set()
    for record, (kind, ident) in zip(manifest["records"], expected):
        check(record["source"] == IDENTITIES[kind][0] and record["id"] == "%04x" % ident,
              "record identity/order")
        raw = bytes.fromhex(record["rawHex"])
        pointer = bytes.fromhex(record["pointerHex"])
        offset, size = record["sourceOffset"], record["bytes"]
        check(size == len(raw) and sha(raw) == record["sha256"], "record bytes/hash")
        check(len(pointer) == (4 if kind == 0 else 2) and int.from_bytes(pointer[:2], "big") == offset,
              "record pointer")
        check(offset >= 2 * (max(MENU_IDS) + 2 if kind == 0 else max(MESSAGE_IDS) + 1)
              and offset + size <= sizes[kind], "source span bounds")
        check(raw.endswith(b"\0") and record["nulCount"] == raw.count(0), "source NUL")
        if kind == 0:
            check(size >= 3 and record["headerHex"] == raw[:2].hex()
                  and int.from_bytes(pointer[2:], "big") == offset + size, "full MENU span/header")
            payload = raw[2:]
        else:
            check(record["headerHex"] == "" and 0 not in raw[:-1], "MESSAGE terminator/header")
            payload = raw
        check(record["asciiSpaceCount"] == payload.count(b" "), "original spaces")
        cursor = 0
        while cursor < len(payload):
            if payload[cursor] < 128:
                cursor += 1
            else:
                check(cursor + 1 < len(payload) and payload[cursor + 1] != 0, "glyph pair bounds")
                code = payload[cursor] * 256 + payload[cursor + 1]
                mapping(code)
                codes.add(code)
                cursor += 2
        rebuilt += struct.pack("<BHI", kind, ident, offset) + pointer + struct.pack("<I", size) + raw
    check(len(manifest["glyphs"]) == len(codes), "complete PAT coverage")
    rebuilt += struct.pack("<H", len(codes))
    for glyph, code in zip(manifest["glyphs"], sorted(codes)):
        slot, offset = mapping(code)
        raw = bytes.fromhex(glyph["rawHex"])
        check((glyph["code"], glyph["slot"], glyph["sourceOffset"]) == ("%04x" % code, slot, offset),
              "PAT code/slot/offset")
        check(len(raw) == 28 and sha(raw) == glyph["sha256"] and offset + 28 <= sizes[2], "PAT bytes/hash")
        rebuilt += struct.pack("<HHI", code, slot, offset) + raw
    check(bytes(rebuilt) == bank, "independent reconstruction differs/trailing bytes")
    return len(expected), len(codes)


def self_test():
    # Import is confined to this synthetic test. Production validate() does not
    # import the exporter or depend on its parser/mapping implementation.
    spec = importlib.util.spec_from_file_location("facility", Path(__file__).with_name("Facility1Resources.py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    menu = bytearray(512)
    for ident in sorted(MENU_IDS):
        start = len(menu)
        menu += bytes.fromhex("0804923020200082a000")
        struct.pack_into(">HH", menu, ident * 2, start, len(menu))
    message = bytearray(2048)
    for ident in MESSAGE_IDS:
        struct.pack_into(">H", message, ident * 2, len(message))
        message += bytes.fromhex("259230202025640a00")
    pat = bytes((i * 11 + 7) % 256 for i in range(173112))
    bank = module.build_bank((menu, message, pat))
    manifest = module.inspect_bank(bank)
    digest = sha(bank)
    check(validate(bank, manifest, digest) == (34, 2), "synthetic positive")
    count = 1
    mutations = (
        lambda m: m["records"][0].update(headerHex="0000"),
        lambda m: m["records"][0].update(asciiSpaceCount=0),
        lambda m: m["records"][0].update(nulCount=0),
        lambda m: m["records"][0].update(pointerHex="00000000"),
        lambda m: m["records"][0].update(id="0000"),
        lambda m: m["records"][0].update(rawHex=m["records"][0]["rawHex"][:-2]),
        lambda m: m["glyphs"][0].update(slot=0),
        lambda m: m["glyphs"][0].update(sourceOffset=0),
        lambda m: m["glyphs"][0].update(rawHex="00" * 28),
        lambda m: m["glyphs"].pop(),
        lambda m: m["sources"][0].update(sha256="00" * 32),
        lambda m: m.update(bankSha256="00" * 32),
    )
    actions = []
    for mutate in mutations:
        bad = copy.deepcopy(manifest)
        mutate(bad)
        actions.append(lambda bad=bad: validate(bank, bad, digest))
    actions.extend((lambda: validate(bank + b"\0", manifest, digest),
                    lambda: validate(bank[:-1], manifest, digest),
                    lambda: validate(bank, manifest, "00" * 32)))
    for action in actions:
        try:
            action()
        except ValueError:
            count += 1
        else:
            raise AssertionError("corrupt package accepted")
    print("PASS independent facility1 validator: %d assertions; synthetic only, no originals opened" % count)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--package", type=Path, default=Path("Assets/StreamingAssets/Facility1Resources"))
    parser.add_argument("--expected-sha")
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        if not args.expected_sha:
            parser.error("--expected-sha requires a separately trusted package digest")
        raw = (args.package / "facility1-resources.bytes").read_bytes()
        info = json.loads((args.package / "manifest.json").read_text(encoding="utf-8"))
        records, glyphs = validate(raw, info, args.expected_sha)
        print("PASS independent local package: records=%d glyphs=%d SHA256=%s" % (records, glyphs, sha(raw)))
