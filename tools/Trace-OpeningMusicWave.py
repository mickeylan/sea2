"""Authenticate bounded software modulation-wave steps, NOT PCM/OPL/WAV.

Fixed original reads via embedded audit, derived JSON only inside Builds.
No original execution/BIOS/saves/research writes/dependency installation.
"""
import argparse
import importlib.util
import json
from pathlib import Path
import random
import struct

import OpeningMusicWave as model

_spec = importlib.util.spec_from_file_location("embedded", Path(__file__).with_name("Trace-OpeningEmbeddedMusic.py"))
embedded = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(embedded)
require = embedded.require

BODIES = (
    (0xf66, 0xf7f, "064bf4be129bbd18c1698e0355ab7ef30109b275e9b83159de93bdb3ad742b8a"),
    (0xf7f, 0xf88, "d4154b36671377b953e634e5dd95e7b2ffbb7c3f2a74a9655695ff707c337a88"),
    (0xf88, 0xfac, "61bfb0d403f17cb7bd3e16c476ddad2d589bf8077f48739101b73d27e8560ffb"),
    (0xfac, 0xfc1, "1f2d83c4cefe4dc377bf789b873896568fbab48bdbb05006349cfd55608c11ff"),
    (0xfc1, 0xfe2, "fa224bd8ec7ce98fcbcb2cea1e8e559603e4b06009e17ce89555af57c4edaa37"),
    (0xfe2, 0x100c, "3b3d68fc2625c37f01bfe8cf769f78d169c8d69c7826f523e8e72eaf8571aa67"),
    (0x1016, 0x1030, "6e37ddd23d3a4514e71051195f95b88b5a44daf3376566ef764fdde8032d8abc"),
    (0x1110, 0x11a6, "71414b5117718abe239bf183db4acb0ea99962e0eb9f25c57de1afbbc0dacc2b"),
    (0x11a6, 0x1251, "b7737afc5dedba2f8e10d712072f45ab950e70ba755b34d303f7ca29ec431c9f"),
)
CALLS = ((0xf7f, 0xf66), (0xfb3, 0xf66), (0x1197, 0x1016), (0x119b, 0x1030),
         (0x119f, 0x10a5), (0x1225, 0x1110), (0x122a, 0xfac), (0x908, 0x11a6))
HANDLERS = (0xf7f, 0xfc1, 0xf88, 0xfe2, 0xfac)
WAVE_TABLE_SHA = "9d1f1ce5cfa3f075920fed7e7c90abd2a4adb12ee0df27b3503dcf465ee94d42"
ANCHORS = (
    (0x1016, "268a5c0e2aff80fb0476022bdbd1e3ff970c103d0080750140c3"),
    (0x11a6, "803ed20500745f"),
    (0x124c, "ff06ce05c3"),
    (0xffc, "b98303f7e9b9ff7ff7f98bc2a3d005"),
)


def validate_source(driver):
    for a, b, digest in BODIES:
        require(embedded.sha(driver[a - 256:b - 256]) == digest, "wavebody%x" % a)
    for a, target in CALLS:
        require(driver[a - 256] == 0xe8 and (a + 3 + struct.unpack_from("<h", driver, a - 255)[0]) & 65535 == target,
                "wavecall%x" % a)
    for a, value in ANCHORS:
        require(driver[a - 256:a - 256 + len(value) // 2].hex() == value, "waveanchor%x" % a)
    require(embedded.sha(driver[0xf0c:0xf16]) == WAVE_TABLE_SHA and
            struct.unpack_from("<5H", driver, 0xf0c) == HANDLERS, "wave5handler table")
    # Explicitly close the previously truncated-path interpretation.
    require(0x11ad + driver[0x10ac] == 0x120c and driver[0x1125:0x1128].hex() == "e8e8fe",
            "5d2zero branches120c, calls1110 at1225; NOTreturn")
    require(driver[0x4ce:0x4d2].hex() == "00007d03", "fixedinitial5ce0/sharedseed5d0=893 NOTproventrackentry")


def independent(mode, values):
    """Scalar sign/range reference, not CPU instruction emulation or scheduling."""
    speed, direction, phase, tick, seed = values
    signed = lambda n: n - 65536 if n >= 32768 else n
    mode = mode if mode < 5 else 0
    if mode in (0, 2, 4):
        n = signed(phase)
        delta = (speed * (2 if mode == 2 else 1) * direction) % 65536
        candidate = signed((phase + delta) % 65536)
        cross = (n < 0) != (candidate < 0)
        if mode == 0:
            ax = phase if cross else candidate % 65536
            phase = -ax % 65536 if cross else ax
        elif mode == 2:
            reverse = cross and (signed(direction) < 0) != (candidate < 0)
            if reverse:
                direction = -direction % 65536
            else:
                phase = candidate % 65536
            ax = phase
        else:
            phase = 32767 if phase == 32767 or cross else candidate % 65536
            ax = phase
    elif mode == 1:
        interval = 32767 // speed  # preserves zero divisor errors
        q = tick // interval
        phase = (32767, 32768)[q % 2]
        ax = phase
    else:
        divisor = (32767 // speed) | 1
        # Divisibility independent of signed truncation's remainder sign.
        if signed(tick) % divisor == 0:
            product = signed(seed) * 899
            magnitude = abs(product) % 32767
            seed = (magnitude if product >= 0 else -magnitude) % 65536
        ax = seed
    if ax == 32768:
        ax = 32769
    return ax, (speed, direction, phase, tick, seed)


def audit(root, output):
    embedded.audit(root, output)
    driver = (root / "FMDRV.COM").read_bytes()
    opening = (root / "OPEN.EXE").read_bytes()
    require(embedded.sha(driver) == embedded.DRIVER_SHA and embedded.sha(opening) == embedded.OPEN_SHA, "freshwave2sources")
    validate_source(driver)
    # Controlled bodies/table mutations reject, rather than interpreting alternatecode.
    for address in [a for a, _, _ in BODIES] + [0x100c]:
        changed = bytearray(driver)
        changed[address - 256] ^= 1
        try:
            validate_source(changed)
        except ValueError:
            pass
        else:
            raise ValueError("mutatedwavebody accepted%x" % address)
    rng = random.Random(0x1016)
    checks = faults = 0
    for i in range(30000):
        mode = i % 7
        values = tuple(rng.randrange(65536) for _ in range(5))
        try:
            expected = independent(mode, values)
        except ZeroDivisionError:
            try:
                model.step(mode, model.WaveState(*values))
            except ZeroDivisionError:
                faults += 1
            else:
                raise ValueError("divisionfaultnotpreserved")
        else:
            result = model.step(mode, model.WaveState(*values))
            require((result.output_word, tuple(vars(result.state).values())) == expected, "independentwavecase")
            checks += 1
    manifest = json.loads((output / "opening-embedded-music-manifest.json").read_text())
    records = []
    for target in manifest["observedSharedPatchTargets"]:
        patch = opening[0x93a0 + target:0x93a0 + target + 22]
        speed = int.from_bytes(patch[12:14], "little")
        mode = patch[14]
        samples = []
        # Syntheticfirst12steps with explicit start and manualtickadvance, NOT1110delay.
        state = model.WaveState(speed, random_seed=893)
        for _ in range(12):
            result = model.step(mode, state)
            expected = independent(mode, tuple(vars(state).values()))
            require((result.output_word, tuple(vars(result.state).values())) == expected, "referencedpatchwave")
            samples.append({"input": vars(state), "output": result.output_word, "state": vars(result.state)})
            state = model.WaveState(result.state.speed, result.state.direction, result.state.phase,
                                    (state.tick + 1) % 65536, result.state.random_seed)
        records.append({"patchOffset": target, "speedWord": speed, "mode": mode, "patch21Nonzero": patch[21] != 0,
                        "samples": samples})
    require([(r["patchOffset"], r["mode"]) for r in records if r["patch21Nonzero"]] ==
            [(144, 4), (386, 2), (430, 2), (826, 2), (870, 2)], "actualenabledpatchwave4and2")
    report = {"kind": "softwaremodulation-wave-single-step-NOT-WAV", "sources": manifest["sources"],
              "driverBodies": [{"comStart": a, "comEnd": b, "sha256": h} for a, b, h in BODIES],
              "nearCalls": CALLS, "anchors": ANCHORS, "waveHandlers": HANDLERS, "waveTableSha256": WAVE_TABLE_SHA,
              "independentRandomCases": 30000, "matchingNonfaultCases": checks, "matchingFaultCases": faults,
              "mutationNegatives": 10, "patchWaveViews": records,
              "correction": "5d2=0 skipsglobalfade to120c, NOTsecondaryreturn. Sixchannelmodulation remainsreachable and5ceincrements. Timingtoolfull11a6..1251body/branch corrected; idealnoteschedule unchanged underexplicitcounterisolation/zerocost.",
              "limits": ["UserWAVselected. This tool generatesJSON, not sound/WAV or completeper-tickregisterstream.",
                         "Onlyf66/5wavehandlers/1016step. No1110delay/state-machine,1030pitchdepth,10a5volume,sharedseed scheduling/globalcallbacks/reentrancy/PCM synthesis.",
                         "120syntheticsteps explicitphase0/direction1/tick0/seed893 withmanualtickadvance; NOT actualfirst120openingmodulationevents.",
                         "Actualnonzeropatch21 selects4or2, NOTauthorizationtoomitotherdriverbehavior. All5wavefunctions transcribed,0..255modefallbacktested.",
                         "AX8000 maps8001 only atreturn; storedphase/seedunchanged. f7f AXispre-negationphase,notnecessarilynewstoredphase.",
                         "ZeroDIV/IDIV faults are preserved as errors; no clamping/fill. No claimarbitrarycallerstate is reached byopening.",
                         "No originalCOMEXE/BIOSexecution/saves/researchwrites/installs/commits/pushes; existingPlayer/menu/manualnames unchanged."]}
    (output / "opening-music-wave-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS modulationwave audit:9bodies/8calls/4anchors/5handler table;30000independentcases(%dfaults)/10mutations/10patchviews120syntheticsteps;5d2zeroNOTreturn;NO WAV" % faults)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    audit(args.root, args.output)
