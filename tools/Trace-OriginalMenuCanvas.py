"""Bounded static startup/menu-canvas audit; never executes original code.

Reads ONLY hash-pinned MAIN.EXE. It verifies selected bytes/call targets, not
all reachable code, CPU/BIOS behavior, an original screenshot, or a black menu
background. Unknown intervening writers deliberately prevent UI integration.
"""
import argparse
import hashlib
import json
from pathlib import Path

MAIN_SHA = "16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806"
FILE_DELTA = 0xae00
ANCHORS = (
    (0x260f6, "9a 56 16 00 00 9a f7 07 00 00 2b c0 50 9a dc 2a 00 00 5b 9a f8 98 00 00 9a e8 99 00 00 0e e8 4c ff 9a f2 99 00 00 0e e8 7a ff 9a c1 7a 09 2e"),
    (0x107f7, "57 06 0e e8 1b f9 ba c4 03 b8 02 0f ef ba ce 03 b8 05 02 ef b8 00 a0 8e c0 2b ff b9 00 4b 2b c0 f3 ab 2b c0 07 5f cb"),
    (0x10118, "50 52 ba ce 03 b8 01 00 ef b0 03 ef b0 05 ef b8 08 ff ef 5a 58 cb"),
    (0x198f8, "90 0e e8 8d 7c cb"),
    (0x1158a, "2b db b9 10 00 b8 00 10 cd 10 fe c7 fe c3 e2 f5 cb"),
    (0x2752c, "0e e8 28 fd 9a 47 4e 00 00 b8 7f 02 ba 8f 01 9a 44 4f 00 00 c6 06 29 8a 01 cb"),
    (0x27546, "9a e8 99 00 00 0e e8 dd ff b8 01 00 0e e8 4c fc"),
    (0x271ab, "9a e8 99 00 00 b0 03 9a 70 96 00 00 83 be fe fe 00 74 06 0e e8 3b f1 eb 31"),
    (0x271fe, "a3 d8 03 80 3e d5 03 00 74 08 8b 86 fe fe 0e e8 cc fe"),
    (0x2716e, "0e e8 f8 fe"),
    (0x262fd, "c6 06 d6 c2 00 b8 02 00 ba 01 00 9a 76 93 00 00 cb"),
    (0x19376, "a3 fa ba 89 16 fc ba cb"),
    (0x48048, "1e 56 57 b4 35 b0 67 cd 21 be 5c b9 bf 0a 00 b9 08 00 fc f3 a6 b8 01 00 74 02 33 c0 5f 5e 1f cb"),
    (0x48068, "b4 40 cd 67 86 e0 32 e4 cb"),
    (0x48089, "55 8b ec 1e b8 01 58 cd 67 22 e4 75 05 8b 5e 06 89 0f 86 c4 32 e4 1f 5d cb"),
    (0x480c1, "55 8b ec 1e 57 b4 41 cd 67 22 e4 75 05 8b 7e 06 89 1d 86 c4 32 e4 5f 1f 5d cb"),
    (0x480f6, "55 8b ec 1e 06 b8 00 58 8b 7e 06 1e 07 cd 67 86 c4 32 e4 07 1f 5d cb"),
    (0x14c0c, "57 56 3b c3 73 0f 8b f3 8b f8 0b d2 74 1c ac 88 05 47 4a eb f5 8b f8 03 fa 8b f3 03 f2 0b d2 74 09 4e 8a 04 4f 88 05 4a eb f3 5e 5f cb"),
)
EMS_CALLS = (
    (0x45a99, 0x48048), (0x45aa5, 0x48068), (0x45ab5, 0x480c1),
    (0x45ac6, 0x48089), (0x45adc, 0x480f6), (0x45b23, 0x14c0c),
)
EMS_HELPER_SHA = "1ea633259e8ad70e75ede0056a74d908c70fca9c8cecd0e05d81e161509ffff2"
CALLS = (
    (0x260fb, 0x107f7), (0x26109, 0x198f8), (0x198fa, 0x1158a),
    (0x107fa, 0x10118), (0x2754c, 0x2752c), (0x27553, 0x271a2),
    (0x2752d, 0x27258), (0x271bf, 0x262fd), (0x26308, 0x19376),
    (0x2720d, 0x270dc), (0x2716f, 0x2706a),
)


def require(condition, message):
    if not condition:
        raise ValueError(message)


def call_target(data, address, segment_base=None):
    """Pinned call forms and known code segments only; not a disassembler."""
    require(len(data) >= 1, "missing call opcode")
    if data[0] == 0xe8:
        require(len(data) >= 3, "truncated near call")
        # E8 wraps IP at 16 bits within CS. MAIN's two audited code
        # segments map to linear bases10000 and1fea0; linear addition alone
        # incorrectly resolves198fa to2158a instead of1158a.
        if segment_base is None:
            segment_base = 0x10000 if address < 0x20000 else 0x1fea0
        offset = address - segment_base
        require(0 <= offset <= 0xffff, "call outside known code segments")
        return segment_base + ((offset + 3 + int.from_bytes(data[1:3], "little", signed=True)) & 0xffff)
    require(data[0] == 0x9a and len(data) >= 5, "unsupported or truncated call")
    return 0x10000 + 16 * int.from_bytes(data[3:5], "little") + int.from_bytes(data[1:3], "little")


def self_test():
    tests = 0
    for encoded, address, expected in (("e8 dd ff", 0x2754c, 0x2752c),
                                       ("e8 28 fd", 0x2752d, 0x27258),
                                       ("e8 01 00", 0x10000, 0x10004),
                                       ("e8 8d 7c", 0x198fa, 0x1158a),
                                       ("e8 fc ff", 0x10000, 0x1ffff),
                                       ("9a f7 07 00 00", 0x260fb, 0x107f7),
                                       ("9a c1 7a 09 2e", 0x26120, 0x45b51)):
        require(call_target(bytes.fromhex(encoded), address) == expected, "hand-calculated call target")
        tests += 1
    for data in (b"", b"\xe8", b"\xe8\x00", b"\x9a\x00\x00\x00", b"\x90" * 5):
        try:
            call_target(data, 0x10000)
        except ValueError:
            tests += 1
        else:
            raise AssertionError("accepted missing/truncated/non-call bytes")
    require(call_target(bytes.fromhex("e8 ac 25"), 0x45a99, 0x3e090) == 0x48048,
            "explicit EMS code segment target")
    require(call_target(bytes.fromhex("e8 00 00"), 0x4e08e, 0x3e090) == 0x3e091,
            "explicit EMS segment IP wrap")
    tests += 2
    # STOSW arithmetic under the explicit DF=0 assumption, NOT CPU execution.
    addresses = range(0, 0x4b00 * 2, 2)
    require(len(addresses) == 19200 and addresses[-1] + 1 == 38399, "clear interval endpoints")
    require(80 * 480 == 38400 and 40 + 80 * 399 + 79 < 38400, "logical canvas lies in conditional clear interval")
    print("PASS menu canvas audit self-test: %d assertions; includes malformed-call rejection; NOT CPU execution" % (tests + 2))


def audit(root, output):
    require(not output.resolve().is_relative_to(root.resolve()), "output inside original directory")
    source = (root / "MAIN.EXE").read_bytes()
    require(hashlib.sha256(source).hexdigest() == MAIN_SHA, "MAIN source identity mismatch")
    for address, text in ANCHORS:
        expected = bytes.fromhex(text)
        require(source[address - FILE_DELTA:address - FILE_DELTA + len(expected)] == expected,
                "MAIN instruction mismatch at %x" % address)
    for address, expected in CALLS:
        actual = call_target(source[address - FILE_DELTA:address - FILE_DELTA + 5], address)
        require(actual == expected, "static call target mismatch at %x" % address)
    require(hashlib.sha256(source[0x45a8e - FILE_DELTA:0x45b51 - FILE_DELTA]).hexdigest() == EMS_HELPER_SHA,
            "EMS initializer body identity changed")
    require(source[0x3d350 + 0xb95c:0x3d350 + 0xb964] == b"EMMXXXX0", "EMS driver signature changed")
    for address, expected in EMS_CALLS:
        actual = call_target(source[address - FILE_DELTA:address - FILE_DELTA + 5], address, 0x3e090)
        require(actual == expected, "EMS helper target mismatch at %x" % address)
    report = dict(
        source="MAIN.EXE", sourceSha256=MAIN_SHA, fileDelta=FILE_DELTA,
        originalFilesRead=["MAIN.EXE"], staticAnchors=len(ANCHORS), callTargets=len(CALLS) + len(EMS_CALLS),
        calls=[dict(address=hex(a), target=hex(t)) for a, t in CALLS + EMS_CALLS],
        emsInitializer=dict(entry="0x45a8e", caller="0x45b7f", bodySha256=EMS_HELPER_SHA,
                            driverSignature="EMMXXXX0", wrappers=["48048 DOS35h/67h driver lookup+signature compare",
                            "48068 INT67 AH40h status", "480c1 INT67 AH41h page-frame segment",
                            "48089 INT67 AX5801h array count", "480f6 INT67 AX5800h physical-page array"],
                            directWrites=["b952", "b954", "bc26..bc35", "stack locals"],
                            conclusion="EMS discovery/physical-page metadata checks, not an image-resource reader",
                            caveat="Interrupt-provider effects and later EMS mapping consumers not exhaustively audited"),
        conditionalClear=dict(entry="0x107f7", caller="0x260fb", mapMask=15,
                              graphicsMode=2, es="A000", start=0, words=0x4b00,
                              bytesPerPlane=38400, value=0,
                              assumptions=["DF=0", "ordinary VGA register semantics", "no asynchronous writer"]),
        paletteOnlyReset=dict(entry="0x198f8", target="0x1158a", biosFunction="INT10 AX1000",
                              operation="BL and BH iterate 0..15; palette index mapping, not pixel clear"),
        startupFacts=["2754f supplies AX=1 to271a2; nonzero branch271bf calls262fd",
                      "262fd clears c2d6, sets AX2/DX1 and calls19376",
                      "19376 writes bafa/bafc and returns; no resource read in this setter",
                      "2752c calls27258 before first startup menu path; DATA1 record14 load audited separately"],
        remainingCoverage=["Every reachable writer between startup clear and menu presentation, including callbacks/interrupts",
                           "Display mode, display start/panning and full visible canvas/aspect",
                           "BIOS state and runtime palette guard/writers",
                           "Return-to-menu background differs potentially from first-run path"],
        status="CONDITIONAL/UNKNOWN", backgroundIntegrationAuthorizedByEvidence=False,
        limitations=["No original execution or CPU emulation", "No original screenshot comparison",
                     "Does not establish absent background art or an all-black menu screen",
                     "No actual save file or container is read", "No product UI changed by this audit"])
    output.mkdir(parents=True, exist_ok=True)
    (output / "menu-canvas-audit.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS menu canvas static audit: %d exact anchors, %d call targets; MAIN only; CONDITIONAL/UNKNOWN full background" % (len(ANCHORS), len(CALLS) + len(EMS_CALLS)))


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
