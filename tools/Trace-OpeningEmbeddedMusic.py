"""Authenticate OPEN's EMBEDDED music base and first-pass melodic structure.

Fixed original files are read only. No original execution, CPU/OPL emulation,
actual saves, research scripts, generic MIDI/PCM, installation or audio output.
D2.MML is a separate comparison source, NOT the opening's installed music base.
"""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path
import struct

import OpeningMusicStructure as model

OPEN_SHA = "5a4da16f21bd1c32f9fb738fd3f1d025629631af81092dfa53061434140b56fc"
DRIVER_SHA = "eec697595070ee6aae0fdd520e27e4e5849f5123584e1c3a99171f4b845418fe"
D2_SHA = "dbf29098e4b5c0e3130a8ce367465b20e8d370247b565e4c0752148078403dae"
EMBEDDED_SHA = "3ba950dda7e2152a767c2dcef48685a6a0aad1aa2831f1f9e43fa4c4076db880"
OPEN_BODIES = (
    (0x1956, 0x196f, "2d4f2a50bf011c6f99120b940f1c56cdf2b705e611e17c181a8fc0c51c7e4977"),
    (0x8765, 0x87a8, "023c7c79fbd2023fe4d695473a8d7bda7a5ba9f0b0a6c0ded7c3e327262699d9"),
)
DRIVER_BODIES = (
    (0x261, 0x2a2, "ed2df30b23384c576c6c7482b15843332108c53affd3449683a86ae067f71030"),
    (0x2a2, 0x317, "ffd1b59420007b03f2134f7d77fcef052e8fa270e8a0df46564197da70e20be0"),
    (0x32b, 0x35d, "4075bfc5b70f4558e4e307ecaac180ed97c813d1b3589fea3263b0f9b106f7c9"),
    (0x386, 0x398, "66787621e02832065f1232f991c8667decb5a20caebe02d0ed7b36bc737e9f1b"),
    (0x692, 0x6ae, "146a0785daa2574557ee88df0cd79b7e18c483375f07aba82a908d36c1652969"),
    (0x858, 0x8a3, "d668eed6ff294258b53466c015de73897e2c09bc3fa25b5053630e2caf3fe0aa"),
    (0x8a3, 0x8ce, "bb8697781415a95a3edff11069caaa4c66fb7bfa202956321b1af0079095ac86"),
    (0x932, 0x963, "37fc3fdeb2ddf7169b66d28d6a83d24ac39f70d5951e4763dc2a1c4f1c9d816b"),
    (0x963, 0x9de, "3b13fd518fbaa83ccafe5278d12c760ae39cebb0b183e8ccd11329350a3220bb"),
    (0x9de, 0x9f8, "6bb3a0ee91f5af35c724d859f4633f32a1822b1534d7ab0c2de2f60e070ea051"),
    (0x9f8, 0xa4d, "c18a4e263ba5b5378fecd8c1664a67235d434c2ea71febe3fe17c677dd1f0669"),
    (0xa4d, 0xaab, "0d1cabe0d4a474280622fbf2e0b2d06f0feac7b4ca3de6e9ced1db61cec79443"),
    (0xaab, 0xac9, "d8ba7ecd2f62cf92995b742c80f11d421b4aaa69d6a602cbc0038d1f5d0a709d"),
    (0xac9, 0xafb, "3d2a42af107a8e31ac5ce8869b0d29e100325b73dabe015642a4bac2982cbb0e"),
    (0xafb, 0xb12, "0a027954246765856396b35d1d35b005fbe3e2fe7525cac4f8726d13cce2d523"),
    (0xb12, 0xb44, "dae25d1ed4045919a3e68468cf9e038486725845c77e8eed56c3a04df5acbd7c"),
    (0xb44, 0xb6e, "ca1e2cfa49c13c62484d7aa199112343811fd16c77e16fefad4ef55d5c490c4c"),
    (0xb6e, 0xbd2, "47168eac62c04663c494b804e363a30c980f9d04e679922ad6d5472649ace86c"),
    (0xbd2, 0xbe5, "beb478eb45769f47ef9b21f1a539464511535bc10f07d4e17182f3165fe36a3e"),
    (0xc60, 0xcb5, "a4c565c3e095327765c572f676837308dc967b7c2cec3763ee97e630e8e585ae"),
)
# Actual first-pass fixtures: comparisons are derived regression signals, not CPU proof.
EXPECTED = (
    (239, 310, 0x689, 0x4e6, "26b567e49eb991d8c1540c22bbf320bdd430cc0e2df6c37fc43bcd83b663ed9e"),
    (301, 539, 0xb72, 0x6eb, "7106c50fef4c261719b8ab089d3a78e82f9170178b540cd45868c1398041ccb1"),
    (147, 154, 0xd25, 0xb99, "c304567fb17220c305661daf95d38f321cc13e3d6ec2a4789fbff60e265dc474"),
    (171, 182, 0xf08, 0xd51, "e528ad3738bdbd08dc8effd1b863f884abc16e78dfca085031cd6de86d602f24"),
)


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def linear_crosscheck(data, start, stop, events):
    """Second linear byte-consumption check: ONLY the six controls actually present.

    Does not call model.slot/OPERANDS/walk. Will reject any additional opcode,
    so this crosscheck cannot accidentally guess D2.MML/full-driver grammar.
    """
    cursor = start
    event_index = 0
    duration = 48
    gate = 45
    repeat = start
    while cursor < stop:
        at = cursor
        op = data[cursor]
        cursor += 1
        expected = events[event_index]
        require(expected["offset"] == at and expected["opcode"] == op, "independent opcode/cursor")
        if op < 96:
            require(cursor + 2 <= stop, "independent note bounds")
            duration, gate = data[cursor:cursor + 2]
            cursor += 2
            pitch = op
        elif op < 192:
            pitch = op - 96
        else:
            widths = {0xf0: 1, 0xf2: 1, 0xf4: 2, 0xf8: 0, 0xfe: 0, 0xff: 0}
            require(op in widths, "additional control outside observed opening grammar")
            width = widths[op]
            require(cursor + width <= stop, "independent operand bounds")
            require(expected["operands"] == data[cursor:cursor + width].hex(), "independent operands")
            cursor += width
            if op == 0xfe:
                repeat = cursor
            if op == 0xff:
                require(cursor == stop and expected["repeat_pointer"] == repeat, "independent FF/FE end")
            event_index += 1
            continue
        require((expected["raw_pitch"], expected["duration"], expected["gate"]) == (pitch, duration, gate),
                "independent raw note/duration/gate reuse")
        event_index += 1
    require(event_index == len(events), "independent exact event count")


def audit(root, output):
    project = Path(__file__).resolve().parent.parent
    require(output.resolve().is_relative_to((project / "Builds").resolve()), "output within Builds")
    opening = (root / "OPEN.EXE").read_bytes()
    driver = (root / "FMDRV.COM").read_bytes()
    d2 = (root / "D2.MML").read_bytes()
    require(sha(opening) == OPEN_SHA and sha(driver) == DRIVER_SHA and sha(d2) == D2_SHA, "3 pinned sources")
    for a, b, digest in OPEN_BODIES:
        require(sha(opening[a:b]) == digest, "OPEN body%x" % a)
    for a, b, digest in DRIVER_BODIES:
        require(sha(driver[a - 256:b - 256]) == digest, "FMDRV body%x" % a)
    # MZ 091a immediate is a real segment relocation, NOT absolute host address.
    count, table = struct.unpack_from("<H", opening, 6)[0], struct.unpack_from("<H", opening, 24)[0]
    header = struct.unpack_from("<H", opening, 8)[0] * 16
    relocations = [struct.unpack_from("<HH", opening, table + 4 * i) for i in range(count)]
    require(header == 0x200 and (0x8594, 0) in relocations, "8794 segment immediate MZ relocation")
    require(opening[0x8790:0x8798].hex() == "b80200b91a095150", "relocated091a:0002 caller argument order")
    require(opening[0x879a] == 0xe8 and (0x879d + struct.unpack_from("<h", opening, 0x879b)[0]) & 65535 == 0x1956,
            "879a call1956")
    require(opening[0x195a:0x1964].hex() == "8b56068e5e082ae4cd66", "caller DS:DX AH0 INT66")
    require(opening[0x879f:0x87a2].hex() == "a34a00", "store driver installation resultDS4a")
    require(driver[0x230:0x23a].hex() == "8b4600a3860489168404", "AH0 copies callerDS/DX into0486/0484")
    require(struct.unpack_from("<21H", driver, 0xa44) == model.HANDLERS, "exact21controlhandlertable")
    require(driver[0xa9c:0xaba].hex() == "2bdb3cd07210433cdf760b433ced76064302d880ebeed1e3ff97440b0bf6", "b92 range dispatch")
    base = header + 0x91a * 16
    require(base == 0x93a0 and sha(opening[base + 2:0xa2a8]) == EMBEDDED_SHA, "3846B observed embedded payload")
    # Next known DS segment is an engineering READ BOUND, not claimed music asset size.
    segment = opening[base:0xa2b0]
    words = struct.unpack_from("<5H", segment, 2)
    require(words == (0x390, 0x687, 0xb70, 0xd23, 0), "embedded current-record relative pointers")
    require(words != struct.unpack_from("<5H", d2), "not D2.MML record1")
    starts = [2 + x for x in words[:4]]
    channels = []
    for index, (start, upper) in enumerate(zip(starts, starts[1:] + [len(segment)])):
        result = model.walk(segment, start, upper)
        notes, events, end, repeat, digest = EXPECTED[index]
        require((result.notes, len(result.events), result.end_offset, result.repeat_pointer, result.event_sha256) ==
                (notes, events, end, repeat, digest), "channel%d first-pass regression" % index)
        linear_crosscheck(segment, start, result.end_offset, result.events)
        controls = Counter("%02x" % e["opcode"] for e in result.events if e["kind"] == "control")
        require(controls["fe"] == controls["ff"] == 1 and result.successor_if_enabled == repeat,
                "one marker/end and local restart guard")
        channels.append({"channel": index, "segmentStart": start, "engineeringUpper": upper,
                         "firstPassEndExclusive": result.end_offset, "fileStart": base + start,
                         "fileEndExclusive": base + result.end_offset,
                         "rawStreamSha256": sha(segment[start:result.end_offset]),
                         "noteTokens": notes, "controlCounts": dict(controls),
                         "events": result.events, "eventSha256": result.event_sha256,
                         "repeatPointerIfEnabled": repeat,
                         "patchRelativeTargets": sorted({e["relative_target"] for e in result.events if "relative_target" in e})})
    patch_targets = sorted({x for c in channels for x in c["patchRelativeTargets"]})
    require(patch_targets == [12, 122, 144, 166, 276, 320, 386, 430, 826, 870], "10 observed shared patch targets")
    require(all(12 <= x and x + 21 < starts[0] and (x - 12) % 22 == 0 for x in patch_targets),
            "all observed patch targets precede streams on22B grid; +21 read stays inside shared area")
    output.mkdir(parents=True, exist_ok=True)
    report = {"kind": "OPEN-embedded-melodic-structure-NOT-audio",
              "sources": {"OPEN.EXE": OPEN_SHA, "FMDRV.COM": DRIVER_SHA, "D2.MML-comparison-only": D2_SHA},
              "openBodies": [{"start": a, "end": b, "sha256": h} for a, b, h in OPEN_BODIES],
              "driverBodies": [{"comStart": a, "comEnd": b, "sha256": h} for a, b, h in DRIVER_BODIES],
              "installedBase": {"relocationFile": 0x8794, "relativeSegment": 0x91a, "offset": 2,
                                "segmentFileStart": base, "directoryFileStart": base + 2},
              "observedPayload": {"start": base + 2, "endExclusive": 0xa2a8, "size": 3846, "sha256": EMBEDDED_SHA},
              "directoryWordsRelativeToRecord": list(words), "channels": channels,
              "observedSharedPatchTargets": patch_targets,
              "patchGridObservation": "Targets fit22B grid from segment12 before firststream914; 9f8 reads through+21. NOT all41gap records semantically certified.",
              "corrections": ["OPEN selector0->driver1 means record1 of the INSTALLED EMBEDDED base, NOT D2.MML tune1.",
                              "Old report pitch0==rest is unsupported: bd2 tests GATE AH==0, not pitch AL==0.",
                              "FE saves repeat start AFTER FE; FF may reload that pointer, not always whole tune."],
              "limits": ["Fixed-body/call/relocation/table/linear checks plus bounded manual interpretation, NOT CPU proof.",
                         "All4 opening first passes observed; not all D2 tracks/driver features or synthesized sound.",
                         "Raw pitch/duration/gate and opaque control operands only; no MIDI/rest assignment or timing in seconds.",
                         "5d6 nonzero permits FF restart only when channelflag bit0 clear. Callback858 can change state; not complete global loop semantics.",
                         "Patch/volume/modulation/OPL handlers not rendered. Full IRQ/noteoff/instrument/regwrite chain still needed.",
                         "First FF defines observed parsed stream end, NOT independent file/container boundary certification.",
                         "Read bound next known DS segment0xa2b0 is engineering only; final8zero bytes remain padding/unclassified.",
                         "Existing actual Player preview remains explicitly SILENT. No original execution/saves/research writes."]}
    (output / "opening-embedded-music-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS embedded opening music:3sourceSHA/2OPENbodies/20driverbodies/MZ relocation+AH0 base/21controltable;4firstpasses independently linear-checked;notes239/301/147/171;NOT D2.MML track1;NO audio/originalexecution")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    audit(args.root, args.output)
