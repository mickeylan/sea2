"""Fixed-file static launcher mode request, NOT original execution/display proof.

Original binary inputs are only KOUKAI2.COM and OPEN.EXE; neither is executed.
Imports existing project decoding helpers, never original programs or save files.
COM addresses are runtime=file+100h; OPEN addresses here are file offsets.
Writes project Builds only. A BIOS request is not proof of inherited hardware state.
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
LAUNCHER_SHA = "4c63247444d074de1e7543290c8967b1aa6fec60a0780999395cc2b5cc5f90c6"
# Every address in these launcher checks is a FILE offset, not a COM address.
BODIES = (
    (0x11c, 0x131, "ffddfbf0a5ff62349b5c0825d2e87c674ef39a36d934033daedba8a5926e6566"),
    (0x152, 0x159, "171883b12e0c0ea58fe72e21920eeae979ab2bf567f5887f1811e164e13393ac"),
    (0x24e, 0x28f, "4d4b45a78f8d58b60bbafc6b6017607698eb4a219949f49d407f9439db7e53d7"),
    (0x292, 0x308, "151c5cb304eb3390188d718a9ae23fa5421c3f1a2a3d7e44d35621ccef8d925e"),
)
ANCHORS = {
    0x000: "e98f02",                    # Entry -> file292/runtime392.
    0x124: "b8004bcd21",                # DOS EXEC, not a graphics call.
    0x152: "a01201b400cd10",            # Restore saved AL mode on exit.
    0x25b: "ba1301e8bbfe",              # FMDRV name -> EXEC wrapper.
    0x266: "ba1d01e8b0fe",              # OPEN name -> same wrapper.
    0x270: "ba2601e8a6fe",              # MAIN name -> same wrapper.
    0x2e7: "b40fcd10a21201b81200cd10",  # Query old mode, save AL, request12h.
    0x305: "e946ff",                    # Startup -> file24e/runtime34e.
}


def rel16(data, site, opcode):
    """Near COM branch with 16-bit IP wrap; result is a FILE offset.

    Returning outside the file does not authorize following it. Caller checks bounds.
    """
    require(0 <= site <= len(data) - 3 and data[site] == opcode, "relative branch bounds/opcode")
    disp = struct.unpack_from("<h", data, site + 1)[0]
    return ((site + 0x100 + 3 + disp) & 0xffff) - 0x100


def decode_launcher(data):
    require(len(data) == 776 and sha(data) == LAUNCHER_SHA, "pinned launcher identity")
    for a, b, digest in BODIES:
        require(sha(data[a:b]) == digest, "launcher body%x" % a)
    for site, encoded in ANCHORS.items():
        raw = bytes.fromhex(encoded)
        require(data[site:site + len(raw)] == raw, "launcher anchor%x" % site)
    require(rel16(data, 0, 0xe9) == 0x292 and rel16(data, 0x305, 0xe9) == 0x24e,
            "entry and post-mode branch")
    calls = ((0x25e, 0x11c), (0x269, 0x11c), (0x273, 0x11c))
    for site, target in calls:
        require(rel16(data, site, 0xe8) == target, "launcher EXEC call%x" % site)
    names = ((0x13, b"FMDRV.COM\0"), (0x1d, b"OPEN.EXE\0"), (0x26, b"MAIN.EXE\0"))
    for site, value in names:
        require(data[site:site + len(value)] == value, "fixed child name%x" % site)
    # This interpretation is deliberately local; it does not simulate BIOS/EXEC.
    return {"entryFile": 0x292, "modeRequestFile": 0x2ee, "modeInterruptFile": 0x2f1,
            "ax": struct.unpack_from("<H", data, 0x2ef)[0],
            "oldModeQueryFile": 0x2e7, "savedModeDsOffset": 0x112,
            "savedModeOperandScope": "DS-relative memory operand, NOT a file offset",
            "restoreInterruptFile": 0x157,
            "launches": [{"name": name[:-1].decode("ascii"), "nameFile": site,
                          "callFile": call} for (site, name), (call, _) in zip(names, calls)],
            "calls": [{"siteFile": a, "targetFile": b} for a, b in calls]}


def self_test():
    checks = 0
    # Independent known COM-IP examples, including wrap and negative/outside result.
    for site, disp, expected in ((0, 0x28f, 0x292), (0x305, -186, 0x24e),
                                 (0x269, -336, 0x11c), (0xfef0, 512, 0xf3),
                                 (0, -4, -1)):
        source = bytearray(site + 3)
        source[site] = 0xe8
        struct.pack_into("<h", source, site + 1, disp)
        require(rel16(source, site, 0xe8) == expected, "independent COM branch oracle")
        checks += 1
    for source, site in ((b"\xe8\x00", 0), (b"\xe9\x00\x00", 0),
                         (b"\xe8\x00\x00", -1), (b"\xe8\x00\x00", 1)):
        try:
            rel16(source, site, 0xe8)
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid COM branch accepted")
    for data in (b"", bytes(776), b"MZ" + bytes(774)):
        try:
            decode_launcher(data)
        except ValueError:
            checks += 1
        else:
            raise AssertionError("unidentified launcher accepted")
    print("PASS opening startup self-test: %d assertions; no BIOS or original execution" % checks)


def audit(root, output):
    builds = Path(__file__).resolve().parent.parent / "Builds"
    require(output.resolve().is_relative_to(builds.resolve()), "output must stay in project Builds")
    launcher = (root / "KOUKAI2.COM").read_bytes()
    source = (root / "OPEN.EXE").read_bytes()
    chain = decode_launcher(launcher)
    require(sha(source) == opening.OPEN_SHA, "pinned OPEN identity")
    require(source[:2] == b"MZ", "OPEN MZ")
    header = struct.unpack_from("<H", source, 8)[0] * 16
    ip, cs = struct.unpack_from("<HH", source, 0x14)
    entry = header + cs * 16 + ip
    require((header, cs, ip, entry) == (0x200, 0, 0x2d1e, 0x2f1e), "OPEN loader entry")
    require(source[entry:entry + 4] == bytes.fromhex("b430cd21"), "aligned OPEN entry")
    require(opening.near_target(source, 0x2fd8) == 0x87aa, "OPEN CRT -> application")
    require(opening.near_target(source, 0x87f9) == 0x8765 and
            opening.near_target(source, 0x8780) == 0x4dc2 and
            opening.near_target(source, 0x4dc4) == 0x1970, "actual palette initializer chain")
    require(source[0x1970:0x1981] == bytes.fromhex("2bdbb91000b80010cd10fec7fec3e2f5cb"),
            "palette mappingAX1000, not mode set")
    require(chain["ax"] == 0x12, "AH0/AL12 BIOS mode request")
    # Whole-file identities catch every mutation. Local negative controls additionally
    # ensure every observed startup/mode/name/EXEC site is actually pinned.
    negatives = 0
    for site in (0, 0x13, 0x1d, 0x26, 0x124, 0x152, 0x25e, 0x269,
                 0x273, 0x2e7, 0x2ee, 0x2ef, 0x2f1, 0x305):
        bad = bytearray(launcher)
        bad[site] ^= 1
        try:
            decode_launcher(bytes(bad))
        except ValueError:
            negatives += 1
        else:
            raise AssertionError("mutated launcher accepted")
    report = {
        "kind": "static-launcher-bios12-request-not-inherited-display-proof",
        "sources": {"KOUKAI2.COM": {"bytes": len(launcher), "sha256": LAUNCHER_SHA},
                    "OPEN.EXE": {"bytes": len(source), "sha256": opening.OPEN_SHA}},
        "launcher": chain,
        "launcherBodies": [{"startFile": a, "endFile": b, "sha256": h} for a, b, h in BODIES],
        "launcherAnchors": [{"fileOffset": a, "hex": h} for a, h in ANCHORS.items()],
        "negativeMutationsRejected": negatives,
        "open": {"entryFile": entry, "mzHeaderBytes": header,
                 "applicationCalls": [{"siteFile": 0x2fd8, "targetFile": 0x87aa},
                                      {"siteFile": 0x87f9, "targetFile": 0x8765}],
                 "paletteCalls": [{"siteFile": 0x8780, "targetFile": 0x4dc2},
                                  {"siteFile": 0x4dc4, "targetFile": 0x1970}],
                 "paletteFunctionAx": 0x1000, "paletteIsModeSet": False},
        "facts": ["Launcher saves old BIOS video mode, then requests AX0012 before child EXEC.",
                  "Pinned names/call sites are FMDRV.COM, OPEN.EXE, MAIN.EXE at increasing file offsets; call targets match the EXEC wrapper.",
                  "Launcher restores saved video mode at exit; restore is not the initial mode request.",
                  "COM memory offsets are file+100h; OPEN static addresses here are file offsets."],
        "flowInterpretation": "Bounded manual aligned disassembly, NOT a decoded CFG/CPU proof: runtime34e starts launcher continuation;35e EXEC FMDRV,369 EXEC OPEN,36c tests returned AH and conditionally branches to38a error path;373 EXEC MAIN if that test permits. Whole-file/body hashes and direct call/anchor checks establish byte correspondence, not BIOS/DOS or child success.",
        "conditionalInterpretation": "A conforming VGA BIOS mode12 normally supplies640x480x16 and an initial origin. This request alone does NOT establish state after FMDRV/OPEN startup or later CRTC changes.",
        "unknowns": ["Inherited mode/CRTC origin/panning during actual OPEN drawing; full transitive/resident/BIOS writers are not audited.",
                     "No FMDRV code audited by this tool. No hardware execution, screenshots, CPU/BIOS simulation or CRT aspect proof.",
                     "Does not authorize mapping rawY to final visibleY, changing frontend640x400 canvas, seconds, audio or new-game initialization."],
    }
    output.mkdir(parents=True, exist_ok=True)
    (output / "opening-startup-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS opening startup static audit:2 fixed sources,4 launcher bodies,8 anchors,5 COM branches,3 names,4 OPEN calls,14 mutated launchers rejected;BIOS12 REQUEST confirmed, inherited CRTC UNKNOWN")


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
