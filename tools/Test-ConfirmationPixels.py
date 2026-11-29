"""Check six conditional confirmation Player pages against original resource RGB.

Full top644 screen rows compared to corresponding fresh details capture plus
source overlays. Only the explicit80x16 temporary OS prompt band is excluded.
No invented control art, relaxed edge masks or original-runtime claim.
"""
import argparse
from hashlib import sha256
from importlib.util import module_from_spec, spec_from_file_location
from pathlib import Path

spec = spec_from_file_location("confirmation_png", Path(__file__).with_name("Test-SelectionPixels.py"))
png = module_from_spec(spec)
spec.loader.exec_module(png)
FRAME_SHA = "6ec99552cc5c06624fdd3225dadef4c45cdfe51afed9738a734029658eff0e2d"
CHOICES_SHA = "06d3471c116bdf067e5ce74e2b899d72c037b12c3ac67e108acfbbd658f3ac8d"
POPUP_Y = (200, 216, 216, 216, 200, 216)


def expected(base, frame, choices, slot):
    png.require(base[:2] == (1280, 800), "base dimensions")
    png.require(frame[:2] == (192, 48) and choices[:2] == (144, 56), "source confirmation dimensions")
    png.require(0 <= slot < 6, "six original slots")
    result = bytearray(base[2])
    y = POPUP_Y[slot]
    for source, bx, by in ((frame, 320, y), (choices, 368, y + 40)):
        w, h, data = source
        for sy in range(h * 2):
            for sx in range(w * 2):
                at = ((by * 2 + sy) * 1280 + bx * 2 + sx) * 3
                src = ((sy // 2) * w + sx // 2) * 3
                result[at:at + 3] = data[src:src + 3]
    return result


def excluded(x, y, slot):
    # Screen pixels, not source coords. Does not cover frame edges or choices.
    return 672 <= x < 832 and (POPUP_Y[slot] + 16) * 2 <= y < (POPUP_Y[slot] + 32) * 2


def compare(wanted, actual, slot):
    png.require(len(wanted) == len(actual) == 1280 * 800 * 3, "screen byte count")
    checked = differences = 0
    for y in range(644):
        for x in range(1280):
            if excluded(x, y, slot):
                continue
            at = (y * 1280 + x) * 3
            checked += 1
            differences += wanted[at:at + 3] != actual[at:at + 3]
    return checked, differences


def prompt_ink(screen, slot):
    pixels = screen[2]
    counts = []
    for cell in range(5):
        counts.append(sum(pixels[at:at + 3] == bytes(3)
                          for y in range((POPUP_Y[slot] + 16) * 2, (POPUP_Y[slot] + 32) * 2)
                          for x in range(672 + cell * 32, 704 + cell * 32)
                          for at in ((y * 1280 + x) * 3,)))
    return counts


def self_test():
    base = (1280, 800, bytes([11] * (1280 * 800 * 3)))
    frame = (192, 48, bytes([21] * (192 * 48 * 3)))
    choices = (144, 56, bytes([31] * (144 * 56 * 3)))
    wanted = expected(base, frame, choices, 0)
    png.require(compare(wanted, wanted, 0) == (819200, 0), "explicit coverage,not no-op")
    checks = 1
    for x, y in ((640, 400), (735, 590), (736, 480), (1023, 591), (700, 399), (10, 643)):
        changed = wanted.copy()
        changed[(y * 1280 + x) * 3] ^= 255
        png.require(compare(wanted, changed, 0) == (819200, 1), "border/choices/outside-overlay mutation refused")
        checks += 1
    png.require(excluded(672, 432, 0) and not excluded(671, 432, 0)
                and not excluded(832, 432, 0) and not excluded(672, 464, 0), "prompt exclusion exact")
    checks += 1
    png.require(compare(wanted, expected(base, frame, choices, 1), 0)[1] > 0, "wrong profile popupY rejected")
    checks += 1
    png.require(compare(wanted, expected(base, frame, (144, 56, bytes(144 * 56 * 3)), 0), 0)[1] > 0,
                "blank/replaced choices rejected")
    checks += 1
    png.require(prompt_ink(base, 0) == [0] * 5, "blank prompt refused")
    checks += 1
    for source in ((192, 47, frame[2]), (191, 48, frame[2])):
        try:
            expected(base, source, choices, 0)
        except AssertionError:
            checks += 1
        else:
            raise AssertionError("incorrect frame size accepted")
    print("PASS confirmation pixel self-test:%d assertions;819200pixel coverage,wrong placement,blank/mutated/border negatives" % checks)


def check():
    resources = Path("Assets/Resources/OriginalUi")
    paths = (resources / "ConfirmationFrame.bytes", resources / "ConfirmationChoices.bytes")
    for path, identity in zip(paths, (FRAME_SHA, CHOICES_SHA)):
        png.require(sha256(path.read_bytes()).hexdigest() == identity, "embedded source identity " + path.name)
    frame, choices = (png.read_png(p.read_bytes()) for p in paths)
    assembly = Path("Builds/Windows/Sea2_Data/Managed/Assembly-CSharp.dll")
    stamp = max(p.stat().st_mtime_ns for p in paths + (assembly,))
    for slot in range(6):
        base = Path("Builds/Validation/character%d.png" % slot)
        page = base.with_name("character-confirm%d.png" % slot)
        png.require(page.is_file(), "fresh confirmation screenshot missing:" + str(page))
        png.require(min(base.stat().st_mtime_ns, page.stat().st_mtime_ns) >= stamp, "stale Player capture")
        actual = png.read_png(page.read_bytes())
        png.require(actual[:2] == (1280, 800), "confirmation screenshot dimensions")
        wanted = expected(png.read_png(base.read_bytes()), frame, choices, slot)
        checked, differences = compare(wanted, actual[2], slot)
        png.require(differences == 0, "slot%d:%d/%d pixels differ" % (slot, differences, checked))
        ink = prompt_ink(actual, slot)
        png.require(all(c > 0 for c in ink), "slot%d:five prompt cells require black ink" % slot)
        print("PASS confirmation%d:%d RGB pixels exact incl32256 choice pixels;5 OS-prompt cells black%s;conditional layout,NOT original runtime" %
              (slot, checked, ink))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        check()
