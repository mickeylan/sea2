"""Compare actual silent preview viewport to separate source/model fixtures.

Entire640x480 viewport, no masks or text exclusions INSIDE it. UI badges outside
viewport require visual inspection. Not original-runtime/whole-intro/music proof.
"""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import re


def load(name):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(name + ".py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


png = load("Test-SelectionPixels")
require = png.require


def compare(expected, screen, rect):
    w, h, rgb = screen
    x, y, width, height = rect
    require(width % 640 == 0 and height == 480 * (width // 640) and
            x >= 0 and y >= 0 and x + width <= w and y + height <= h, "integer viewport bounds")
    require(len(expected) == 640 * 480 * 3, "expected RGB dimensions")
    scale = width // 640
    count = wrong = 0
    for row in range(height):
        for col in range(width):
            a = ((y + row) * w + x + col) * 3
            b = ((row // scale) * 640 + col // scale) * 3
            wrong += rgb[a:a + 3] != expected[b:b + 3]
            count += 1
    return count, wrong


def self_test():
    expected = bytes([10, 20, 30]) * (640 * 480)
    screen = bytearray(expected)
    require(compare(expected, (640, 480, screen), (0, 0, 640, 480)) == (307200, 0), "exact full coverage")
    checks = 1
    for x, y in ((0, 0), (639, 479), (248, 172), (128, 228)):
        altered = screen.copy()
        altered[(y * 640 + x) * 3] ^= 1
        require(compare(expected, (640, 480, altered), (0, 0, 640, 480)) == (307200, 1), "changed/border pixel rejected")
        checks += 1
    require(compare(expected, (640, 480, bytes(len(screen))), (0, 0, 640, 480))[1] == 307200, "blank rejected")
    checks += 1
    print("PASS preview pixel self-test:%dassertions/all307200pixels/no masks" % checks)


def check(directory):
    evidence = Path(__file__).resolve().parent.parent / "Builds/OriginalUiEvidence"
    fixtures = [json.loads((evidence / ("opening-%s-manifest.json" % name)).read_text(encoding="utf-8"))
                for name in ("display", "credit", "series")]
    pattern = (r"PREVIEW_CAPTURE name=([^ ]+) irq=(\d+) elapsedMs=(\d+) requests=(\d+) "
               r"rawSha=([0-9a-f]{64}) palette=([0-9a-f]{96}) rect=(\d+),(\d+),(\d+),(\d+)")
    records = re.findall(pattern, (directory / "player.log").read_text(encoding="utf-8-sig"))
    require(len(records) == 5 and [r[0] for r in records] ==
            ["logo", "logo-signature", "production", "series", "finished"], "5unique actual checkpoints")
    for name, irq, ms, requests, digest, colors, *rect in records:
        irq, requests = int(irq), int(requests)
        stage = 0 if irq < 1710 else 1 if irq < 2525 else 2
        local = irq - (0, 1710, 2525)[stage]
        f = fixtures[stage]
        palettes = [e for e in f["events"] if e["kind"] in ("palette", "stage", "draw", "clear", "complete")
                    and e["irqOffset"] <= local]
        target = bytes.fromhex(palettes[-1]["brgHex"])
        require(target.hex() == colors, "independent fixture palette at actual live IRQ")
        want_requests = (0, 348, 515)[stage] + sum(e["request"] for e in f["events"]
                       if e["kind"] == "wait" and e["irqOffset"] <= local)
        require(want_requests == requests, "separate fixture requests")
        raw_name = ("opening-logo-RAW-VRAM.indices" if irq < 750 else
                    "opening-logo-signature-RAW-VRAM.indices" if irq < 1710 else
                    "opening-credit-RAW-VRAM.indices" if irq < 2525 else
                    "opening-series-RAW-VRAM.indices" if irq < 3935 else
                    "opening-prefix-cleared-RAW-VRAM.indices")
        raw = (evidence / raw_name).read_bytes()
        require(hashlib.sha256(raw).hexdigest() == digest, "full actual model raw identity")
        # Independent digital NORMAL formula: BRG nibble->DAC*4, NOT15->63.
        palette = [bytes(((target[3*i+1]*4*255+31)//63,
                          (target[3*i+2]*4*255+31)//63,
                          (target[3*i]*4*255+31)//63)) for i in range(16)]
        wanted = b"".join(palette[index] for index in raw)
        screen = png.read_png((directory / (name + ".png")).read_bytes())
        count, wrong = compare(wanted, screen, tuple(map(int, rect)))
        require(count >= 307200 and wrong == 0, "real preview viewport pixel mismatch:%s count%d wrong%d" % (name, count, wrong))
        print("PASS actual silent preview %s:IRQ%d/%drequests/%dRGB pixels exact;no masks;NOT original runtime/music" %
              (name, irq, requests, count))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--directory", type=Path)
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        require(args.directory is not None, "explicit actual Player capture directory required")
        check(args.directory)
