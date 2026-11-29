"""Static opening audio request subset, NOT a sequencer/OPL/music playback.

Only OPEN.EXE,FMDRV.COM,D2.MML fixed original reads. No original execution,
BIOS/interrupt calls, saves, research scripts, audio replacement or installation.
"""
import argparse
import importlib.util
import json
from pathlib import Path
import struct

_spec = importlib.util.spec_from_file_location("logo", Path(__file__).with_name("Trace-OriginalOpeningLogo.py"))
logo = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(logo)
require, sha = logo.require, logo.sha
D2_SHA = "dbf29098e4b5c0e3130a8ce367465b20e8d370247b565e4c0752148078403dae"
OPEN_BODIES = (
    (0x55e7, 0x55ee, "c58e09dc7a9d5aa29a9a69e04bb3d146a1750e8e37fb4c7c47183c3218ca55c2"),
    (0x4b80, 0x4be4, "b5504c7ecf252e1b02de3709cee7cb1c1f089acfd523a5f58ba7b5f651cf79c2"),
    (0x4be4, 0x4c0b, "0c3e99e67d79c8f67660d2604e1404f5b0c9e6008c1fe70b3961a8b16d64325d"),
)
DRIVER_BODIES = (
    (0x261, 0x2a2, "ed2df30b23384c576c6c7482b15843332108c53affd3449683a86ae067f71030"),
    (0x2a2, 0x317, "ffd1b59420007b03f2134f7d77fcef052e8fa270e8a0df46564197da70e20be0"),
    (0x32b, 0x35d, "4075bfc5b70f4558e4e307ecaac180ed97c813d1b3589fea3263b0f9b106f7c9"),
    (0x35d, 0x373, "5b69d9e0e648be4bae2afef1ce39d7c3447f0176d9049cd3dda3073b2ca8ab21"),
    (0x393, 0x398, "b0e1c2ba290f5476fc9aabbbe7e8ad958b74c1ad955d16a492d8b506d2b16c58"),
)


def audit(root, output):
    project = Path(__file__).resolve().parent.parent
    require(output.resolve().is_relative_to((project / "Builds").resolve()), "output within Builds")
    source = (root / "OPEN.EXE").read_bytes()
    driver = (root / "FMDRV.COM").read_bytes()
    music = (root / "D2.MML").read_bytes()
    require(sha(source) == logo.opening.OPEN_SHA and sha(driver) == logo.DRIVER_SHA and
            sha(music) == D2_SHA and len(music) == 27866, "3 pinned original identities")
    for a, b, h in OPEN_BODIES:
        require(sha(source[a:b]) == h, "OPEN body%x" % a)
    for a, b, h in DRIVER_BODIES:
        require(sha(driver[a - 0x100:b - 0x100]) == h, "FMDRV body%x" % a)
    calls = ((0x55eb, 0x4b80), (0x4bce, 0x319e), (0x4bd7, 0x4be4), (0x4c04, 0x319e))
    for a, b in calls:
        require(logo.opening.near_target(source, a) == b, "OPEN call%x" % a)
    require(source[0x4bb7:0x4bc3].hex() == "c646f3018a46f0fec08846f2", "AH1/request+1 register-frame fields")
    require(source[0x4bf2:0x4bf9].hex() == "c646f3048846f2", "AH4/AL argument register-frame fields")
    require(struct.unpack_from("<5H", driver, 0x145) == (0x32b, 0x35d, 0x373, 0x386, 0x393),
            "AH0..4 dispatcher table")
    require(driver[0x293:0x298].hex() == "a2d605ebee", "AH4 writes state byte5d6 then returns state")
    words = struct.unpack_from("<5H", music)
    require(words == (0x462, 0x4c8, 0x5af, 0x5d8, 0), "fixed first tune4channels+optional5th")
    # Later installed-base audit closes the critical source pairing: this is
    # OPEN's embedded directory, NOT the D2 directory just checked as comparison.
    require(source[0x8790:0x8798].hex() == "b80200b91a095150", "OPEN embedded-base arguments")
    embedded_words = struct.unpack_from("<5H", source, 0x93a2)
    require(embedded_words == (0x390, 0x687, 0xb70, 0xd23, 0), "OPEN embedded directory")
    report = {"kind": "opening-audio-request-static-not-music-rendering",
              "sources": {"OPEN.EXE": logo.opening.OPEN_SHA, "FMDRV.COM": logo.DRIVER_SHA, "D2.MML": D2_SHA},
              "openBodies": [{"start": a, "end": b, "sha256": h} for a, b, h in OPEN_BODIES],
              "driverBodies": [{"comStart": a, "comEnd": b, "sha256": h} for a, b, h in DRIVER_BODIES],
              "nearCalls": [{"site": a, "target": b} for a, b in calls],
              "openingSelector": 0, "driverTuneIdIfDispatched": 1,
              "driverCommandOrder": [{"ah": 1, "al": 1}, {"ah": 4, "al": 1}],
              "ah4LocalEffect": "store AL in driver5d6; bounded FF end-restart consumer separately audited, NOT full global loop/timing semantics",
              "d2Tune1ComparisonOnly": list(words),
              "installedOpeningDirectory": {"fileOffset": 0x93a2, "relativeWords": list(embedded_words)},
              "pairingCorrection": "Driver1 is record1 of installed OPEN embedded data, NOT D2.MML tune1; see opening-embedded-music-manifest.json relocation/ABI proof.",
              "conditions": ["OPEN DS4a!=0 and DS42 bit4 set; selector<=23.",
                             "An already-active same selector can bypass this request; other busy selector waits/control branch.",
                             "Driver AH1 requires installed nonzero data base pointer; OPEN installs relocated091a:0002, directory at file93a2; lifetime/async callback mutations not globally closed.",
                             "Tune pointers are relative to installed directory record base; D2.MML words here are comparison only, NOT opening scene binding."] ,
              "limits": ["Hashes/table/calls authenticate bytes; register-frame/handler meaning uses bounded manual interpretation, NOT CPU proof.",
                         "OPEN embedded directory differs from D2.MML first record; NOT all22 D2 tracks grammar or scene mappings.",
                         "AH4=1 is NOT named pause/loop/unmute without complete consumers.",
                         "No complete note/control/instrument/loop/IRQ-to-OPL trace; no faithful synthesis or audio file delivered.",
                         "Original binaries are data only and NEVER executed. New silent preview remains silent."]}
    output.mkdir(parents=True, exist_ok=True)
    (output / "opening-audio-request-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS opening audio request static:3originalSHA/3OPENbodies/5driverbodies/4calls/2frameanchors/AHtable+store/D2comparison+embeddedrecord;conditional selector0->installedOPENrecord1(NOT D2.MML),AH4=1;NO sound/emulation/execution")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    audit(args.root, args.output)
