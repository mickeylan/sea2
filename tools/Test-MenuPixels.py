"""Verify only the restored frame/row bands in the fresh partial-menu Player.

This deliberately excludes system-font glyph bands and surrounding engineering
UI. It does not verify original-game execution, original font or full screen.
"""
import argparse
from hashlib import sha256
from importlib.util import module_from_spec, spec_from_file_location
from pathlib import Path

_spec = spec_from_file_location("selection_pixels", Path(__file__).with_name("Test-SelectionPixels.py"))
_png = module_from_spec(_spec)
_spec.loader.exec_module(_png)
require, read_png = _png.require, _png.read_png
FRAME_SHA = "49459b2f290f9a7249c74c24f6e57b92ce41518903a26cd64137c5e88e571da3"


def pixel(image, x, y):
    width, height, rgb = image
    require(0 <= x < width and 0 <= y < height, "pixel out of bounds")
    at = (y * width + x) * 3
    return rgb[at:at + 3]


def frame_pixels(source, screen):
    require(source[:2] == (256, 144) and screen[:2] == (1280, 800), "menu/frame dimensions")
    count = differences = 0
    for y in range(144):
        for x in range(256):
            # Original row rectangles relative to frame: x8..247, y16..31,
            # 48..63,80..95,112..127. Fonts are explicitly NOT original yet.
            if 8 <= x < 248 and any(top <= y < top + 16 for top in (16, 48, 80, 112)):
                continue
            expected = pixel(source, x, y)
            for dy in range(2):
                for dx in range(2):
                    count += 1
                    differences += pixel(screen, (192 + x) * 2 + dx, (48 + y) * 2 + dy) != expected
    return count, differences


def self_test():
    # A uniform synthetic frame/screen with a single changed border pixel must
    # fail, while a changed glyph-band pixel is intentionally excluded.
    frame = (256, 144, bytes([13, 29, 71]) * (256 * 144))
    rgb = bytearray(bytes([13, 29, 71]) * (1280 * 800))
    require(frame_pixels(frame, (1280, 800, rgb)) == (86016, 0), "exact frame count")
    border = (96 * 1280 + 384) * 3
    rgb[border] += 1
    require(frame_pixels(frame, (1280, 800, rgb)) == (86016, 1), "reject altered border pixel")
    rgb[border] -= 1
    band = (128 * 1280 + 400) * 3
    rgb[band] += 1
    require(frame_pixels(frame, (1280, 800, rgb)) == (86016, 0), "font band explicitly excluded")
    print("PASS menu pixel checker:3 assertions including altered-border rejection and explicit glyph exclusion")


def check(source, screen, selected):
    data = source.read_bytes()
    require(sha256(data).hexdigest() == FRAME_SHA, "menu frame source identity changed")
    require(screen.stat().st_mtime_ns >= source.stat().st_mtime_ns, "stale menu screenshot")
    frame, actual = read_png(data), read_png(screen.read_bytes())
    count, differences = frame_pixels(frame, actual)
    require(differences == 0, "%d/%d frame/background pixels differ" % (differences, count))
    paper = pixel(frame, 16, 16)
    row_count = 0
    for row in range(4):
        expected = bytes(3) if row == selected else paper
        # First eight pixels of each row precede all Chinese glyphs.
        for y in range(64 + 32 * row, 80 + 32 * row):
            for x in range(200, 208):
                for dy in range(2):
                    for dx in range(2):
                        require(pixel(actual, x * 2 + dx, y * 2 + dy) == expected,
                                "selected/unselected row or source y+16 offset incorrect")
                        row_count += 1
    print("PASS partial menu Player: %d frame pixels exact, 0 differences; %d row-band pixels correct; font/full scene NOT verified" % (count, row_count))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--source", type=Path, default=Path("Assets/Resources/OriginalUi/MenuFrame.bytes"))
    parser.add_argument("--screen", type=Path, default=Path("Builds/Validation/title.png"))
    parser.add_argument("--selected", type=int, choices=range(4), default=0)
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        check(args.source, args.screen, args.selected)
