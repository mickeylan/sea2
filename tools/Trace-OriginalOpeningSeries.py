"""Bounded OPEN56bf..57ce raw-tail composition, not normal intro/BIOS emulation.

Only pinned OPEN/OPGRAPH/FMDRV reads; no original execution or saves. Models
successful DOS reads/decodes, cleared black entry, ordinary VGA/DF0/DS5c=0,
explicit ideal IRQs without input/CPU/I/O/audio/async cost. No visible-origin proof.
"""
import argparse
from collections import Counter
from importlib.util import module_from_spec, spec_from_file_location
import json
from pathlib import Path
import struct

_spec = spec_from_file_location("logo", Path(__file__).with_name("Trace-OriginalOpeningLogo.py"))
logo = module_from_spec(_spec)
_spec.loader.exec_module(logo)
opening = logo.opening
require, sha = opening.require, opening.sha
BODIES = (
    (0x56bf, 0x57ce, "251772fa2da501d7842450b43320092fb261138616055c707835dc8137af36f1"),
    (0x4b2d, 0x4b55, "853ab3d33210d4e42b210373b67c4e5be3e156cfa38d99d59400a4ac12f4a5a1"),
    (0x1713, 0x1956, "8997cc8e0fc15e3d442089a6d11a00eab032d927af07d030d17757ba70c8ad2e"),
    (0x13c5, 0x13da, "a5c4aee3f41600738f0d36c729267556790452a282eb572891350a257bb815d1"),
    (0x75e, 0x772, "b522c7fe36ef501c2ee3918149f9983ca42d510efb7b1bcacc7c73fa3f5020d1"),
    (0x649, 0x6dd, "05619f8f23a20fbd53b4f965b96d89fe746b8d1c7e201ccb35d5c0329b93b667"),
    (0x32e, 0x383, "8ce276e62537ca8aeb6900dff93812a26fb804e1ce30c8144a3f9d1b8907d870"),
    (0x2aa, 0x2dd, "780c33c6b441c1b9bcdd02c4dd4d786d5d172a94ef8c36281a5ed699a27ad8d7"),
    (0x25b, 0x2aa, "a40567d54a91be68816c544fe51426658ecc34f9e44ec76887dce07bf01451d0"),
)
CALLS = ((0x56d0, 0x2aa), (0x56ed, 0x25b), (0x5711, 0x4b2d), (0x5732, 0x75e),
         (0x5749, 0x2aa), (0x5766, 0x25b), (0x578a, 0x4b2d), (0x57ab, 0x75e),
         (0x57b2, 0x52a2), (0x57b9, 0x51d5), (0x57bd, 0x52e4),
         (0x57c2, 0xa10), (0x57c9, 0x51d5), (0x4b4c, 0x1713), (0x76c, 0x649))
RESOURCES = ((0x72d91, 0x338, 144, 56, 248, 132,
              "45c7fa7ca84926f1e9998b70b48ece23401337ad612e2ee1392890e770f01f7a"),
             (0x730c9, 0x57b, 384, 40, 128, 188,
              "065b80fb59351a42957537f0ae9fbe6652902137906e5a970dca314e52acf34f"))


def decode_three_plane(data):
    """1713: LE dimensions, packed12-bit literals; NO16-byte dictionary.

    Compact width/4 history; horizontal1..4groups or vertical1..4rows. Strict
    successful four-pixel-aligned subset, no unwritten reads, clipping or repairs.
    Vertical refs must preserve nibble parity: original1826..18a2 chooses source
    nibble by DEST parity only. Odd group displacement is outside this model.
    Expanded groups are an abstraction of original alternating high/low nibbles
    in triplets of plane bytes, not an execution of its instructions.
    """
    require(len(data) >= 4, "three-plane dimensions")
    w, h = struct.unpack_from("<HH", data)
    require(0 < w <= 640 and w % 4 == 0 and 0 < h <= 400, "three-plane dimensions")
    groups, stride, pos, stats = [], w // 4, 4, Counter()

    def byte():
        nonlocal pos
        require(pos < len(data), "truncated three-plane packet")
        value = data[pos]
        pos += 1
        return value

    for _ in range(h):
        column = 0
        while column < stride:
            command = byte()
            if command & 128:
                length = (command & 15) + 1
                distance = (((command >> 4) & 3) + 1) * (stride if command & 64 else 1)
                if command & 64:
                    require(distance % 2 == 0, "unsupported vertical nibble parity mismatch")
                pattern = None
                stats["vertical" if command & 64 else "horizontal"] += 1
            else:
                length = ((command >> 4) & 7) + 1
                pattern = ((command & 15) << 8) | byte()
                stats["literal"] += 1
            require(column + length <= stride, "three-plane row overrun")
            for _ in range(length):
                if pattern is None:
                    require(distance <= len(groups), "unwritten three-plane history")
                    value = groups[-distance]
                else:
                    value = pattern
                groups.append(value)
            column += length
    require(pos == len(data), "unconsumed three-plane bytes")
    pixels = bytes(sum(1 << p for p in range(3) if word & (1 << (4 * p + 3 - x)))
                   for word in groups for x in range(4))
    return w, h, pixels, dict(stats)


def blit_three_plane(raw, pixels, w, h, x, y):
    require(len(raw) == 640 * 480 and len(pixels) == w * h and
            w > 0 and h > 0 and 0 <= x <= 640 - w and 0 <= y <= 400 - h and
            max(pixels) <= 7, "three-plane composition bounds")
    for row in range(h):
        for col in range(w):
            dest = (y + 40 + row) * 640 + x + col
            raw[dest] = (raw[dest] & 8) | pixels[row * w + col]


def series_events(first, second):
    events, counts, irqs = logo.logo_sequence(first, second)
    for event in events:
        if event["kind"] == "palette":
            event["stage"] = ("FadeIn", "Reveal")[event["stage"]]
    current = second

    def wait(n, purpose):
        nonlocal counts, irqs
        timer = logo.Countdown()
        timer.add_request(n)
        needed = timer.until_zero()
        events.append({"kind": "wait", "irqOffset": irqs, "countOffset": counts,
                       "request": n, "irqs": needed, "purpose": purpose})
        counts += n
        irqs += needed

    events.append({"kind": "stage", "stage": "Hold", "irqOffset": irqs,
                   "brgHex": current.hex()})
    wait(120, "57b9->51d5 excludes input/release/Escape and host cost")
    while True:
        current, changed = logo.palette_step(current, bytes(48))
        events.append({"kind": "palette", "stage": "FadeOut", "irqOffset": irqs,
                       "brgHex": current.hex(), "changed": changed})
        wait(1, "52e4 internal wait1 ONLY, including final no-change")
        if not changed:
            break
    events.append({"kind": "clear", "stage": "ClearHold", "irqOffset": irqs,
                   "brgHex": current.hex()})
    wait(60, "57c9->51d5 AFTER clear, not callback1")
    events.append({"kind": "complete", "stage": "Complete", "irqOffset": irqs,
                   "brgHex": current.hex()})
    return events, counts, irqs


def self_test():
    checks = 0
    def packet(w, h, body):
        return struct.pack("<HH", w, h) + body
    def vector(n):
        return bytes(((n >> (3 - x)) & 1) | (((n >> (7 - x)) & 1) << 1) |
                     (((n >> (11 - x)) & 1) << 2) for x in range(4))
    def literal(n, length=1):
        return bytes([((length - 1) << 4) | (n >> 8), n & 255])
    for word in range(4096):
        for run in range(1, 9):
            require(decode_three_plane(packet(4 * run, 1, literal(word, run)))[2] ==
                    vector(word) * run, "all12-bit literals and8run lengths")
            checks += 1
    # Nonconstant history, odd/even destination & source group parity, overlap,
    # 1..4 distances and1..16 runs across original packed-plane nibble cases.
    seeds = (0x124, 0x842, 0x731, 0xabc, 0xdef)
    for prefix in (4, 5):
        for distance in range(1, 5):
            for run in range(1, 17):
                for vertical in (False, True):
                    if vertical:
                        # Even stride preserves source/destination nibble parity,
                        # as in both actual resources (36/96 groups per row).
                        w, h = 8 * run, distance + 1
                        body = (literal(seeds[0]) + literal(seeds[1])) * run * distance
                        expected = (vector(seeds[0]) + vector(seeds[1])) * run * (distance + 1)
                    else:
                        w, h = 4 * (prefix + run), 1
                        body = b"".join(literal(n) for n in seeds[:prefix])
                        words = list(seeds[:prefix])
                        for _ in range(run):
                            words.append(words[-distance])
                        expected = b"".join(vector(n) for n in words)
                    command = (0xc0 if vertical else 0x80) | ((distance - 1) << 4) | (run - 1)
                    copies = bytes([command]) * (2 if vertical else 1)
                    require(decode_three_plane(packet(w, h, body + copies))[2] ==
                            expected, "packed odd/even and overlapping reference oracle")
                    checks += 1
    require(decode_three_plane(packet(4, 3, literal(seeds[0]) + literal(seeds[1]) + b"\xd0"))[2] ==
            vector(seeds[0]) + vector(seeds[1]) + vector(seeds[0]), "oddstride/even-row distance preserves parity")
    checks += 1
    for bad in (packet(4, 2, literal(seeds[0]) + b"\xc0"), b"", packet(3, 1, b""), packet(4, 0, b""), packet(4, 1, b"\x00"),
                packet(4, 1, b"\x80"), packet(4, 1, b"\xc0"),
                packet(4, 1, b"\x10\0"), packet(4, 1, b"\0\0\0")):
        try:
            decode_three_plane(bad)
        except ValueError:
            checks += 1
        else:
            raise ValueError("invalid stream accepted")
    for high in (0, 8):
        raw = bytearray([high | 7]) * (640 * 480)
        blit_three_plane(raw, bytes([0, 1, 2, 7]) * 6, 8, 3, 248, 132)
        for y in range(480):
            for x in range(640):
                expected = high | ((0, 1, 2, 7)[(x - 248) % 4] if
                                   248 <= x < 256 and 172 <= y < 175 else 7)
                require(raw[y * 640 + x] == expected, "lower3planes overwritten, plane8 retained")
                checks += 1
    first = bytes.fromhex("000000000000000b000000000000000000000f0f0f000000000000000000000000000000000000000000000000000000")
    second = bytearray(first)
    second[21:24] = b"\x0f" * 3
    events, counts, irqs = series_events(first, bytes(second))
    require((counts, irqs) == (348, 1700), "52a2+120+FASTfade+clear+60 budgets")
    require([(e["stage"], e["irqOffset"]) for e in events if e["kind"] in
             ("stage", "clear", "complete")] ==
            [("Hold", 750), ("ClearHold", 1410), ("Complete", 1700)], "post-clear wait60")
    checks += 2
    print("PASS opening series self-test:%d assertions;strict3plane codec/retained plane8/ideal timeline" % checks)


def audit(root, output):
    builds = Path(__file__).resolve().parent.parent / "Builds"
    require(output.resolve().is_relative_to(builds.resolve()), "output inside project Builds")
    source = (root / "OPEN.EXE").read_bytes()
    graph = (root / "OPGRAPH.LZW").read_bytes()
    driver = (root / "FMDRV.COM").read_bytes()
    require(sha(source) == opening.OPEN_SHA and sha(graph) == opening.GRAPH_SHA and
            sha(driver) == logo.DRIVER_SHA, "3 fixed original identities")
    for a, b, digest in (*BODIES, *logo.OPEN_BODIES):
        require(sha(source[a:b]) == digest, "OPEN body%x" % a)
    for a, b, digest in logo.DRIVER_BODIES:
        require(sha(driver[a - 0x100:b - 0x100]) == digest, "driver body%x" % a)
    for a, b in CALLS:
        require(opening.near_target(source, a) == b, "near call%x" % a)
    require(source[0x63f:0x649].hex() == "7404dd04e104e5041505", "mode0 table->674 threeplanes")
    first = source[opening.DS + 0x2a6:opening.DS + 0x2d6]
    second = source[opening.DS + 0x2d6:opening.DS + 0x306]
    expect = bytearray(48)
    expect[7], expect[18:21] = 11, b"\x0f" * 3
    require(first == expect, "DS2a6 FILE target")
    expect[21:24] = b"\x0f" * 3
    require(second == expect, "DS2d6 FILE target")
    raw, artifacts, resources = bytearray(640 * 480), {}, []
    for i, (offset, length, w, h, x, y, digest) in enumerate(RESOURCES):
        data = graph[offset:offset + length]
        require(len(data) == length and sha(data) == digest, "fixed raw resource span")
        dw, dh, pixels, stats = decode_three_plane(data)
        require((dw, dh) == (w, h), "raw resource header dimensions agree draw ABI")
        blit_three_plane(raw, pixels, w, h, x, y)
        name = "opening-series-part%d.indices" % i
        artifacts[name] = pixels
        resources.append({"offset": offset, "length": length, "sourceSha256": digest,
                          "width": w, "height": h, "logicalX": x, "logicalY": y,
                          "rawY": y + 40, "planeByteOffset": (y + 40) * 80 + x // 8,
                          "pixelSha256": sha(pixels), "indexSet": sorted(set(pixels)), "stats": stats})
    events, counts, irqs = series_events(first, second)
    require((counts, irqs) == (348, 1700), "bounded series ideal budget")
    artifacts["opening-series-RAW-VRAM.indices"] = bytes(raw)
    for label, table in (("target1", first), ("target2", second)):
        artifacts["opening-series-%s-CONDITIONAL-RAW.png" % label] = opening.palette.indexed_png(
            640, 480, raw, opening.palette.table_to_dac(table),
            "CONDITIONAL FILE PALETTE / RAW MEMORY / NOT ORIGINAL DISPLAY")
    report = {"kind": "bounded-series56bf-57ce-threeplane-conditional-not-player",
              "sources": {"OPEN.EXE": opening.OPEN_SHA, "OPGRAPH.LZW": opening.GRAPH_SHA,
                          "FMDRV.COM": logo.DRIVER_SHA},
              "bodies": [{"start": a, "end": b, "sha256": h} for a, b, h in (*BODIES, *logo.OPEN_BODIES)],
              "driverBodies": [{"comStart": a, "comEnd": b, "sha256": h} for a, b, h in logo.DRIVER_BODIES],
              "nearCalls": [{"siteFile": a, "targetFile": b} for a, b in CALLS],
              "resources": resources, "target1BrgHex": first.hex(), "target2BrgHex": second.hex(),
              "requestedCounts": counts, "idealInterrupts": irqs, "events": events,
              "rawTailClassifiedRange": [0x72d91, 0x73644],
              "remainingUnclassifiedTailRange": [442985, 0x72d91],
              "artifacts": [{"path": n, "sha256": sha(data)} for n, data in artifacts.items()],
              "limits": ["Isolated56bf..57ce after cleared entry; NOT complete callback0 or callback1/player.",
                         "75e mode0 replaces planes1/2/4 and RETAINS plane8. Black clear-entry makes it zero here.",
                         "Raw tail direct seek/read, no FAT/subpicture index or LS decoding.1713 !=13da.",
                         "Vertical odd-group displacements rejected: original source nibble follows DEST parity only; not generalized to unsupported widths.",
                         "FILE DS2a6/2d6 and DS5c=0 assumed; runtime/transitive/async table writers unclosed.",
                         "Manual local semantics plus byte/call pins, NOT CPU/CFG execution proof.",
                         "RAW640x480 address span/+40 not proven CRT origin/aspect or original visible screenshot.",
                         "Ideal IRQs/counts exclude input/Escape/release,CPU,decode,I/O,audio,async cost; no seconds.",
                         "Windows uses engine pixel rendering, never BIOS INT10 or execution of original binaries."]}
    output.mkdir(parents=True, exist_ok=True)
    for n, data in artifacts.items():
        (output / n).write_bytes(data)
    (output / "opening-series-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS opening series static audit:3 originals,16 OPEN bodies,5driver bodies,15calls;2 strict raw resources;348counts/1700idealIRQs;5artifacts")
    for resource in resources:
        print("  part%x:%dx%d indices%s SHA%s" % (resource["offset"], resource["width"], resource["height"],
                                                   resource["indexSet"], resource["pixelSha256"]))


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
