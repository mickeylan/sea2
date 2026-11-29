"""Extract only the original candidate-details frame and portrait atlas.

Pinned static MAIN/DATA1/KAO, no original execution or saves. Text geometry is
recorded separately from bitmap resources; the remaining drawing callbacks,
Simplified bitmap coverage and full popup/confirmation state are not emulated.
"""
import argparse
import hashlib
from importlib.util import module_from_spec, spec_from_file_location
import json
from pathlib import Path
import struct


def load(name, filename):
    spec = spec_from_file_location(name, Path(__file__).with_name(filename))
    module = module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


menu = load("details_menu", "Extract-OriginalMenu.py")
portraits = load("details_portraits", "Extract-OriginalPortraits.py")
palette = load("details_palette", "Extract-OriginalPalette.py")
BODIES = (
    (0x2637a, 0x264b7, "fbc0cf6203ea8005bb4a9fe650b8336082b687d81c52f295e6ae467a66554ad3"),
    (0x17358, 0x174f7, "e581e27d78fa809df3e1513962ba54c381b8e7037b1bd0ce63cb8aa1f32958da"),
    (0x174f7, 0x17779, "879cc208802b9d060dd476fcea2f0bc61affccfd661a8a508735f84717ed2b4e"),
    (0x4372a, 0x4378f, "0d375d6a2e24cedd1ee7b7096733fbba7572876efd7dbd76aa58004dc5e2a0ec"),
    (0x14965, 0x14988, "d318ff210f6391ceaa01155c413ea83143ee8c8c8cbe8a283a97333a9f5f26df"),
)
OFFSETS = (0x2c20, 0x2d20, 0x2c40, 0x2d40, 0x2d60, 0x2c60, 0x2d80, 0x2c80)
MESSAGE_SHA = "f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def atlas(records):
    require(len(records) == 6 and all(len(r) == 64 * 80 and max(r) <= 7 for r in records),
            "expected six 64x80 low-three-plane portraits")
    return b"".join(record[y * 64:(y + 1) * 64] for y in range(80) for record in records)


def self_test():
    # Independent solid-piece checks at the actual detail dimensions, including
    # all four corners, edge repeats, inner boundary and untouched interior.
    frame = menu.compose_frame({p: bytes([p] * 64) for p in range(8)}, 368, 240)
    checks = 0
    for x, y, expected in ((0, 0, 0), (100, 0, 1), (367, 0, 2), (0, 100, 3),
                            (367, 100, 4), (0, 239, 5), (100, 239, 6),
                            (367, 239, 7), (8, 8, 7), (359, 231, 7)):
        require(frame[y * 368 + x] == expected, "detail frame placement")
        checks += 1
    result = atlas([bytes([p] * 5120) for p in range(6)])
    for slot in range(6):
        for x, y in ((0, 0), (63, 79), (23, 40)):
            require(result[y * 384 + slot * 64 + x] == slot, "portrait atlas slot/row orientation")
            checks += 1
    for records in ([], [bytes(5120)] * 5, [bytes(5119)] * 6, [bytes([8] * 5120)] * 6):
        try:
            atlas(records)
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid atlas accepted")
    print("PASS details extraction self-test: %d assertions;368x240 variant1 frame and six-slot atlas" % checks)


def extract(root, output):
    require(not output.resolve().is_relative_to(root.resolve()), "output inside originals")
    main, data = (root / "MAIN.EXE").read_bytes(), (root / "DATA1.LZW").read_bytes()
    kao, messages = (root / "KAO.LZW").read_bytes(), (root / "MESSAGE.DAT").read_bytes()
    require(sha(main) == menu.MAIN_SHA and sha(data) == menu.DATA_SHA, "MAIN/DATA1 identity")
    require(sha(kao) == portraits.KAO_SHA and sha(messages) == MESSAGE_SHA, "KAO/MESSAGE identity")
    for start, end, expected in BODIES:
        require(sha(main[start - 0xae00:end - 0xae00]) == expected, "details body at%x" % start)
    compressed, size, offset = struct.unpack_from(">III", data, 272 + 14 * 12)
    require((compressed, size, offset) == (7922, 16032, 78491), "DATA1 record14")
    decoded = menu.decode(data[offset:offset + compressed], size, data[16:272])
    frame = menu.compose_frame({i: menu.tile(decoded[o:o + 32]) for i, o in enumerate(OFFSETS)}, 368, 240)
    records = []
    for slot in range(6):
        compressed, size, offset = struct.unpack_from(">III", kao, 272 + slot * 12)
        require(size == 1920, "candidate portrait decoded length")
        planes = portraits.decode(kao[offset:offset + compressed], size, kao[16:272])
        records.append(portraits.indices(planes))
    combined = atlas(records)
    dac = palette.table_to_dac(main[0x475fc:0x475fc + 48])
    output.mkdir(parents=True, exist_ok=True)
    assets = {}
    for name, w, h, pixels in (("details-frame", 368, 240, frame), ("details-portraits", 384, 80, combined)):
        png = palette.indexed_png(w, h, pixels, dac, "DETAILS-NORMAL-CONDITIONAL")
        (output / (name + "-STATIC-NORMAL.png")).write_bytes(png)
        assets[name] = dict(width=w, height=h, indicesSha256=sha(pixels), pngSha256=sha(png))
    text_records = {}
    for i in range(0x3a6, 0x3ac):
        start = struct.unpack_from(">H", messages, i * 2)[0]
        text_records[hex(i)] = messages[start:].split(b"\0", 1)[0].hex(" ")
    report = dict(mainSha256=menu.MAIN_SHA, data1Sha256=menu.DATA_SHA,
                  kaoSha256=portraits.KAO_SHA, messageSha256=MESSAGE_SHA,
                  verifiedBodyHashes=len(BODIES), frameX=240, frameY=32, variant=1,
                  tileSourceOffsets=OFFSETS, assets=assets, portraitX=256, portraitY=48,
                  textIndentColumns=32, textRightBoundaryColumns=73, textLineHeight=16,
                  namePosition=[41, 48], agePosition=[47, 80], profilePosition=[34, 160],
                  numericPositions=[[(i & 1) * 11 + 60, (5 + i // 2) * 16] for i in range(7)],
                  rawMessageRecords=text_records,
                  limitations=["Static final frame only; no window growth animation or timing",
                               "NORMAL conditional source palette; not original runtime/CRT validation",
                               "Text uses temporary Simplified OS glyphs, not original bitmaps",
                               "Window tail establishes indent32/right73; indirect bitmap callbacks not audited closed",
                               "Original skill text is separately extracted by Extract-OriginalSkills.py; confirmation/rename and complete initialization not restored"])
    (output / "details-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS original details static resources:5 body hashes,frame368x240 at240,32 variant1;6 portraits at256,48;indent32/right73")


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
