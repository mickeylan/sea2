"""Bounded static KOEI logo placement/fade model; NOT an intro player or CPU emulator.

Reads only pinned OPEN.EXE, OPGRAPH.LZW and FMDRV.COM. Writes project evidence.
Logical640x400 previews are a crop convention, not proof of CRT/display start.
Counts and IRQs omit decoding, I/O, audio, instruction cost and asynchronous work.
"""
import argparse
from importlib.util import module_from_spec, spec_from_file_location
import json
from pathlib import Path
import struct

_spec = spec_from_file_location("opening", Path(__file__).with_name("Extract-OriginalOpening.py"))
opening = module_from_spec(_spec)
_spec.loader.exec_module(opening)
require, sha, palette = opening.require, opening.sha, opening.palette
DRIVER_SHA = "eec697595070ee6aae0fdd520e27e4e5849f5123584e1c3a99171f4b845418fe"
OPEN_BODIES = (
    (0x4a7, 0x545, "06babf6383811f125f0de66136b070fcf9d9fb0faebf5d3fe8f2725ff6664d85"),
    (0x5ce, 0x5dd, "75a15f22abe242b6928b29b84b0c114394df187c256fe3cee4d6b45c759ff4c7"),
    (0xa10, 0xa37, "80b5f89b18d004e8ff912f919e6b66bce9b7d43014f90ae9da3e7dddd2b9f30d"),
    (0x4a5d, 0x4a71, "0a980840b39613a4c0c292a37c68eb9edefeb1b818b9a184b7bc8607fa88453e"),
    (0x4fbc, 0x4feb, "d36991fcca28c66cc143312c3de698da5dbf0b92c6b9dc11cb0b89052f94105b"),
    (0x52a2, 0x52f2, "f3a207361b3fd0dd481fd3d7aca308feaf49b79485a022e0af407212fb027d9d"),
    (0x19f0, 0x1a3c, "6de34abd68bad34ce1910363b8c9a31b37c17dd90489f06b5e0d35e928adf048"),
)
# Driver addresses are COM memory offsets (file offset = address-0x100).
DRIVER_BODIES = (
    (0x13e, 0x197, "29cf1908e06847c74394d5a45aa9175e2de2d04546fc6cf06845d369aa2e86fa"),
    (0x197, 0x1d0, "7f54ea6a4e573afc9245c97652cd3a22836b731b96d5856913667abdb8e25ff2"),
    (0x1d0, 0x245, "6ce4d769c243c34cbfabf28a9587cd1a0bd74da3555a94bd3cd82426c8aff96c"),
    (0x129b, 0x12cf, "296cd7d404472b4a111ad6a7a41c03ac09ab604a5a8b370ba3f031c8b964a1f3"),
    (0x142e, 0x143a, "f35424bf85200e86600dd5db70a3ab508ca2454c22d5bd13881f59661da978b5"),
)


def palette_step(current, target):
    require(len(current) == len(target) == 48 and max(current + target) <= 15,
            "48 nibble palette components")
    changed = current != target  # 4f0d reports PRE-step difference, not post-step.
    return bytes(a + (a < b) - (a > b) for a, b in zip(current, target)), changed


class Countdown:
    """FMDRV F1 countdown subset: saturating word, byte phase; no IRQ/music emulator."""
    def __init__(self, value=0, phase=0):
        require(0 <= value <= 65535 and 0 <= phase <= 255, "countdown state")
        self.value, self.phase = value, phase

    def add_request(self, count):
        require(0 <= count <= 65535, "word request")
        self.value = (self.value + count) & 65535
        self.phase = 0  # F101 write always resets phase, including add-zero.

    def interrupts(self, count):
        require(count >= 0, "nonnegative interrupt count")
        carries, self.phase = divmod(self.phase + 53 * count, 256)
        self.value = max(0, self.value - carries)

    def until_zero(self):
        if not self.value:
            return 0
        return (256 * self.value - self.phase + 52) // 53


def logo_sequence(first, second):
    """52a2 only, black entry, no input/host cost; final no-change calls still wait1."""
    current, counts, irqs, events = bytes(48), 0, 0, []

    def wait(count, purpose):
        nonlocal counts, irqs
        timer = Countdown()
        timer.add_request(count)
        needed = timer.until_zero()
        events.append({"kind": "wait", "countOffset": counts, "irqOffset": irqs,
                       "request": count, "irqs": needed, "purpose": purpose})
        counts += count
        irqs += needed

    for stage, target in enumerate((first, second)):
        while True:
            current, changed = palette_step(current, target)
            events.append({"kind": "palette", "stage": stage, "countOffset": counts,
                           "irqOffset": irqs, "changed": changed, "brgHex": current.hex()})
            wait(1, "4f0d always calls 4a5d(1)")
            if not changed:
                break
            if stage == 0:
                wait(4, "52a4 after changed, including final changing step")
        if stage == 0:
            wait(60, "52b8 between targets")
    return events, counts, irqs


def self_test():
    checks = 0
    for a in range(16):
        for b in range(16):
            result, changed = palette_step(bytes([a]) * 48, bytes([b]) * 48)
            require(result == bytes([a + (a < b) - (a > b)]) * 48 and changed == (a != b),
                    "component step and pre-step changed flag")
            checks += 1
    # Independent interrupt-by-interrupt oracle, all phases, four word counts.
    for phase in range(256):
        for value in (0, 1, 4, 65535):
            slow_value, slow_phase = value, phase
            timer = Countdown(value, phase)
            for n in range(1, 33):
                slow_phase += 53
                if slow_phase >= 256:
                    slow_phase -= 256
                    slow_value = max(0, slow_value - 1)
                timer.interrupts(1)
                require((timer.value, timer.phase) == (slow_value, slow_phase), "IRQ oracle")
                checks += 1
    for count in (0, 1, 4, 60, 120, 65535):
        timer = Countdown(count)
        n = timer.until_zero()
        if n:
            timer.interrupts(n - 1)
            require(timer.value == 1, "not expired one IRQ early")
            timer.interrupts(1)
        require(timer.value == 0, "expires on computed IRQ")
        checks += 1
    timer = Countdown(65535, 201)
    timer.add_request(1)
    require((timer.value, timer.phase) == (0, 0), "16bit add wraps and resets phase")
    checks += 1
    timer = Countdown(4, 255)
    timer.add_request(0)
    require(timer.value == 4 and timer.phase == 0 and timer.until_zero() == 20,
            "zero request is still a write/reset")
    checks += 1
    first = bytearray(48)
    first[7], first[18:21] = 11, b"\x0f" * 3
    second = first.copy()
    second[21:24] = b"\x0f" * 3
    events, counts, irqs = logo_sequence(bytes(first), bytes(second))
    steps = [e for e in events if e["kind"] == "palette"]
    waits = [e for e in events if e["kind"] == "wait"]
    for condition, name in (
        ((counts, irqs) == (152, 750), "bounded52a2 budgets"),
        (len(steps) == 32 and sum(e["changed"] for e in steps) == 30, "no-change checks"),
        ([e["countOffset"] for e in steps[:16]] == list(range(0, 80, 5)), "first steps"),
        ([e["countOffset"] for e in steps[16:]] == list(range(136, 152)), "second steps"),
        (sum(e["request"] == 1 for e in waits) == 32, "inner waits including no-change"),
        (sum(e["request"] == 4 for e in waits) == 15, "four-count waits"),
        (sum(e["request"] == 60 for e in waits) == 1, "one middle wait"),
        (steps[-1]["brgHex"] == bytes(second).hex() and not steps[-1]["changed"], "final state"),
        ((96 + 40) * 80 + 27 == 10907, "rawVRAM address, not display origin"),
    ):
        require(condition, name)
        checks += 1
    for action in (lambda: palette_step(bytes(47), bytes(48)),
                   lambda: palette_step(bytes([16]) * 48, bytes(48)),
                   lambda: Countdown(-1), lambda: Countdown(0, 256),
                   lambda: Countdown().interrupts(-1), lambda: Countdown().add_request(65536)):
        try:
            action()
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid model input accepted")
    print("PASS opening logo model self-test: %d assertions" % checks)


def extract(root, output):
    source = (root / "OPEN.EXE").read_bytes()
    graph = (root / "OPGRAPH.LZW").read_bytes()
    driver = (root / "FMDRV.COM").read_bytes()
    require(sha(source) == opening.OPEN_SHA and sha(graph) == opening.GRAPH_SHA and
            sha(driver) == DRIVER_SHA, "three pinned original identities")
    for start, end, digest in (*opening.BODIES, *OPEN_BODIES):
        require(sha(source[start:end]) == digest, "OPEN body %x" % start)
    for start, end, digest in DRIVER_BODIES:
        require(sha(driver[start - 256:end - 256]) == digest, "FMDRV body %x" % start)
    anchors = {
        0x55ca: "ba700052ba1a0052bb600053bb1b0053",  # h112,w26bytes,y96,x27bytes
        0x362: "8bc383c028528bd0d1e0d1e003c2d1e0d1e0d1e0d1e0",  # (y+40)*80
        0xa29: "2bffb9004b2bc0f3ab",  # 38400bytes cleared per plane
        0x52a2: "eb07b804000ee82aff8d1ea602",  # wait4 then target1
        0x52b8: "b83c000ee816ff8d1ed602",  # wait60 then target2
        0x4fab: "b80100900ee8aafa",  # final no-change also wait1
    }
    for a, h in anchors.items():
        require(source[a:a + len(bytes.fromhex(h))] == bytes.fromhex(h), "logo anchor%x" % a)
    for site, target in ((0x554b, 0x4fe2), (0x5550, 0xa10), (0x559b, 0x524e),
                         (0x55b8, 0x4b05), (0x55dc, 0x5ce), (0x55e4, 0x4a36),
                         (0x55ef, 0x52a2), (0x5d7, 0x4a7), (0x4aa, 0x32e),
                         (0x4a61, 0x4a46), (0x4a66, 0x1a6d)):
        require(opening.near_target(source, site) == target, "logo call%x" % site)
    require(struct.unpack_from("<H", source, 0x49d)[0] + 0x200 == 0x4d2,
            "mode0 four-plane opaque blit dispatch")
    dictionary, entries, _, _ = opening.ls_entries(graph)
    compressed, size, offset = entries[0]
    block, _ = opening.decode_ls(graph[offset:offset + compressed], size, dictionary)
    width, height, pixels, _ = opening.decode_picture(opening.subpictures(block)[0][1])
    require((width, height) == (208, 112), "logo dimensions match26bytecolumns")
    first = source[opening.DS + 0x2a6:opening.DS + 0x2d6]
    second = source[opening.DS + 0x2d6:opening.DS + 0x306]
    black = source[opening.DS + 0x306:opening.DS + 0x336]
    require(black == bytes(48), "4fe2 black entry target")
    events, counts, irqs = logo_sequence(first, second)
    require((counts, irqs) == (152, 750), "pinned ideal no-host-cost52a2 budget")
    canvas = bytearray(640 * 400)
    for y in range(height):
        canvas[(y + 96) * 640 + 216:(y + 96) * 640 + 424] = pixels[y * width:(y + 1) * width]
    artifacts = {}
    for label, colors in (("black-entry", black), ("target1", first), ("target2", second)):
        name = "opening-logo-%s-LOGICAL-CROP.png" % label
        artifacts[name] = palette.indexed_png(640, 400, canvas, palette.table_to_dac(colors),
            "CONDITIONAL NORMAL LOGICAL CROP; NOT CRT/DISPLAY-START EVIDENCE")
    report = {
        "kind": "bounded-static-logo-count-model-not-player",
        "sources": {"OPEN.EXE": opening.OPEN_SHA, "OPGRAPH.LZW": opening.GRAPH_SHA,
                    "FMDRV.COM": DRIVER_SHA},
        "openBodies": [{"start": a, "end": b, "sha256": h} for a, b, h in (*opening.BODIES, *OPEN_BODIES)],
        "driverBodiesComAddresses": [{"start": a, "end": b, "sha256": h} for a, b, h in DRIVER_BODIES],
        "anchors": [{"fileOffset": a, "hex": h} for a, h in anchors.items()],
        "draw": {"record": 0, "subpicture": 0, "xByteColumn": 27, "yArgument": 96,
                 "widthByteColumns": 26, "height": 112, "logicalRect": [216, 96, 208, 112],
                 "vramPlaneOffset": 10907, "vramY": 136, "displayOriginKnown": False,
                 "scope": "(y+40)*80+xByte;640x400 images are logical crops, not full display screenshots."},
        "timer": {"pitDivisor": 4096, "phaseIncrement": 53, "phaseModulus": 256,
                  "setClearsPhase": True, "counterSaturates": True, "wordAddWraps": True,
                  "ratio": "PITinput/4096*53/256; absolute seconds require oscillator assumption.",
                  "teardown": "197 restores old INT66/INT8 and PITdivisor0000=65536, NOT startup divisor."},
        "blackBrgHex": black.hex(), "firstBrgHex": first.hex(), "secondBrgHex": second.hex(),
        "events": events, "requestedCounts": counts, "idealInterrupts": irqs,
        "budgetScope": "52a2 only; black entry, no input/instruction/I/O/audio cost. Not full callback duration or original runtime.",
        "fadeOut": "52cd uses targetDS306 with wait1 every step and wait4 after changed; not connected directly after52a2 here.",
        "previews": [{"path": n, "sha256": sha(c)} for n, c in artifacts.items()],
        "limits": ["DS5c=0 NORMAL only; complete indirect/asynchronous palette writers not audited.",
                   "No guessed CRT origin/aspect, music, glyphs, full composition or next-screen transition.",
                   "Target2 differs at index7, which may affect no visible pixel of this first subpicture.",
                   "No original execution, save access or runtime screenshot comparison."]}
    output.mkdir(parents=True, exist_ok=True)
    for name, content in artifacts.items():
        (output / name).write_bytes(content)
    (output / "opening-logo-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS opening logo static model:3 sources,21 OPEN bodies,5 driver bodies,6 anchors,11 near calls;52a2 requests152 counts/ideal750 IRQs;3 conditional previews")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        extract(args.root, args.output)
