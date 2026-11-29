"""Bounded static OPEN logo -> signature composition, NOT a display/player.

Reads only hash-pinned OPEN.EXE and OPGRAPH.LZW. Writes project Builds only.
The 640x480 index buffer represents 38400 addressed bytes/plane, NOT proof of
BIOS mode12, CRTC start zero, physical resolution/aspect or original runtime.
"""
import argparse
from importlib.util import module_from_spec, spec_from_file_location
import json
from pathlib import Path
import struct

_spec = spec_from_file_location("opening", Path(__file__).with_name("Extract-OriginalOpening.py"))
opening = module_from_spec(_spec)
_spec.loader.exec_module(opening)
require, sha = opening.require, opening.sha
_logo_spec = spec_from_file_location("logo", Path(__file__).with_name("Trace-OriginalOpeningLogo.py"))
logo = module_from_spec(_logo_spec)
_logo_spec.loader.exec_module(logo)
WIDTH, ROWS, Y_BIAS = 640, 480, 40
BODIES = (
    (0x1970, 0x1981, "954c410f927e7e821f611feda5f49e9a14e27688a48d45f19dfd7ae856bbe32d"),
    (0x4dc2, 0x4dc8, "ab8e35becc71fe74e442438dae1d8f432de3e86761172ec4a92d9331c57ff30e"),
    (0x8759, 0x87aa, "9c49103fb106585582da3591eea4db34d17919a0d52c1750963970ad9a92827c"),
    (0x8913, 0x893c, "e0f887a52416d1dbee58445c220b0d6f2cec271c5304949b243891f95cca5046"),
    (0x5548, 0x5657, "a55362b81007d2e000dba767b61796a67ac591a16f3af61030322b373eab9771"),
    (0x4a7, 0x545, "06babf6383811f125f0de66136b070fcf9d9fb0faebf5d3fe8f2725ff6664d85"),
    (0x5ce, 0x5dd, "75a15f22abe242b6928b29b84b0c114394df187c256fe3cee4d6b45c759ff4c7"),
    (0xa10, 0xa37, "80b5f89b18d004e8ff912f919e6b66bce9b7d43014f90ae9da3e7dddd2b9f30d"),
    (0x524e, 0x52cd, "3ae3064b106f9b7935464ce5ea6a08a3a0024f40c6e0e87f78e6e3550e95723d"),
    (0x52cd, 0x5300, "68f6f12ce96fc3f25ac9a1ff5f0fb84ab4b8db8df5524cf65d12ffa142310601"),
)
ANCHORS = {
    0x55ca: "ba700052ba1a0052bb600053bb1b0053",
    0x55fc: "b801000ee84bfc",  # subpicture1 -> 524e, not FAT record1
    0x5629: "2bc0502bc951ba180052bb1a0053bbe00053bb1b0053900ee88aaf83c40e",
    0x5647: "b878000ee887fb0ee87bfc900ee8b9b3",  # wait120 -> fade -> clear
    0x362: "8bc383c028528bd0d1e0d1e003c2d1e0d1e0d1e0d1e0",
    0xa29: "2bffb9004b2bc0f3ab",  # DI0, 19200 WORD writes, DF0 precondition
}
CALLS = (
    (0x876c, 0x1a3c), (0x8771, 0x4a36), (0x8776, 0xa10),
    (0x877b, 0x907f), (0x8780, 0x4dc2), (0x8785, 0x4fd9),
    (0x8789, 0x8725), (0x878d, 0x8759), (0x879a, 0x1956), (0x87a4, 0x4fe2),
    (0x8914, 0x883a), (0x8919, 0x4780), (0x8924, 0x4886),
    (0x554b, 0x4fe2), (0x5550, 0xa10), (0x556c, 0x8de3), (0x558b, 0x8de3),
    (0x559b, 0x524e), (0x55b8, 0x4b05), (0x55dc, 0x5ce),
    (0x55e4, 0x4a36), (0x55eb, 0x4b80), (0x55ef, 0x52a2),
    (0x55f7, 0x9272), (0x5600, 0x524e), (0x560a, 0x9272),
    (0x5616, 0x9272), (0x561d, 0x4b05), (0x5625, 0x9272),
    (0x5641, 0x5ce), (0x564b, 0x51d5), (0x564f, 0x52cd), (0x5654, 0xa10),
    (0x5d7, 0x4a7), (0x4aa, 0x32e), (0x4dc4, 0x1970),
    (0x52d3, 0x51d5), (0x52dc, 0x4f0d), (0x4fb0, 0x4a5d),
)


def blit_raw(buffer, pixels, width, height, x_byte, logical_y):
    """mode0 opaque indices, conditional ordinary planar VGA/DF0 semantics."""
    require(len(buffer) == WIDTH * ROWS, "raw buffer size")
    require(0 < width <= WIDTH and width % 8 == 0 and 0 < height <= 400,
            "bounded byte-aligned dimensions")
    require(len(pixels) == width * height and max(pixels) <= 15, "4bit source indices")
    require(0 <= x_byte and x_byte * 8 + width <= WIDTH and
            0 <= logical_y and logical_y + height <= 400, "OPEN logical draw bounds")
    for y in range(height):
        start = (logical_y + Y_BIAS + y) * WIDTH + x_byte * 8
        buffer[start:start + width] = pixels[y * width:(y + 1) * width]


def presentation_events(first, second):
    """No-input, zero-host-cost prefix5548..5657, starting at the drawn logo.

    Signature decode/draw consumes zero model IRQs; real I/O/CPU cost is unknown.
    Original51d5 input flush/release/Escape behavior is NOT simulated.
    """
    events, counts, irqs = logo.logo_sequence(first, second)
    events = [{**e, "stage": "Logo"} for e in events]
    events.append({"kind": "draw", "stage": "SignatureHold", "countOffset": counts,
                   "irqOffset": irqs, "subpicture": 1, "brgHex": second.hex()})

    def wait(count, purpose):
        nonlocal counts, irqs
        timer = logo.Countdown()
        timer.add_request(count)
        n = timer.until_zero()
        events.append({"kind": "wait", "countOffset": counts, "irqOffset": irqs,
                       "request": count, "irqs": n, "purpose": purpose})
        counts += count
        irqs += n

    wait(120, "564b51d5 after signature; no input/host cost assumed")
    current = second
    while True:
        current, changed = logo.palette_step(current, bytes(48))
        events.append({"kind": "palette", "stage": "FadeOut", "countOffset": counts,
                       "irqOffset": irqs, "changed": changed, "brgHex": current.hex()})
        wait(1, "4f0d always waits1, even no-change")
        if not changed:
            break
        wait(4, "52cd after changed, including last changing step")
    events.append({"kind": "clear", "stage": "Cleared", "countOffset": counts,
                   "irqOffset": irqs, "brgHex": current.hex()})
    return events, counts, irqs


def self_test():
    checks = 0
    buffer = bytearray(WIDTH * ROWS)
    logo = bytes((i % 16 for i in range(208 * 112)))
    signature = bytes([7] * (208 * 24))
    blit_raw(buffer, logo, 208, 112, 27, 96)
    before = bytes(buffer)
    blit_raw(buffer, signature, 208, 24, 27, 224)
    # Independent per-pixel oracle (no production row-copy formula reuse).
    for row in range(ROWS):
        for column in range(WIDTH):
            expected = 0
            if 216 <= column < 424:
                if 136 <= row < 248:
                    expected = logo[(row - 136) * 208 + column - 216]
                elif 264 <= row < 288:
                    expected = 7
            require(buffer[row * WIDTH + column] == expected, "full raw index oracle")
            checks += 1
    require(buffer[136 * WIDTH:248 * WIDTH] == before[136 * WIDTH:248 * WIDTH],
            "signature retains logo")
    checks += 1
    # Opaque zero must erase prior values; neither 0 nor7 is a transparency key.
    blit_raw(buffer, bytes(208 * 24), 208, 24, 27, 224)
    require(buffer == before, "opaque zero erases signature")
    checks += 1
    edge = bytearray(WIDTH * ROWS)
    blit_raw(edge, b"\x0f" * 8, 8, 1, 79, 399)
    require(edge[439 * WIDTH + 632:440 * WIDTH] == b"\x0f" * 8 and
            not any(edge[440 * WIDTH:]), "last logical row is raw439, not479")
    checks += 1
    for action in (
        lambda: blit_raw(bytearray(1), b"\0" * 8, 8, 1, 0, 0),
        lambda: blit_raw(edge, b"\0" * 7, 8, 1, 0, 0),
        lambda: blit_raw(edge, b"\x10" * 8, 8, 1, 0, 0),
        lambda: blit_raw(edge, b"\0" * 8, 7, 1, 0, 0),
        lambda: blit_raw(edge, b"\0" * 8, 8, 1, -1, 0),
        lambda: blit_raw(edge, b"\0" * 8, 8, 1, 80, 0),
        lambda: blit_raw(edge, b"\0" * 8, 8, 1, 0, -1),
        lambda: blit_raw(edge, b"\0" * 8, 8, 1, 0, 400),
    ):
        try:
            action()
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid raw blit accepted")
    first = bytearray(48)
    first[7], first[18:21] = 11, b"\x0f" * 3
    second = first.copy()
    second[21:24] = b"\x0f" * 3
    events, counts, irqs = presentation_events(bytes(first), bytes(second))
    draw = [e for e in events if e["kind"] == "draw"]
    fade = [e for e in events if e["kind"] == "palette" and e["stage"] == "FadeOut"]
    for condition, name in (
        ((counts, irqs) == (348, 1710), "bounded prefix budget"),
        (len(draw) == 1 and draw[0]["irqOffset"] == 750, "signature follows52a2"),
        (len(fade) == 16 and [e["irqOffset"] for e in fade] == list(range(1330, 1710, 25)),
         "fade1-plus4 count waits including final no-change"),
        (fade[0]["brgHex"] == bytes(a - (a > 0) for a in second).hex(), "first fade step"),
        (not fade[-1]["changed"] and fade[-1]["brgHex"] == bytes(48).hex(), "final no-change"),
        (events[-1]["kind"] == "clear" and events[-1]["irqOffset"] == 1710, "clear only after fade"),
    ):
        require(condition, name)
        checks += 1
    print("PASS opening raw composition self-test: %d assertions; NOT display evidence" % checks)


def audit(root, output):
    builds = Path(__file__).resolve().parent.parent / "Builds"
    require(output.resolve().is_relative_to(builds.resolve()), "output must stay in project Builds")
    source = (root / "OPEN.EXE").read_bytes()
    graph = (root / "OPGRAPH.LZW").read_bytes()
    require(sha(source) == opening.OPEN_SHA and sha(graph) == opening.GRAPH_SHA,
            "two pinned original identities")
    for start, end, digest in (*opening.BODIES, *BODIES):
        require(sha(source[start:end]) == digest, "OPEN body%x" % start)
    for address, encoded in ANCHORS.items():
        data = bytes.fromhex(encoded)
        require(source[address:address + len(data)] == data, "OPEN anchor%x" % address)
    for site, target in CALLS:
        require(opening.near_target(source, site) == target, "OPEN near call%x" % site)
    require(struct.unpack_from("<H", source, 0x49d)[0] + 0x200 == 0x4d2,
            "blitter mode0 is opaque four-plane dispatch, NOT BIOS video mode")
    dictionary, entries, _, _ = opening.ls_entries(graph)
    compressed, size, offset = entries[0]
    block, _ = opening.decode_ls(graph[offset:offset + compressed], size, dictionary)
    pictures, artifacts = [], {}
    for index, (w, h, digest, indices) in enumerate((
        (208, 112, "00548471bc26b6a1f429e26acb62aaca2eed2a1dda6371a1978570a85f0769e8", [0, 2]),
        (208, 24, "c3c1e8838efc8a632ac6162c48558d05335d58fedf0d9b35f0079e015d64e0d5", [0, 7]),
    )):
        width, height, pixels, _ = opening.decode_picture(opening.subpictures(block)[index][1])
        require((width, height) == (w, h) and sha(pixels) == digest and
                sorted(set(pixels)) == indices, "pinned subpicture dimensions/indices/identity")
        pictures.append(pixels)
        artifacts["opening-subpicture%d.indices" % index] = pixels
    target = source[opening.DS + 0x2d6:opening.DS + 0x306]
    require(target[:3] == bytes(3) and target[6:9] == bytes([0, 11, 0]) and
            target[21:24] == b"\x0f" * 3, "NORMAL target2 background/logo/signature entries")
    first_target = source[opening.DS + 0x2a6:opening.DS + 0x2d6]
    events, counts, irqs = presentation_events(first_target, target)
    require((counts, irqs) == (348, 1710), "pinned no-input/zero-host-cost prefix budget")
    buffer = bytearray(WIDTH * ROWS)
    snapshots = []
    for index, y in ((0, 96), (1, 224)):
        blit_raw(buffer, pictures[index], 208, 112 if index == 0 else 24, 27, y)
        label = "logo" if index == 0 else "logo-signature"
        raw_name = "opening-%s-RAW-VRAM.indices" % label
        png_name = "opening-%s-RAW-VRAM.png" % label
        artifacts[raw_name] = bytes(buffer)
        artifacts[png_name] = opening.palette.indexed_png(WIDTH, ROWS, buffer,
            opening.palette.table_to_dac(target), "CONDITIONAL NORMAL RAW VRAM; NOT DISPLAY/CRT")
        snapshots.append({"stage": label, "indices": raw_name, "preview": png_name})
    artifacts["opening-prefix-cleared-RAW-VRAM.indices"] = bytes(WIDTH * ROWS)
    report = {
        "kind": "bounded-raw-vram-logo-signature-not-display",
        "events": events, "requestedCounts": counts, "idealInterrupts": irqs,
        "timelineScope": "5548 prefix only from drawn logo through5654 clear; no input, instruction/I/O/audio/async cost. No original execution or whole opening duration.",
        "biosPaletteMapping": "Reachable8780->4dc2->1970: INT10 AX1000, BL=BH=0..15 identity palette registers. NOT mode set/display start.",
        "semanticEvidence": "Hashes/near-call checks are byte correspondence, not a CFG/CPU proof. Chain/fade/input/audio labels use bounded manual disassembly; indirect writers remain unaudited.",
        "sources": {"OPEN.EXE": opening.OPEN_SHA, "OPGRAPH.LZW": opening.GRAPH_SHA},
        "bodies": [{"start": a, "end": b, "sha256": h} for a, b, h in (*opening.BODIES, *BODIES)],
        "anchors": [{"fileOffset": a, "hex": h} for a, h in ANCHORS.items()],
        "nearCalls": [{"site": a, "target": b} for a, b in CALLS],
        "video": {"biosModeKnown": False, "displayStartKnown": False,
                  "rawBytesPerPlane": 38400, "rawRowBytes": 80, "addressedRows": 480,
                  "logicalYBias": 40, "crtcAspectKnown": False,
                  "scope": "A000 planar addressing/clear span, NOT proof of mode12 or CRTC start0. Initializer/helper/indirect/BIOS/driver writers are not exhaustively closed."},
        "draws": [
            {"record": 0, "subpicture": 0, "logicalRect": [216, 96, 208, 112],
             "rawVramRect": [216, 136, 208, 112], "planeByteOffset": 10907, "mode": 0},
            {"record": 0, "subpicture": 1, "logicalRect": [216, 224, 208, 24],
             "rawVramRect": [216, 264, 208, 24], "planeByteOffset": 21147, "mode": 0}],
        "chain": ["5548 ->4fe2 black target ->a10 clear ->load FAT0 and13",
                  "559b subpicture0 ->4b05 decode ->55dc opaque draw",
                  "55e4 reset countdown ->55eb audio request0 ->55ef52a2",
                  "55f7 memory handle ->5600 subpicture1 ->561d4b05 decode ->5641 opaque draw",
                  "564b51d5 wait120 (Escape exits OPEN) ->564f52cd fade ->5654a10 clear"],
        "paletteScope": "DS5c=0 NORMAL target2 only; logo uses0/2, signature0/7. 52a2 index7 ramp cannot reveal signature before it is drawn.",
        "snapshots": snapshots,
        "artifacts": [{"path": n, "sha256": sha(c)} for n, c in artifacts.items()],
        "limits": ["Not a new callback/FAT1 screen; signature is added to the retained logo in callback0.",
                   "Conditional static memory result: ordinary planar VGA, DF0, successful I/O/decode, no asynchronous writers; not CPU execution.",
                   "No chosen display start, visible-screen crop, CRT position/aspect, seconds, music playback, or whole opening.",
                   "OriginalOpeningLogo52a2 and modern manual naming are unchanged; no Player integration."]}
    output.mkdir(parents=True, exist_ok=True)
    for name, data in artifacts.items():
        (output / name).write_bytes(data)
    (output / "opening-display-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS opening static display boundary: 2 originals, %d body checks, %d anchors, %d near calls; 2 raw snapshots; BIOS mode/CRTC start UNKNOWN" %
          (len(opening.BODIES) + len(BODIES), len(ANCHORS), len(CALLS)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        audit(args.root, args.output)
