"""Bounded next OPEN credit card5657..56bf, not an intro/visible-display proof.

Fixed original inputs only OPEN/OPGRAPH/FMDRV; never execute them/read saves.
Requires conditional DSf6=file table and DS5c=0, black entry, successful decode,
ordinary planar VGA/DF0, no input/CPU/I/O/audio/async cost. No normal Player hook.
"""
import argparse
from importlib.util import module_from_spec, spec_from_file_location
import json
from pathlib import Path

_spec = spec_from_file_location("display", Path(__file__).with_name("Trace-OriginalOpeningDisplay.py"))
display = module_from_spec(_spec)
_spec.loader.exec_module(display)
opening, logo = display.opening, display.logo
require, sha = opening.require, opening.sha
BODIES = (
    (0x5657, 0x56bf, "3c9e4c4238da723b4a323b22f041d820e62db3a31ce355a012ad57a17f2b3280"),
    (0x4fd9, 0x4fe2, "e919ca94486bef42a701995c07274aea85517ea34d35db13a0d4772ff3d76c0d"),
    (0x52e4, 0x52f2, "f21483e014f9463dc9840c090fefcfdda7e8522a32d79069357ead5588a6e529"),
    (0x4fbc, 0x4fd9, "c201ea842cee4e60e63e63fcd406966923f9a67e5349673d99acd99c76df75d3"),
)
CALLS = ((0x5665, 0x524e), (0x5682, 0x4b05), (0x56a4, 0x5ce),
         (0x56ac, 0x4fd9), (0x56b3, 0x51d5), (0x56b7, 0x52e4), (0x56bc, 0xa10),
         (0x4fde, 0x4fbc), (0x4fce, 0x4f0d), (0x4fc7, 0x4a5d), (0x52ea, 0x4f0d))
TABLE_HEX = "0000000d0004000d040c0f0406000a0f000a000f0a0d0f0e000000000000000000000000000000000000000000000000"
PIXEL_SHA = "3ce3ac07452015fb77333759c10e82aa321241cfdc6e3400b35bcb187c9e8ebb"


def credit_events(target):
    """4fd9/4fbc adds wait1 after every changed call, NOT52a2's wait4.

    52e4 fade-out has only4f0d's internal wait1, NOT52cd's extra wait4.
    Both directions include the final unchanged4f0d call and its internal wait1.
    """
    events, counts, irqs, current = [], 0, 0, bytes(48)

    def wait(count, purpose):
        nonlocal counts, irqs
        timer = logo.Countdown()
        timer.add_request(count)
        n = timer.until_zero()
        events.append({"kind": "wait", "irqOffset": irqs, "countOffset": counts,
                       "request": count, "irqs": n, "purpose": purpose})
        counts += count
        irqs += n

    for stage, dest in (("FadeIn", target), ("FadeOut", bytes(48))):
        if stage == "FadeOut":
            events.append({"kind": "stage", "stage": "Hold", "irqOffset": irqs,
                           "brgHex": current.hex()})
            wait(120, "56b351d5; excludes input flush/release/Escape/host cost")
        while True:
            current, changed = logo.palette_step(current, dest)
            events.append({"kind": "palette", "stage": stage, "irqOffset": irqs,
                           "countOffset": counts, "brgHex": current.hex(), "changed": changed})
            wait(1, "4f0d internal including no-change")
            if not changed:
                break
            if stage == "FadeIn":
                wait(1, "4fbc extra after changed; NOT wait4")
    events.append({"kind": "clear", "stage": "Cleared", "irqOffset": irqs,
                   "brgHex": current.hex()})
    return events, counts, irqs


def self_test():
    checks = 0
    for m in range(16):
        target = bytes([m]) * 48
        events, counts, irqs = credit_events(target)
        palettes = [e for e in events if e["kind"] == "palette"]
        require((counts, irqs) == (3 * m + 122, 15 * m + 590), "independent uniform budget")
        checks += 1
        require(len(palettes) == 2 * (m + 1) and sum(e["changed"] for e in palettes) == 2 * m,
                "pre-step changed and final unchanged calls")
        checks += 1
        hold = next(e for e in events if e["kind"] == "stage")
        require(hold["irqOffset"] == 10 * m + 5 and hold["brgHex"] == target.hex(), "hold boundary")
        checks += 1
        require(palettes[-1]["brgHex"] == bytes(48).hex() and not palettes[-1]["changed"],
                "fade final no-change")
        checks += 1
    buffer = bytearray(display.WIDTH * display.ROWS)
    display.blit_raw(buffer, bytes([7]) * 9600, 400, 24, 15, 174)
    for y in range(480):
        for x in range(640):
            require(buffer[y * 640 + x] == (7 if 120 <= x < 520 and 214 <= y < 238 else 0),
                    "independent full raw rectangle oracle")
            checks += 1
    print("PASS opening credit self-test:%d assertions; conditional table/no original execution" % checks)


def audit(root, output):
    builds = Path(__file__).resolve().parent.parent / "Builds"
    require(output.resolve().is_relative_to(builds.resolve()), "output must stay in project Builds")
    source = (root / "OPEN.EXE").read_bytes()
    graph = (root / "OPGRAPH.LZW").read_bytes()
    driver = (root / "FMDRV.COM").read_bytes()
    require(sha(source) == opening.OPEN_SHA and sha(graph) == opening.GRAPH_SHA and
            sha(driver) == logo.DRIVER_SHA, "3 fixed source identities")
    for a, b, digest in (*BODIES, *logo.OPEN_BODIES):
        require(sha(source[a:b]) == digest, "OPEN body%x" % a)
    for a, b, digest in logo.DRIVER_BODIES:
        require(sha(driver[a - 0x100:b - 0x100]) == digest, "FMDRV body%x" % a)
    for a, b in CALLS:
        require(opening.near_target(source, a) == b, "credit near call%x" % a)
    anchors = {0x5661: "b803000ee8e6fb",
               0x5692: "b9180051b9320051b9ae0051b90f0051900ee827af",
               0x56af: "b878000ee81ffb0ee82afc900ee851b3"}
    for a, encoded in anchors.items():
        raw = bytes.fromhex(encoded)
        require(source[a:a + len(raw)] == raw, "credit anchor%x" % a)
    target = source[opening.DS + 0xf6:opening.DS + 0x126]
    require(target.hex() == TABLE_HEX, "pinned FILE DSf6 table, not runtime mutation proof")
    dictionary, entries, _, _ = opening.ls_entries(graph)
    n, z, p = entries[0]
    block, _ = opening.decode_ls(graph[p:p + n], z, dictionary)
    w, h, pixels, _ = opening.decode_picture(opening.subpictures(block)[3][1])
    require((w, h) == (400, 24) and sha(pixels) == PIXEL_SHA and sorted(set(pixels)) == [0, 7],
            "record0 subpicture3 dimensions/indices/identity")
    events, counts, irqs = credit_events(target)
    require((counts, irqs) == (167, 815), "pinned conditional card budget")
    buffer = bytearray(640 * 480)
    display.blit_raw(buffer, pixels, w, h, 15, 174)
    artifacts = {"opening-credit-subpicture3.indices": pixels,
                 "opening-credit-RAW-VRAM.indices": bytes(buffer),
                 "opening-credit-target-FILE-TABLE-RAW.png": opening.palette.indexed_png(
                     640, 480, buffer, opening.palette.table_to_dac(target),
                     "CONDITIONAL DSf6 FILE TABLE / NORMAL / RAW VRAM; NOT DISPLAY PROOF")}
    report = {"kind": "bounded-credit5657-56bf-conditional-file-palette-not-player",
              "sources": {"OPEN.EXE": opening.OPEN_SHA, "OPGRAPH.LZW": opening.GRAPH_SHA,
                          "FMDRV.COM": logo.DRIVER_SHA},
              "bodies": [{"start": a, "end": b, "sha256": h} for a, b, h in (*BODIES, *logo.OPEN_BODIES)],
              "driverBodies": [{"comStart": a, "comEnd": b, "sha256": h} for a, b, h in logo.DRIVER_BODIES],
              "nearCalls": [{"siteFile": a, "targetFile": b} for a, b in CALLS],
              "anchors": [{"fileOffset": a, "hex": h} for a, h in anchors.items()],
              "draw": {"record": 0, "subpicture": 3, "logicalRect": [120, 174, 400, 24],
                       "rawRect": [120, 214, 400, 24], "mode": 0, "planeByteOffset": 17135},
              "targetBrgHex": target.hex(), "requestedCounts": counts, "idealInterrupts": irqs,
              "events": events, "artifacts": [{"path": n, "sha256": sha(data)} for n, data in artifacts.items()],
              "limits": ["Black/cleared entry after5654; isolated5657..56bf only, not wholecallback0 or next callback.",
                         "DSf6 assumed equal pinned FILE table and DS5c=0 NORMAL; target runtime/transitive/async writers NOT closed.",
                         "Local helpers/arguments manually interpreted; byte pins/calls are NOT a CPU/CFG execution proof.",
                         "Mode0 opaque four-plane copies. RAW640x480 is address span, not inherited display origin/aspect proof.",
                         "No input, CPU, I/O, audio, async cost or seconds. Next card has different fades from previous logo.",
                         "No Player/normal intro integration, source text transcription, save or original execution claim."]}
    output.mkdir(parents=True, exist_ok=True)
    for n, data in artifacts.items():
        (output / n).write_bytes(data)
    (output / "opening-credit-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS opening credit static audit:3 originals,11 OPEN bodies,5 driver bodies,11 calls,3 anchors;subpicture3 400x24;conditional167counts/815IRQs;3 artifacts")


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
