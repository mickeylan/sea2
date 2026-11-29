"""Bounded static rename-entry audit. Never runs originals or reads saves.

Reads only pinned MAIN/MESSAGE/MENU/DATA1/1.PAT. Produces a source help frame
and artificial glyph grids, NOT a complete rename screen or input emulator.
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct
from importlib.util import module_from_spec, spec_from_file_location


def load(name, filename):
    spec = spec_from_file_location(name, Path(__file__).with_name(filename))
    module = module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


details = load("rename_details", "Extract-OriginalDetails.py")
skills = load("rename_skills", "Extract-OriginalSkills.py")
DS = 0x3d350
CS_BASE = 0x3e090
PROMPT = bytes.fromhex("a7f8 9a8d a2ba 96bc 9474 8134 9492 97a9 92e1 95d4 a06c a2ba 9474 8131 a7f8 a9d8 a8e4 a14e 95d5 8134")
PROMPT_RAW = PROMPT[:12] + b"\n" + PROMPT[12:34] + b"\x1bC2" + PROMPT[34:38] + b"\x1bC0" + PROMPT[38:]
BODIES = (
    (0x264b7, 0x264e0, "17e3d76bb7ece8d6172c10ebc137db0f8f5e4fcda556e012d8630f1476c7e1a8"),
    (0x40ac8, 0x40b1d, "1f3b179337a02c8ea379f19962b37a72d1e8101317e152e3667fde0977609ab0"),
    (0x40a30, 0x40ac8, "e7ed2c3ed9738e3fd6043b27c69f8ae78e4d132aa1fb5c827419139531a72149"),
    (0x40735, 0x40a30, "ab2d6f81fcec8f498095fc258bc379cbb122f766b4a85abd1d3f70a6cb89fecb"),
    (0x3ff48, 0x40100, "887bfd4f6a0982788b50e755b96436270b7be3e3df5b1df02cb32e552b373217"),
    (0x40100, 0x4023c, "1d481d4970d2b69882d4b1e32049d25540982d2bc01edb6c6a3219b121940c96"),
    (0x4060f, 0x40735, "0735a6c1a4d2fbeffc5101722611704a24b4d9e8e324ce4cae56c50fc21cba33"),
    details.BODIES[2],
    (0x17849, 0x1796d, "3e57d4e5d2673f60df6d6c9b014983ba4dd0ee1e7b758a936d8046db6e491637"),
    (0x17779, 0x17849, "17f646dff9c1a177943c72e34bb80e06d4928fa511e8d9000ecd6c27f29ce0dd"),
    (0x15bf8, 0x15c08, "50b3eccd1dec9cf175b104b5fe3a75c57bdcbb0587ead56a83d8277226870157"),
    (0x26564, 0x2667a, "6fc6a523321c6e8a699f40b38e6f0e533d4502d85cb225556031310bbd0efb77"),
)
ANCHORS = {
    0x264b7: "b8600050b00150b82800ba30008bd89af7740000",
    0x264cb: "b8ac03509aee56092e5b9a382a092e9a6d790000cb",
    0x40ad6: "2bc0ba06000ee851ff8bdeb0060ee84efc3c02",
    0x40af9: "b80100ba06000ee82dff8d5c0db0060ee829fc3c02",
    0x4073d: "c70658a175000ee8b9f90ee870fa",
    0x4074b: "b8f80050b80100502bc099bb20009a49780000",
    0x40762: "8a46fc2ae4d1e040a342bb8d1e44bb8d062ab79a1a4d0000",
    0x4077a: "b80a00a360a1a35aa1",
    0x409f4: "833e40bb007425",
    0x40a01: "c68744bb008b5efa8d0644bb9a1a4d0000",
    0x40a20: "9ae74e00009a6d790000b003",
    0x40a38: "c70662bb3001b85000502bc050b81d00",
    0x40a51: "2d03008d5d03d1e3ba00019a49780000",
    0x17752: "8b46f00346ec2d0300a3228a8b46ec4040a3208a",
    0x17766: "8b56ee83c210900ee8cbcc",
    0x15bfc: "b032f666fe05b612",
    0x26614: "0ee8c8fe0ee89bfe0ee85afdb801000ee8e8fc",
    0x17865: "8b46fa8b56fc8b5efe0ee807ff",
}
NEAR_CALLS = {
    0x40adc: 0x40a30, 0x40ae4: 0x40735,
    0x40b00: 0x40a30, 0x40b09: 0x40735,
    0x40744: 0x40100, 0x40748: 0x401bb, 0x4075f: 0x3ff48,
    0x3ff67: 0x4383a, 0x4001a: 0x4383a,
}
FAR_CALLS = {0x264c6: 0x174f7, 0x264cf: 0x4377e,
             0x264d5: 0x40ac8, 0x264da: 0x1796d}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def near_target(address, displacement, cs_base=CS_BASE):
    require(cs_base <= address < cs_base + 65536 and -32768 <= displacement <= 32767,
            "bounded CS-relative near call")
    return cs_base + ((address - cs_base + 3 + displacement) & 65535)


def far_target(main, address, relocations):
    at = address - 0xae00
    require(main[at] == 0x9a and address - 0x10000 + 3 in relocations,
            "far CALL segment must be MZ-relocated")
    offset, segment = struct.unpack_from("<HH", main, at + 1)
    return 0x10000 + segment * 16 + offset


def owner_flow(first, second=None):
    """Only return2 cancels;empty-return3 leaves field unchanged and continues."""
    require(first in (1, 2, 3) and second in (None, 1, 2, 3), "bounded editor result")
    if first == 2:
        return dict(visited=[0], ownerReturn=0)
    if second is None:
        return dict(visited=[0, 13], ownerReturn=None)
    return dict(visited=[0, 13], ownerReturn=int(second != 2))


def editor_commit(original, entered, limit=6):
    # 409f0..40a2a: nonempty BB40 copies BB44 to destination, empty returns3.
    # Model is bytes of bounded double-byte cells, not a keyboard/Unicode codec.
    require(isinstance(original, bytes) and isinstance(entered, bytes)
            and len(entered) % 2 == 0 and len(entered) <= 2 * limit
            and b"\0" not in entered, "bounded double-byte input cells")
    return (1, entered + b"\0") if entered else (3, original)


def glyph_slot(code):
    if 0x8130 <= code <= 0x8139:
        return code - 0x8130 + 1
    return skills.number(code)


def source_codes(raw):
    require(len(raw) % 2 == 0 and b"\0" not in raw, "bounded fullwidth source string")
    return list(struct.unpack(">%dH" % (len(raw) // 2), raw))


def prompt_cells(raw):
    # Exact original controls, not a permissive strip-escape parser. Conditional
    # geometry assumes16px line height and foreground assumes NORMAL c2d6=0;
    # inverted C2 remaps to0. Not an audit of all state writers.
    require(raw == PROMPT_RAW, "exact MESSAGE3ac controls and glyphs")
    result = []
    for i, code in enumerate(source_codes(PROMPT)):
        column, y = (42 + i * 2, 64) if i < 6 else (42 + (i - 6) * 2, 80)
        result.append(dict(code=hex(code), column=column, y=y, foreground=2 if i in (17, 18) else 0))
    return result


def menu_rows(data, group, expected_count):
    start, end = struct.unpack_from(">HH", data, group * 2)
    require(0 <= start < end <= len(data), "menu span")
    raw = data[start:end]
    require(len(raw) >= 3 and raw[0] == 4 and raw[1] == expected_count and raw[-1] == 0,
            "exact source menu kind/count/termination")
    rows = raw[2:-1].split(b"\0")
    require(len(rows) == expected_count and all(rows), "exact menu row count")
    return start, end, rows


def glyph_grid(rows, font):
    # Artificial padded black/white4x grid. Row spacing is NOT screen geometry.
    masks = [[skills.bits(font[skills.offset(glyph_slot(c)):skills.offset(glyph_slot(c)) + 28])
              for c in source_codes(raw)] for raw in rows]
    width, height = 16 * max(map(len, masks)) * 4, len(rows) * 20 * 4
    pixels = bytearray([15] * (width * height))
    for r, cells in enumerate(masks):
        for c, mask in enumerate(cells):
            for y in range(14):
                for x in range(16):
                    if mask[y * 16 + x]:
                        for dy in range(4):
                            at = ((r * 20 + y + 3) * 4 + dy) * width + (c * 16 + x) * 4
                            pixels[at:at + 4] = bytes(4)
    dac = [(i * 4, i * 4, i * 4) for i in range(16)]
    return details.palette.indexed_png(width, height, pixels, dac, "ARTIFICIAL-RENAME-GLYPHS-4X-NOT-SCREEN")


def self_test():
    checks = 0
    for address, disp, expected in ((0x4075f, -2074, 0x3ff48),
                                     (0x3ff67, 14544, 0x4383a),
                                     (CS_BASE, -4, CS_BASE + 65535),
                                     (CS_BASE + 65534, 0, CS_BASE + 1)):
        require(near_target(address, disp) == expected, "CS origin,not physical64K boundaries")
        checks += 1
    for first in (1, 2, 3):
        for second in (1, 2, 3):
            result = owner_flow(first, second)
            require(result["visited"] == ([0] if first == 2 else [0, 13])
                    and result["ownerReturn"] == int(first != 2 and second != 2), "two-field owner branches")
            checks += 1
    for length in range(7):
        original, entered = b"\x94\x74\0", b"\x95\x31" * length
        result, field = editor_commit(original, entered)
        require((result, field) == ((1, entered + b"\0") if length else (3, original)),
                "empty preserve or bounded null-terminated commit")
        checks += 1
    for code, slot in ((0x8130, 1), (0x8134, 5), (0x8138, 9), (0x8139, 10), (0x9230, 591)):
        require(glyph_slot(code) == slot, "separate punctuation and ordinary slots")
        checks += 1
    require(len(source_codes(PROMPT)) == 20, "20 original prompt glyphs")
    checks += 1
    cells = prompt_cells(PROMPT_RAW)
    for i, expected in ((0, (42, 64, 0)), (5, (52, 64, 0)), (6, (42, 80, 0)),
                         (17, (64, 80, 2)), (18, (66, 80, 2)), (19, (68, 80, 0))):
        require(tuple(cells[i][k] for k in ("column", "y", "foreground")) == expected,
                "explicit LF and C2 only at two end-action glyphs")
        checks += 1
    frame = details.menu.compose_frame({i: bytes([i] * 64) for i in range(8)}, 320, 96)
    for x, y, wanted in ((0, 0, 0), (100, 0, 1), (319, 0, 2), (0, 48, 3),
                          (319, 48, 4), (0, 95, 5), (100, 95, 6), (319, 95, 7),
                          (8, 8, 7), (311, 87, 7)):
        require(frame[y * 320 + x] == wanted, "320x96 frame corners/edges/paper")
        checks += 1
    for action in (lambda: near_target(0x264b7, 0), lambda: near_target(CS_BASE, 32768),
                   lambda: owner_flow(0), lambda: owner_flow(1, 4),
                   lambda: editor_commit(b"old\0", b"x"),
                   lambda: editor_commit(b"old\0", b"\x94\x74" * 7),
                   lambda: editor_commit(b"old\0", b"\0\0"),
                   lambda: glyph_slot(0x8140), lambda: source_codes(b"x"),
                   lambda: prompt_cells(PROMPT), lambda: prompt_cells(PROMPT_RAW.replace(b"C2", b"C6")),
                   lambda: menu_rows(b"\0\x04\0\x08\x04\x02a\0", 0, 1)):
        try:
            action()
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid bounded rename input accepted")
    print("PASS rename self-test:%d assertions;CS-relative calls,two-field results,empty preservation,limits,negative controls" % checks)


def audit(root, output):
    workspace = Path(__file__).resolve().parent.parent
    require(output.resolve().is_relative_to(workspace) and not output.resolve().is_relative_to(root.resolve()),
            "output must remain in workspace,outside original inputs")
    files = {n: (root / n).read_bytes() for n in ("MAIN.EXE", "MESSAGE.DAT", "MENU.DAT", "DATA1.LZW", "1.PAT")}
    identities = (details.menu.MAIN_SHA, details.MESSAGE_SHA, details.menu.MENU_SHA, details.menu.DATA_SHA, skills.FONT_SHA)
    for (name, data), identity in zip(files.items(), identities):
        require(sha(data) == identity, "source identity:" + name)
    main, messages, menus, data, font = files.values()
    for start, end, identity in BODIES:
        require(sha(main[start - 0xae00:end - 0xae00]) == identity, "body:%x" % start)
    for address, text in ANCHORS.items():
        raw = bytes.fromhex(text)
        require(main[address - 0xae00:address - 0xae00 + len(raw)] == raw, "anchor:%x" % address)
    for address, expected in NEAR_CALLS.items():
        at = address - 0xae00
        require(main[at] == 0xe8 and near_target(address, struct.unpack_from("<h", main, at + 1)[0]) == expected,
                "CS-relative near target:%x" % address)
    count, table = struct.unpack_from("<H", main, 6)[0], struct.unpack_from("<H", main, 0x18)[0]
    relocations = {offset + segment * 16 for offset, segment in
                   (struct.unpack_from("<HH", main, table + i * 4) for i in range(count))}
    for address, expected in FAR_CALLS.items():
        require(far_target(main, address, relocations) == expected, "MZ far target:%x" % address)
    start = struct.unpack_from(">H", messages, 0x3ac * 2)[0]
    raw_prompt = messages[start:].split(b"\0", 1)[0]
    cells = prompt_cells(raw_prompt)
    captions = [main[DS + p:].split(b"\0", 1)[0] for p in (0xb738, 0xb73f, 0xb746, 0xb74d)]
    require([r.hex() for r in captions] == ["947494948138", "96ee93708138", "9ef294748138", "a74aa5a18138"],
            "four exact heading strings")
    require(main[DS + 0xb72a:DS + 0xb738] == b" " * 13 + b"\0", "input buffer initializer13spaces")
    first, end, actions = menu_rows(menus, 0x1f, 6)
    require((first, end) == (1180, 1212) and all(len(r) == 4 for r in actions), "MENU1f exact span and glyphs")
    first2, end2, categories = menu_rows(menus, 0x20, 20)
    require((first2, end2) == (1212, 1305), "MENU20 exact span")
    compressed, size, offset = struct.unpack_from(">III", data, 272 + 14 * 12)
    require((compressed, size, offset) == (7922, 16032, 78491), "record14 descriptor")
    decoded = details.menu.decode(data[offset:offset + compressed], size, data[16:272])
    tiles = {i: details.menu.tile(decoded[o:o + 32]) for i, o in enumerate(details.OFFSETS)}
    frame = details.menu.compose_frame(tiles, 320, 96)
    dac = details.palette.table_to_dac(main[DS + 0xa2ac:DS + 0xa2ac + 48])
    images = {
        "rename-help-frame-STATIC-NORMAL.png": details.palette.indexed_png(320, 96, frame, dac, "RENAME-HELP-NORMAL-CONDITIONAL"),
        "rename-prompt-GLYPH-GRID.png": glyph_grid([PROMPT], font),
        "rename-headings-actions-GLYPH-GRID.png": glyph_grid(captions + actions, font),
        # MENU20 has ASCII digits; render ONLY its2-glyph fullwidth final entry.
        "rename-category-final-GLYPH-GRID.png": glyph_grid([categories[-1]], font),
    }
    report = dict(sources={n: sha(v) for n, v in files.items()}, verifiedBodyHashes=len(BODIES),
                  verifiedAnchors=len(ANCHORS), csBase=hex(CS_BASE),
                  nearCalls={hex(k): hex(v) for k, v in NEAR_CALLS.items()},
                  relocatedFarCalls={hex(k): hex(v) for k, v in FAR_CALLS.items()},
                  bodies=[dict(start=hex(a), end=hex(b), sha256=h) for a, b, h in BODIES],
                  help=dict(rect=[320, 48, 320, 96], style=1, messageId=hex(0x3ac), raw=raw_prompt.hex(" "),
                            glyphCodes=PROMPT.hex(" "), conditionalTextCells=cells,
                            textModelAssumptions="16px line height;NORMAL c2d6=0 only,inverted C2 remaps to0", 
                            controls="LF after6glyphs;C2 before end-action two glyphs;C0 before last punctuation",
                            initialTextCell=[42, 64], indent=42, right=77,
                            traditional="請重新取名．如果不更換新名，請選擇結束．",
                            simplified="请重新取名。如果不更换新名，请选择结束。"),
                  editor=dict(boundedModelDoubleByteLimit=6,
                              inputScope="Only0..6 double-byte non-NUL cells modeled;not full character eligibility or mixed-width/ASCII contract",
                              fieldOffsets=[0, 13], recordPointer="12b6+50*selectedByte",
                              initialBuffer="13 ASCII spaces and null,not prefilled original name",
                              keyboardWindow=[0, 0, 256, 248], keyboardStyle=1,
                              fieldWindow=[112, 256, 144, 80], fieldStyle=0,
                              windowBoundary="17849 saves underlay then17779->17358 draws decorative frame;extra right/bottom shadow not reconstructed", 
                              fieldCell=[17, 306], givenHeadingDs=hex(0xb738), surnameHeadingDs=hex(0xb73f),
                              initialSelection=10, menuGroups=[hex(0x1f), hex(0x20)],
                              results={"1": "nonempty commit", "2": "cancel without copying this field", "3": "empty preserves this field"},
                              ownerReturnIgnoredBy264b7=True,
                              continuation="264b7 closes help;26564 redraws details then second confirmation even after ownerReturn0"),
                  headings=[dict(ds=hex(p), codes=r.hex(" "), visualTraditional=t)
                            for p, r, t in zip((0xb738, 0xb73f, 0xb746, 0xb74d), captions,
                                               ("名字？", "姓氏？", "船名？", "暱稱？"))],
                  menu1f=[dict(codes=r.hex(" "), visualTraditional=t) for r, t in
                          zip(actions, ("結束", "英數", "決定", "左移", "右移", "空格"))],
                  menu20=[r.hex(" ") for r in categories], menu20FinalVisualTraditional="其他",
                  transcriptionMethod="Main directly read artificial original-bitmap glyph grids;not a Unicode codec", 
                  images={n: sha(v) for n, v in images.items()},
                  limitations=["Static identity/byte anchors and bounded algebra,not original execution or independentCPU emulation",
                               "Window wrapper/painter bounded bytes audited;extra shadows,input callbacks,keyboard painter/color state/full input mapping unclosed", 
                               "MENU20 ASCII digit glyphs and field underscores use missing originalBIOS font;not reconstructed",
                               "Glyph grids are artificial4x diagnostics,not screen geometry or Simplified runtime artwork",
                               "No Player change,no rename feature/newgame completion claimed;no random NAME.TBL binding inferred"])
    output.mkdir(parents=True, exist_ok=True)
    for name, image in images.items():
        (output / name).write_bytes(image)
    (output / "rename-manifest.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("PASS rename static audit:5 pinned sources;%d body hashes;%d anchors;9 CS-relative and4 relocated far targets;20 prompt glyphs;MENU1f/20;NO Player/original execution" % (len(BODIES), len(ANCHORS)))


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
