"""Authenticate fade arithmetic/control boundaries, NOT a complete WAV ending.

Only fixed FMDRV.COM/OPEN.EXE reads as data. No original execution/BIOS/saves,
research writes, installation or runtime integration. Output only under Builds.
"""
import argparse
from dataclasses import asdict
import hashlib
import json
from pathlib import Path
import struct

import OpeningMusicFade as model

DRIVER_SHA = "eec697595070ee6aae0fdd520e27e4e5849f5123584e1c3a99171f4b845418fe"
OPEN_SHA = "5a4da16f21bd1c32f9fb738fd3f1d025629631af81092dfa53061434140b56fc"
BODIES = (
    (0x373, 0x386, "af4964756ea558a71c0e0b64f628f57ece883faa1bad79aac85e8e5791daeb0f"),
    (0x11a6, 0x1251, "b7737afc5dedba2f8e10d712072f45ab950e70ba755b34d303f7ca29ec431c9f"),
    (0x833, 0x858, "b8055f156c72a0b20f8b0d01e2d05d41b40316fcfcf5571a8d919e9cbc9b4aa0"),
    (0x858, 0x8a3, "d668eed6ff294258b53466c015de73897e2c09bc3fa25b5053630e2caf3fe0aa"),
    (0xdcc, 0xe4b, "7222a9842de845fb0e6fca8d478a06ff9024f70a4e365188c7c5f62a13611af5"),
    (0x409, 0x41b, "c51e0af6e0875be74ab87114d10172b35fc7a13dae3f94b43d64a8a679605bc7"),
)
ANCHORS = (
    (0x373, "c606d905000ac07505e8b404eb05a2d205"),
    (0x11a6, "803ed20500745fa0d305fec03c047253a0d2058a1ed4053ad87209e86ff6e891f6e98200"),
    (0x11ca, "f6e093fec0a2d405f6e0baff00f7e2f7f33dff007602b0ff3a06d505741f"),
    (0x1207, "2ac0a2d305"),
    (0x124c, "ff06ce05c3"),
)
CALLS = ((0x11c1, 0x833), (0x11c4, 0x858), (0x11f5, 0x96a),
         (0x1204, 0xdcc), (0x1225, 0x1110), (0x848, 0x6ae), (0x854, 0x6f0))


def require(condition, text):
    if not condition:
        raise ValueError(text)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def validate(driver):
    for a, b, digest in BODIES:
        require(sha(driver[a - 256:b - 256]) == digest, "fade body%x" % a)
    for a, encoded in ANCHORS:
        require(driver[a - 256:a - 256 + len(encoded) // 2].hex() == encoded, "fade anchor%x" % a)
    for a, target in CALLS:
        require(driver[a - 256] == 0xe8 and (a + 3 + struct.unpack_from("<h", driver, a - 255)[0]) & 65535 == target,
                "fade call%x" % a)
    # Fade volume changes callDCC even if the percussion score pointer is null.
    # DCC has no pointer guard and always requests53/54/52/55/51 writes.
    for a, register in ((0xdf5, 0x53), (0xe09, 0x54), (0xe1d, 0x52), (0xe31, 0x55), (0xe45, 0x51)):
        require(driver[a - 256:a - 254] == bytes((0xb4, register)), "unconditional percussion volume target")
        site = a + 2
        require(driver[site - 256] == 0xe8 and (site + 3 + struct.unpack_from("<h", driver, site - 255)[0]) & 65535 == 0x658,
                "percussion real write call")


def audit(root, output):
    project = Path(__file__).resolve().parent.parent
    require(output.resolve().is_relative_to((project / "Builds").resolve()), "output within Builds")
    driver = (root / "FMDRV.COM").read_bytes()
    opening = (root / "OPEN.EXE").read_bytes()
    require(sha(driver) == DRIVER_SHA and sha(opening) == OPEN_SHA, "two fresh fixed source identities")
    validate(driver)
    for a, _, _ in BODIES:
        changed = bytearray(driver)
        changed[a - 256] ^= 1
        try:
            validate(changed)
        except ValueError:
            pass
        else:
            raise ValueError("fade source mutation accepted")
    require(opening[0x8660:0x8667].hex() == "b028900ee8a4c5", "OPEN final scene requests40")
    require(opening[0x50e4:0x50eb].hex() == "b014900ee820fb", "OPEN skip requests20")
    require(opening[0x4c19:0x4c20].hex() == "c646f3028846f2", "OPEN AH2 frame parameter")
    require(opening[0x1a56:0x1a60].hex() == "061eb800008ec01f07cb", "cleanup1a56 restoressegments no musiccall")
    require(driver[0x388:0x38c] == bytes(4) and struct.unpack_from("<H", driver, 0x157)[0] == 0x409,
            "initialcallbacknull andAH9 setter, not proof no later writer")
    tests = model.self_test()
    trajectories = []
    for duration in (20, 40):
        state = model.request(model.FadeState(), duration)
        updates = []
        for service in range(1, 4 * (duration + 1) + 1):
            result = model.step(state)
            if result.stop_requested:
                require(service == 4 * (duration + 1), "fresh fade completion control boundary")
                trajectories.append({"duration": duration, "entry": asdict(model.FadeState(duration)),
                                     "stopAtSecondaryService": service, "updates": updates})
                break
            if result.state.progress != state.progress:
                updates.append({"secondaryService": service, "volumeControl": result.state.volume,
                                "wouldRecalculateVolume": result.volume_changed})
            state = result.state
    manifest = {"kind": "source-fade-counter-model-NOT-WAV-or-full-opening-lifetime",
                "sources": {"FMDRV.COM": DRIVER_SHA, "OPEN.EXE": OPEN_SHA},
                "driverBodies": BODIES, "alignedCalls": CALLS, "anchors": ANCHORS,
                "sourceMutationNegatives": len(BODIES), "selfTestAssertions": tests,
                "conditionalFreshTrajectories": trajectories,
                "remaining": ["AH2 nonzero clears5d9 and writes duration; among fade fields it does NOT reset phase/progress/volume. Original scene request time and inherited5d3/5d4/5d5 NOT established by fresh fixtures.",
                              "At changed volume run96a for4melodicchannels AND modeled unconditionalDCC percussion writes (explicit5bases/5counters), then sixchannel120c modulation. This is not a composed full-song register stream.",
                              "OPEN1a56 body resolves to segment restore/no musiccall; it is not a music-stop wait. Callback pointer initiallynull/AH9writes it, but later control history remains caller-supplied.",
                              "Completion calls833 clears first4 channels/percussion then858 may restart/control. It skips120c but still increments5ce at124c. Callback state is not fabricated.",
                              "No linear PCM fade or guessed silence appended. Existing14/68/121s WAVs and Player unchanged; no fullsong acceptance."]}
    output.mkdir(parents=True, exist_ok=True)
    (output / "opening-music-fade-manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print("PASS fade source:2SHA/6driverbodies/5anchors/7calls/5percussion writes/6mutations/AH9+initialnull/cleanup1a56;conditional fresh20->84services,40->164;no inferred scene duration or WAV tail")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    audit(args.root, args.output)
