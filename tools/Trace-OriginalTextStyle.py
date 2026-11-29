"""Audit the bounded original detail-heading foreground chain, statically only.

Inputs are pinned MAIN.EXE/MESSAGE.DAT, never saves or executed programs.
The model below is the four-plane opaque bitmap branch, not a CPU emulator.
F5/F1 are recorded as state writes, not guessed font/shadow effects.
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct

MAIN_SHA = "16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806"
MESSAGE_SHA = "f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8"
DS = 0x3d350


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def foreground(parameter, inverted=False):
    value = (parameter - 0x30) & 255
    if inverted:
        if value < 4:
            value = 0
        elif value < 7:
            value = 4
    return value if value <= 7 else None  # 14450 rejects an out-of-range write.


def opaque_byte(mask, front, back):
    require(0 <= mask <= 255 and 0 <= front < 16 and 0 <= back < 16, "opaque inputs")
    # 10653 patches each plane's immediate and OR/AND opcode, then 106dc
    # takes DH=mask, DL=~mask. Source one selects front, zero selects back.
    planes = []
    for plane in range(4):
        base = 255 if back & (1 << plane) else 0
        planes.append(base | mask if front & (1 << plane) else base & (mask ^ 255))
    return tuple(planes)


def rgb(triple):
    blue, red, green = triple
    return tuple((4 * component * 255 + 31) // 63 for component in (red, green, blue))


def self_test():
    checks = 0
    for value in range(8):
        require(foreground(0x30 + value) == value, "normal C parameter")
        expected = (0, 0, 0, 0, 4, 4, 4, 7)[value]
        require(foreground(0x30 + value, True) == expected, "conditional inverse C remap")
        checks += 2
    for value in (0x00, 0x2f, 0x38, 0xff):
        require(foreground(value) is None, "invalid C leaves old value")
        checks += 1
    # Independent per-pixel reconstruction, all masks/front/back colors.
    for mask in range(256):
        for front in range(16):
            for back in range(16):
                planes = opaque_byte(mask, front, back)
                for bit in range(8):
                    observed = sum(((plane >> bit) & 1) << p for p, plane in enumerate(planes))
                    require(observed == (front if mask & (1 << bit) else back), "opaque pixel")
                checks += 1
    require(opaque_byte(0x80, 6, 7) == (0x7f, 0xff, 0xff, 0), "hand-evaluated first pixel6/rest7")
    require(rgb((6, 15, 10)) == (243, 162, 97) and rgb((13, 15, 14)) == (243, 227, 210), "heading/paper RGB")
    checks += 2
    for invalid in ((256, 6, 7), (0, 16, 7), (-1, 6, 7)):
        try:
            opaque_byte(*invalid)
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid opaque input accepted")
    print("PASS text style self-test:%d assertions;C branches,65536 opaque mask/color cases,hand-evaluated planes/RGB,invalid inputs" % checks)


def audit(root, output):
    require(not output.resolve().is_relative_to(root.resolve()), "output inside originals")
    main = (root / "MAIN.EXE").read_bytes()
    messages = (root / "MESSAGE.DAT").read_bytes()
    require(sha(main) == MAIN_SHA and sha(messages) == MESSAGE_SHA, "MAIN/MESSAGE identity")
    anchors = {
        0x14450: "3d07007703a2278acb",  # C range-checked foreground write.
        0x149cf: "2effa7d449",  # Near WORD jump table, not far entries.
        0x14a5f: "a0288a2ae48bf00bf67503a0268a",
        0x14a6d: "578a0e278a8ae88bf18bd9a11a8a8b161c8a0ee85dfc",
        0x14832: "803e288a011bdb43d1e3d1e3ff9f788a",
        0x14b38: "806efe30803ed6c2007416",
        0x14b85: "8a46fe2c30a2298a",  # F state only, no font effect inferred.
        0x1751c: "8d1e428b900ee877d6",  # Window emits DS8b42 reset.
        0x10662: "8b560eb0ffd0ee720232c02ea2f006b808f0d0ea7203b820d0",
        0x106cd: "8b76108b4e0a06b800a08ec0518bdfac8af08ad0f6d2",
    }
    for at, expected in anchors.items():
        data = bytes.fromhex(expected)
        require(main[at - 0xae00:at - 0xae00 + len(data)] == data, "instruction anchor%x" % at)
    table = struct.unpack_from("<8H", main, 0x149d4 - 0xae00)
    require(table == (0x4aa8, 0x4b12, 0x4b2a, 0x4b38, 0x4b64, 0x4b71, 0x4b7b, 0x4b85), "near ESC targets")
    callbacks = struct.unpack_from("<4H", main, DS + 0x8a78)
    require(callbacks == (0x636, 0, 0x653, 0), "initial callback pointers")
    count, reloc_at = struct.unpack_from("<H", main, 6)[0], struct.unpack_from("<H", main, 24)[0]
    relocated = {0x5200 + offset + 16 * segment for offset, segment in
                 (struct.unpack_from("<HH", main, reloc_at + 4 * i) for i in range(count))}
    require(DS + 0x8a7a in relocated and DS + 0x8a7e in relocated, "callback segment MZ relocations")
    reset = main[DS + 0x8b42:].split(b"\0", 1)[0]
    require(reset == bytes.fromhex("1b43301b4237"), "window C0/B7 reset")
    records = {}
    for index in (0x3a7, 0x3aa, 0x3ab):
        offset = struct.unpack_from(">H", messages, index * 2)[0]
        records[hex(index)] = messages[offset:].split(b"\0", 1)[0]
    require(records["0x3a7"].startswith(bytes.fromhex("1b43361b4635")), "heading C6/F5")
    require(records["0x3aa"].endswith(bytes.fromhex("1b4631")), "label tail F1")
    require(records["0x3ab"] == bytes.fromhex("1b4330253364a2d8"), "age C0 before numbers and skill")
    palette = main[DS + 0xa2ac:DS + 0xa2dc]
    require(palette[18:24] == bytes((6, 15, 10, 13, 15, 14)), "source NORMAL colors6/7")
    require(rgb(palette[18:21]) == (243, 162, 97), "source heading visualization")
    ranges = ((0x14450, 0x14459), (0x149bd, 0x14b9c), (0x146e0, 0x1484d),
              (0x10653, 0x10733), (0x174f7, 0x17779), (0x2637a, 0x264b7))
    report = dict(mainSha256=MAIN_SHA, messageSha256=MESSAGE_SHA, verifiedAnchors=len(anchors),
                  bodyHashes=[dict(start=hex(a), end=hex(b), sha256=sha(main[a - 0xae00:b - 0xae00])) for a, b in ranges],
                  windowReset=reset.hex(), headingForegroundIndex=6, backgroundIndex=7,
                  normalHeadingRgb=rgb(palette[18:21]), normalPaperRgb=rgb(palette[21:24]),
                  rawRecords={k: v.hex() for k, v in records.items()}, initialCallbacks=["10636", "10653"],
                  limitations=["Bounded static source chain, not original runtime or full transitive writer/CPU audit",
                               "NORMAL palette conditional; nonzero c2d6 remaps C6 to4; CRT/dynamic palette unknown",
                               "F5/F1 write8a29; no claimed font/shadow effect or exhaustive absence of consumers",
                               "Simplified OS glyphs remain temporary; no original bitmap shape equivalence"])
    output.mkdir(parents=True, exist_ok=True)
    (output / "text-style-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS source text style:MAIN/MESSAGE hashes;%d exact anchors;near ESC table;relocated callbacks;window C0/B7,heading C6,age C0;NORMAL RGB243,162,97" % len(anchors))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--original-directory", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        audit(args.original_directory, args.output)
