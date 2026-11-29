"""Verify the Player's six original-resource details slices, not original runtime.

Checks every frame/portrait pixel except enumerated temporary OS-text bands.
No exclusion may cover the frame border or the complete original portrait.
"""
import argparse
from hashlib import sha256
from importlib.util import module_from_spec, spec_from_file_location
from pathlib import Path

spec = spec_from_file_location("details_pixels", Path(__file__).with_name("Test-SelectionPixels.py"))
png = module_from_spec(spec)
spec.loader.exec_module(png)
FRAME_SHA = "02aad27f4f6c976e41c41c23de7b1da8494c041d22ebf482fa0fb57f8e1292e9"
ATLAS_SHA = "fd0d9b4fe3f35ac53a9ab929602e09a39ca4a11eb826ae55110606d03bb2866c"
# Source-relative screen locations; glyphs are not original bitmaps yet.
TEXT_BANDS = ((328, 48, 128, 16), (336, 80, 256, 16),
              (432, 96, 160, 16), (336, 112, 256, 16),
              # Charm label ends480; its separately proven %3d at columns60..62
              # occupies480..503. This numeric band was omitted in the draft.
              (432, 128, 72, 16), (256, 160, 336, 64))


# Original slot order, not guessed profession identity. MAIN26471:44 columns,Y128.
SKILL_LENGTHS = (2, 2, 2, 4, 2, 2)
# MESSAGE3a7 C6 persists through3aa;3ab C0 precedes numeric/skill text.
# Exact NORMAL color only, not a claim about original bitmap glyph shapes.
HEADING_RGB = bytes((243, 162, 97))
HEADING_CELLS = tuple((column * 8 + i * advance, y)
                      for column, y, length, advance in
                      ((42, 80, 2, 16), (42, 112, 2, 16),
                       (54, 80, 3, 16), (65, 80, 3, 16),
                       (54, 96, 2, 32), (65, 96, 2, 32),
                       (54, 112, 2, 32), (65, 112, 2, 32),
                       (54, 128, 2, 32)) for i in range(length))


def heading_ink(screen):
    counts = []
    for x, y in HEADING_CELLS:
        pixels = [screen[2][at:at + 3]
                  for sy in range(y * 2, y * 2 + 32)
                  for sx in range(x * 2, x * 2 + 32)
                  for at in ((sy * 1280 + sx) * 3,)]
        counts.append((pixels.count(HEADING_RGB), pixels.count(bytes(3))))
    return counts


def headings_valid(screen):
    return all(gold > 0 and black == 0 for gold, black in heading_ink(screen))


def excluded(x, y, slot=0):
    skill_band = 352 <= x < 352 + SKILL_LENGTHS[slot] * 16 and 128 <= y < 144
    return skill_band or any(bx <= x < bx + bw and by <= y < by + bh for bx, by, bw, bh in TEXT_BANDS)


def skill_ink(frame, screen, slot):
    # Only proves visible temporary OS glyphs in each source-position cell,
    # NOT original glyph shape, wording or color equivalence.
    counts = []
    for cell in range(SKILL_LENGTHS[slot]):
        changed = 0
        for y in range(256, 288):
            for x in range(704 + cell * 32, 736 + cell * 32):
                at = (y * 1280 + x) * 3
                base = (((y // 2) - 32) * 368 + x // 2 - 240) * 3
                changed += screen[2][at:at + 3] != frame[2][base:base + 3]
        counts.append(changed)
    return counts


def compare(frame, atlas, screen, slot):
    png.require(frame[:2] == (368, 240) and atlas[:2] == (384, 80), "details resource dimensions")
    png.require(screen[:2] == (1280, 800) and 0 <= slot < 6, "details screenshot dimensions/slot")
    checked = differences = portrait_checked = portrait_differences = 0
    for y in range(32, 272):
        for x in range(240, 608):
            portrait = 256 <= x < 320 and 48 <= y < 128
            if excluded(x, y, slot):
                png.require(not portrait, "text exclusion must not hide any portrait pixel")
                continue
            if portrait:
                at = ((y - 48) * 384 + slot * 64 + x - 256) * 3
                expected = atlas[2][at:at + 3]
            else:
                at = ((y - 32) * 368 + x - 240) * 3
                expected = frame[2][at:at + 3]
            for dy in range(2):
                for dx in range(2):
                    at = ((y * 2 + dy) * 1280 + x * 2 + dx) * 3
                    different = screen[2][at:at + 3] != expected
                    checked += 1
                    differences += different
                    if portrait:
                        portrait_checked += 1
                        portrait_differences += different
    return checked, differences, portrait_checked, portrait_differences


def self_test():
    frame = (368, 240, bytes(368 * 240 * 3))
    atlas = (384, 80, bytes(384 * 80 * 3))
    screen = (1280, 800, bytes(1280 * 800 * 3))
    result = compare(frame, atlas, screen, 0)
    png.require(result == (209408, 0, 20480, 0), "exact explicit exclusions and all5120 portrait pixels at2x")
    png.require(compare(frame, atlas, screen, 3)[0] == 207360, "four-glyph skill only excludes its own64x16 band")
    changed = bytearray(screen[2])
    changed[(64 * 1280 + 480) * 3] = 1
    png.require(compare(frame, atlas, (1280, 800, changed), 0)[1] == 1, "altered frame border rejected")
    changed = bytearray(screen[2])
    changed[(96 * 1280 + 512) * 3] = 1
    png.require(compare(frame, atlas, (1280, 800, changed), 0)[1:] == (1, 20480, 1), "altered portrait rejected")
    wrong = bytearray(atlas[2])
    for y in range(80):
        for x in range(64, 128):
            wrong[(y * 384 + x) * 3] = 1
    png.require(compare(frame, (384, 80, wrong), screen, 1)[3] == 20480, "wrong portrait slot rejected")
    png.require(not excluded(240, 32) and not excluded(607, 271) and excluded(328, 48), "exclusion boundary is explicit")
    png.require(excluded(480, 128) and excluded(503, 143) and not excluded(504, 128),
                "source charm numeric columns60..62 included, adjacent pixel still checked")
    png.require(excluded(383, 143, 0) and not excluded(384, 128, 0)
                and excluded(415, 143, 3) and not excluded(416, 128, 3), "skill band follows source glyph count only")
    png.require(skill_ink(frame, screen, 0) == [0, 0], "blank skill cells detected")
    changed = bytearray(screen[2])
    for cell in range(2):
        changed[(256 * 1280 + 704 + cell * 32) * 3] = 1
    png.require(skill_ink(frame, (1280, 800, changed), 0) == [1, 1], "each skill cell measured independently")
    paper = bytes((243, 227, 210))
    colored = bytearray(paper * (1280 * 800))
    png.require(len(HEADING_CELLS) == 20, "20 independently enumerated heading cells")
    png.require(not headings_valid((1280, 800, colored)), "blank heading rejected")
    for x, y in HEADING_CELLS:
        at = ((y * 2) * 1280 + x * 2) * 3
        colored[at:at + 3] = HEADING_RGB
    png.require(headings_valid((1280, 800, colored)), "each heading cell has exact NORMAL color,not glyph identity proof")
    x, y = HEADING_CELLS[-1]
    at = ((y * 2) * 1280 + x * 2) * 3
    colored[at:at + 3] = bytes(3)
    png.require(not headings_valid((1280, 800, colored)), "black heading rejected")
    colored[at:at + 3] = bytes((0, 162, 97))
    png.require(not headings_valid((1280, 800, colored)), "wrong palette index rejected")
    colored[at:at + 3] = paper
    png.require(not headings_valid((1280, 800, colored)), "one missing heading cell rejected")
    print("PASS details pixel checker:16 assertions;altered resource/wrong-slot/blank-skill/heading-color controls;OS bands explicit")


def check(directory):
    paths = [Path("Assets/Resources/OriginalUi/DetailsFrame.bytes"),
             Path("Assets/Resources/OriginalUi/DetailsPortraits.bytes")]
    data = [p.read_bytes() for p in paths]
    png.require([sha256(d).hexdigest() for d in data] == [FRAME_SHA, ATLAS_SHA], "details source identities")
    frame, atlas = (png.read_png(d) for d in data)
    for slot in range(6):
        screen = directory / ("character%d.png" % slot)
        png.require(screen.stat().st_mtime_ns >= max(p.stat().st_mtime_ns for p in paths), "stale details screenshot")
        checked, different, portraits, portrait_different = compare(frame, atlas, png.read_png(screen.read_bytes()), slot)
        png.require(checked == 211456 - SKILL_LENGTHS[slot] * 1024 and portraits == 20480, "fixed measured coverage")
        png.require(different == portrait_different == 0, "slot%d: %d/%d resource pixels differ (%d portrait)" %
                    (slot, different, checked, portrait_different))
        image = png.read_png(screen.read_bytes())
        ink = skill_ink(frame, image, slot)
        png.require(all(count > 0 for count in ink), "blank/missing skill glyph at source position for slot%d" % slot)
        colors = heading_ink(image)
        png.require(headings_valid(image), "slot%d:20 heading cells require exact NORMAL RGB243,162,97 and no black ink:%s" % (slot, colors))
        print("PASS Player details%d:%d RGB resource pixels exact at2x,including%d portrait pixels;OS bands excluded;skill cell ink%s;20 heading cells RGB243,162,97(min%d pixels),no black;NOT original runtime" %
              (slot, checked, portraits, ink, min(gold for gold, black in colors)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--screens", type=Path, default=Path("Builds/Validation"))
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        check(args.screens)
