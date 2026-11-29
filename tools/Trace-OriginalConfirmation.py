"""Bounded static audit of the original candidate confirmation, not a UI emulator.

Reads pinned MAIN/MESSAGE/DATA1/1.PAT/GRAPH2 only; never executes originals or
reads saves. Generates conditional source slices, not original screenshots.
Packed choice graphics and bounded profile cursor are audited; full rename,
mouse-state and initialization semantics remain unimplemented.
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


details = load("confirmation_details", "Extract-OriginalDetails.py")
skills = load("confirmation_skills", "Extract-OriginalSkills.py")
background = load("confirmation_background", "Extract-OriginalBackground.py")
DS = 0x3d350
PROMPT = bytes.fromhex("93aa 9389 92a6 a259 8138")
BODIES = (
    (0x2630f, 0x2637a, "1004ffbd15ca920aa6851b507ef93f15f18a5aa8242e40d0b8231ed27fee132c"),
    (0x26564, 0x2667a, "6fc6a523321c6e8a699f40b38e6f0e533d4502d85cb225556031310bbd0efb77"),
    (0x2469c, 0x247ab, "6deefc1d32e13cef6b6e797ef559a990d8e9d59f361a6b6d0fc5981a83915be8"),
    (0x242cd, 0x24364, "67ea791109a87a6da7584cdff0e0b98b60f5f2a20a3e4c760ea1b19b19a04ed5"),
    (0x1458e, 0x145da, "9b26a25f242ddbdaa72a284c4c77220d2d6e6acafb74b41f5baac5e17106d5b4"),
    (0x10b8c, 0x10bbc, "ab42a20b182c138ebfd17c439236377439f4829852b939c18fa83bfbd8b7a7f5"),
    (0x264e0, 0x26532, "8e314c6e09ef637608c772c6d502b9373a3a40196cce806968d97632b04d6ea9"),
    (0x23a47, 0x23adc, "be05055d4dbfb5f22e2e740e62a990128dd1aaecd8928b681ae77494ba976b4b"),
)
CALLS = {
    0x265fc: 0x262e4, 0x26600: 0x2637a, 0x26606: 0x2630f,
    0x26615: 0x264e0, 0x26619: 0x264b7, 0x2661d: 0x2637a,
    0x26624: 0x2630f, 0x2662e: 0x26506, 0x26369: 0x2469c,
    0x24789: 0x242cd,
}
ANCHORS = {
    0x26314: "a11a8a3906208a7506",
    0x26323: "8b361c8a83c618",
    0x2632a: "b8300050b00150a1228a2b06208a",
    0x26338: "992bc2d1f80306208a2d0c008bd6bb18009af7740000",
    0x2634e: "837efe0074098d1e64a39a9c4b0000",
    0x2635d: "b8b303509aee56092e",
    0x26609: "8bf00bf67422",
    0x26620: "b80100",
    0x26627: "8bf00bf67504",
    0x26636: "0bf67503e968ff",
    0x24798: "8a46ffa2288a807efe011bc0f7d8",
    0x2434d: "807efe1b740b807efe307405a060a1eb02b0ff",
    0x10b9b: "b800f08ed88b4606b103d3e0056efa8bf0b90400f3a5",
    0x10fcc: "558becb8480ea3648a2bc0a3628ae8effb5dcb",
    0x10e48: "5006ff5e0a2ae4078ad8588af880e70fd0e8d0e8d0e8d0e883e00740508bc3e9a000",
    0x15b4a: "ff76f8ff76f6900ee877b4",
    0x17766: "8b56ee83c210900ee8cbcc",
    0x14a91: "01061a8aa1228a39061a8a7f03",
}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def prompt_codes(raw):
    require(raw == PROMPT, "MESSAGE3b3 exact five glyphs, no extra controls")
    return struct.unpack(">5H", raw)


def font_slot(code):
    # MAIN14594..145b6: (0x81+0x7f) wraps AL to0; low0x38 -> slot9.
    if code == 0x8138:
        return 9
    return skills.number(code)


def popup_rect(indent, right, cursor_x, cursor_y):
    # Positive, non-overflow input subset only. Guards are engineering bounds,
    # not a claim about the original program's invalid-input behavior.
    require(0 <= indent <= right <= 79 and 0 <= cursor_x <= 79 and 0 <= cursor_y < 400,
            "bounded text cursor input")
    column = indent + (right - indent) // 2 - 12
    y = cursor_y if cursor_x == indent else cursor_y + 24
    return [column * 8, y, 24 * 8, 48]


def profile_cursor(count):
    require(0 < count <= 100, "bounded fullwidth profile length")
    x, y = 34, 160
    for _ in range(count):
        x += 2
        if x > 73:
            x, y = 32, y + 16
    return x, y


def choices_rect(popup):
    # 246e2..24707 sentinel branch: prompt's final X!=indent ->Y+24.
    # X=(right+indent-10)*4;23ab3 aligns drawX down8.
    return [368, popup[1] + 40, 144, 56]


def choice_result(index):
    require(0 <= index <= 255, "byte choice input")
    # MAIN2479e CMP AL,1 / SBB AX,AX / NEG AX.
    return int(index < 1)


def local_flow(first, second=None):
    require(first in (0, 1), "first Boolean confirmation")
    if first == 0:
        return "selection"
    if second is None:
        return "rename"
    require(second in (0, 1), "second Boolean confirmation")
    return "accept" if second else "restore-name-then-selection"


def near_target(main, address):
    at = address - 0xae00
    require(main[at:at + 1] == b"\xe8", "near CALL opcode")
    displacement = struct.unpack_from("<h", main, at + 1)[0]
    return (address & ~0xffff) | ((address + 3 + displacement) & 0xffff)


def self_test():
    checks = 0
    require(prompt_codes(PROMPT) == (0x93aa, 0x9389, 0x92a6, 0xa259, 0x8138), "raw prompt codes")
    require(tuple(map(font_slot, prompt_codes(PROMPT))) == (883, 850, 691, 3633, 9), "hand-evaluated slots")
    checks += 2
    for x, y, expected in ((32, 200, [320, 200, 192, 48]),
                            (34, 200, [320, 224, 192, 48]),
                            (72, 240, [320, 264, 192, 48])):
        require(popup_rect(32, 73, x, y) == expected, "cursor equality branch and half-width truncation")
        checks += 1
    for count, expected in ((20, (32, 176)), (39, (70, 176)), (40, (72, 176)),
                             (41, (32, 192)), (42, (34, 192)), (46, (42, 192)), (56, (62, 192))):
        require(profile_cursor(count) == expected, "source post-glyph wrap and profile cursor")
        checks += 1
    require(choices_rect(popup_rect(32, 73, *profile_cursor(39))) == [368, 240, 144, 56], "slot0 sentinel choices")
    require(choices_rect(popup_rect(32, 73, *profile_cursor(56))) == [368, 256, 144, 56], "slot5 sentinel choices")
    checks += 2
    for index in range(256):
        require(choice_result(index) == (1 if index == 0 else 0), "choice zero only,includingff cancellation")
        checks += 1
    for args, expected in (((0,), "selection"), ((1,), "rename"),
                           ((1, 0), "restore-name-then-selection"), ((1, 1), "accept")):
        require(local_flow(*args) == expected, "local owner branches")
        checks += 1
    for source, expected in ((b"\xe8\xfc\xff", 0x1ffff), (b"\xe8\0\0", 0x10003)):
        # Near-target helper uses the same mapped file offset as a real audit.
        data = bytes(0x10000 - 0xae00) + source
        require(near_target(data, 0x10000) == expected, "16bit near relative wrap")
        checks += 1
    for action in (lambda: prompt_codes(PROMPT[:-1]), lambda: prompt_codes(PROMPT + b"\x1bF5"),
                   lambda: prompt_codes(bytes(10)), lambda: font_slot(0x8137),
                   lambda: choice_result(-1), lambda: choice_result(256),
                   lambda: popup_rect(74, 73, 34, 200), lambda: popup_rect(32, 73, 80, 200),
                   lambda: local_flow(2), lambda: local_flow(1, 2)):
        try:
            action()
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid input accepted")
    print("PASS confirmation self-test:%d assertions;256 byte returns,local flow,cursor branches,slots,negative controls" % checks)


def audit(root, output):
    workspace = Path(__file__).resolve().parent.parent
    require(output.resolve().is_relative_to(workspace) and not output.resolve().is_relative_to(root.resolve()),
            "evidence output must stay in workspace,outside originals")
    main = (root / "MAIN.EXE").read_bytes()
    messages = (root / "MESSAGE.DAT").read_bytes()
    data = (root / "DATA1.LZW").read_bytes()
    font = (root / "1.PAT").read_bytes()
    graph = (root / "GRAPH2.DAT").read_bytes()
    require(sha(graph) == background.GRAPH2_SHA, "GRAPH2 identity")
    require(sha(main[0x10bcc - 0xae00:0x10fb7 - 0xae00]) ==
            "c145da36a33dfa6b7cbd1947ed27525bf4576644cff9381f71a7160cfc82927f", "shared graphics body")
    require(sha(main) == skills.MAIN_SHA and sha(messages) == details.MESSAGE_SHA,
            "MAIN/MESSAGE identity")
    require(sha(data) == details.menu.DATA_SHA and sha(font) == skills.FONT_SHA, "DATA1/font identity")
    for start, end, expected in BODIES:
        require(sha(main[start - 0xae00:end - 0xae00]) == expected, "body hash%x" % start)
    for address, expected in ANCHORS.items():
        raw = bytes.fromhex(expected)
        require(main[address - 0xae00:address - 0xae00 + len(raw)] == raw, "anchor%x" % address)
    for address, target in CALLS.items():
        require(near_target(main, address) == target, "call target%x" % address)
    start = struct.unpack_from(">H", messages, 0x3b3 * 2)[0]
    raw = messages[start:].split(b"\0", 1)[0]
    codes = prompt_codes(raw)
    glyphs = [font[skills.offset(font_slot(c)):skills.offset(font_slot(c)) + 28] for c in codes]
    require(all(len(g) == 28 for g in glyphs), "five complete glyphs")
    # An artificial white/black strip, four times the source bitmap, not UI layout.
    masks = [skills.bits(g) for g in glyphs]
    width, height = 320, 56
    pixels = bytes(0 if masks[x // 64][(y // 4) * 16 + (x % 64) // 4] else 15
                   for y in range(height) for x in range(width))
    compressed, size, offset = struct.unpack_from(">III", data, 272 + 14 * 12)
    require((compressed, size, offset) == (7922, 16032, 78491), "record14 descriptor")
    decoded = details.menu.decode(data[offset:offset + compressed], size, data[16:272])
    frame = details.menu.compose_frame({i: details.menu.tile(decoded[o:o + 32])
                                      for i, o in enumerate(details.OFFSETS)}, 192, 48)
    # 10fcc sets8a62=0 (no dictionary) and8a64=0e48 (packed literals).
    # Original stops at header height, NOT the next file-table pointer.
    first, next_record = struct.unpack_from(">II", graph)
    require((first, next_record) == (8, 1629), "GRAPH2 table")
    prefix = graph[first:first + 1421]
    suffix = graph[first + 1421:next_record]
    require(len(suffix) == 200 and sha(suffix) ==
            "693190e4f68632c1653e37af9458240064c6ee259f6bcb2eddd631c0294d3630", "unclassified suffix preserved")
    cw, ch, choice_pixels, choice_stats = background.decode_graph(prefix, "packed")
    require((cw, ch) == (144, 56) and sha(choice_pixels) ==
            "78fffeec4ae8e53a64a2f80e08afe913f3154780486c85935ec94778f0e2b1f8", "choice pixels strict1421byte consumption")
    profiles = []
    for i, count in enumerate((39, 42, 46, 42, 40, 56)):
        at = struct.unpack_from(">H", messages, (50 + i) * 2)[0]
        raw_profile = messages[at:].split(b"\0", 1)[0]
        require(len(raw_profile) == count * 2 and all(c >= 32 for c in raw_profile), "fullwidth profile without controls")
        cursor = profile_cursor(count)
        popup = popup_rect(32, 73, *cursor)
        profiles.append(dict(slot=i, glyphCount=count, rawSha256=sha(raw_profile), cursor=cursor,
                             popup=popup, choices=choices_rect(popup)))
    dac = details.palette.table_to_dac(main[DS + 0xa2ac:DS + 0xa2ac + 48])
    diagnostic_dac = [(v * 4, v * 4, v * 4) for v in range(16)]
    images = {
        "confirmation-choices-STATIC-NORMAL.png": details.palette.indexed_png(
            cw, ch, choice_pixels, dac, "PACKED-CHOICES-NORMAL-CONDITIONAL"),
        "confirmation-prompt-GLYPH-STRIP.png": details.palette.indexed_png(
            width, height, pixels, diagnostic_dac, "ARTIFICIAL-GRAYSCALE-4X-GLYPHS"),
        "confirmation-frame-STATIC-NORMAL.png": details.palette.indexed_png(
            192, 48, frame, dac, "CONFIRMATION-FRAME-NORMAL-CONDITIONAL"),
    }
    report = dict(mainSha256=sha(main), messageSha256=sha(messages), data1Sha256=sha(data),
                  fontSha256=sha(font), graph2Sha256=sha(graph), verifiedBodyHashes=len(BODIES) + 1,
                  verifiedAnchors=len(ANCHORS), profiles=profiles,
                  choices=dict(width=cw, height=ch, encoding="packed", streamOffset=first, streamBytes=1421,
                               indicesSha256=sha(choice_pixels), commands=choice_stats,
                               retainedUnclassifiedSuffixBytes=len(suffix), suffixSha256=sha(suffix),
                               placement="Sentinel639,399 branch only;not original mouse-state verification"),
                  callTargets={hex(k): hex(v) for k, v in CALLS.items()},
                  bodies=[dict(start=hex(a), end=hex(b), sha256=h) for a, b, h in BODIES],
                  messageId=0x3b3, rawMessage=raw.hex(" "),
                  transcriptionTraditional="可以了嗎？", transcriptionSimplified="可以了吗？",
                  transcriptionMethod="Direct visual reading of original glyphs;not an automatic Unicode codec",
                  glyphs=[dict(code=hex(c), slot=font_slot(c), offset=skills.offset(font_slot(c)), sha256=sha(g))
                          for c, g in zip(codes, glyphs)],
                  popup=dict(variant=1, width=192, height=48,
                             xFormula="8*(indent+trunc((right-indent)/2)-12)",
                             yFormula="cursorY if cursorX==indent else cursorY+24",
                             exampleOnly=popup_rect(32, 73, 34, 200)),
                  inputReturn={"choice0": 1, "choice1": 0, "ffCancellation": 0},
                  localFlow={"firstFalse": "selection", "firstTrue": "rename",
                             "secondFalse": "restore-name-then-selection", "secondTrue": "accept"},
                  asciiSource="10b8c copies8 bytes from F000:FA6E+8*code;original BIOS font bytes not supplied",
                  imageSha256={k: sha(v) for k, v in images.items()},
                  limitations=["Static bytes and bounded algebra models,not original execution or CPU/input emulation",
                               "Popup profiles use bounded fullwidth cursor model;not full indirect state-writer audit",
                               "Choice placement supports sentinel branch only;full mouse/callbacks/rename initialization unclosed",
                               "Frame NORMAL palette conditional;glyph strip artificial4x black/white,not screen geometry",
                               "Generated slices require separate Player verification;no original Simplified/ASCII glyph equivalence", 
                               "F5/F1 effect remains unknown;no exhaustive absence-of-consumers claim"])
    output.mkdir(parents=True, exist_ok=True)
    for name, image in images.items():
        (output / name).write_bytes(image)
    (output / "confirmation-manifest.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("PASS confirmation static audit:5 pinned sources;%d body hashes;%d anchors;%d call targets;5 prompt glyphs;192x48 frame;144x56 packed choices;6 bounded cursor layouts;NO original execution" %
          (len(BODIES) + 1, len(ANCHORS), len(CALLS)))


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
