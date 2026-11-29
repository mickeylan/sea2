"""Source-authenticated CONDITIONAL music timing, NOT real-time/audio proof.

Reruns embedded OPEN music audit first; reads only fixed OPEN/FMDRV/D2 original
files as DATA. Writes derived JSON only inside project's Builds directory,
never original files or the separate research directory. No execution/saves/audio/install.
"""
import argparse
from pathlib import Path
import struct
import json

import importlib.util
import OpeningMusicTiming as timing

_spec = importlib.util.spec_from_file_location("embedded", Path(__file__).with_name("Trace-OpeningEmbeddedMusic.py"))
embedded = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(embedded)

BODIES = (
    (0x1d0, 0x245, "6ce4d769c243c34cbfabf28a9587cd1a0bd74da3555a94bd3cd82426c8aff96c"),
    (0x7fb, 0x818, "ee0494da1e4b60d192e2491dee5f2fef1bf972a3961289f38e788ec3038ab3b9"),
    (0x8ce, 0x932, "7197b5802a3bd70299dbe3f202be366a4de6aa10d12f7a2ef795f3730bda910c"),
    (0xb6e, 0xb92, "ba8eddb213825afabe629e5d2051ee8689e9084e957d863c5ad9cc2920b16804"),
    (0xc60, 0xc79, "7f498b2d96dc348f27bd4f8042d5e9772b1be928c24d20ae5678b85319d886ce"),
    (0xc79, 0xcb5, "7ae93123a770acb90f8436565e3c939ce5bb4e3fc1bb5d0d9d4ba84c2cc8a851"),
    (0x11a6, 0x1251, "b7737afc5dedba2f8e10d712072f45ab950e70ba755b34d303f7ca29ec431c9f"),
    (0x129b, 0x12cf, "296cd7d404472b4a111ad6a7a41c03ac09ab604a5a8b370ba3f031c8b964a1f3"),
)
require = embedded.require


def independent_check(events, result, divider):
    """Cumulative durations + integer-ceiling IRQ formula, no countdown simulation.

    Applies ONLY zero phase/pending, initial120, exactly one F2=89 at first parse,
    no later F2, immediate servicing, no external/reentrant state mutation.
    """
    first_irq = (65536 + 21597 - 1) // 21597
    if (first_irq - divider) % 16 == 0:
        first_irq += 1

    def irq_for_tick(tick):
        irq = first_irq + ((tick - 1) * 65536 + 16018 - 1) // 16018
        if (irq - divider) % 16 == 0:
            irq += 1
        return irq

    for channel, stream in enumerate(events):
        parsed = [e for e in result["trace"] if e["channel"] == channel and e["kind"] != "gate-close"]
        require(len(parsed) == len(stream), "independent first-pass token count")
        tick = 1
        closes = []
        for token, observed in zip(stream, parsed):
            require((observed["offset"], observed["opcode"], observed["tick"], observed["irq"]) ==
                    (token["offset"], token["opcode"], tick, irq_for_tick(tick)), "cumulative duration/ceil-IRQ token check")
            if token["kind"] == "note-token":
                duration = token["duration"] or 256
                gate = token["gate"]
                if 0 < gate < duration:
                    closes.append((tick + gate, irq_for_tick(tick + gate)))
                tick += duration
        actual_closes = [(e["tick"], e["irq"]) for e in result["trace"]
                         if e["channel"] == channel and e["kind"] == "gate-close"]
        require(actual_closes == closes, "independent gate<duration deadlines/parse-priority")
        require(tick == 4897, "independent full firstpass duration4896 + initialtick1")


def audit(root, output):
    embedded.audit(root, output)  # Fresh fixed-source/relocation/stream checks, NOT stale manifest trust.
    driver = (root / "FMDRV.COM").read_bytes()
    require(embedded.sha(driver) == embedded.DRIVER_SHA, "driver identity fresh")
    for a, b, digest in BODIES:
        require(embedded.sha(driver[a - 256:b - 256]) == digest, "music timing body%x" % a)
    calls = ((0x23f, 0x8ce), (0x8fa, 0xc79), (0x908, 0x11a6), (0xb84, 0x692), (0xb88, 0xb92),
             (0xc8a, 0xb6e), (0x9da, 0x7fb), (0x312, 0x7fb))
    for a, b in calls:
        require(driver[a - 256] == 0xe8 and (a + 3 + struct.unpack_from("<h", driver, a - 255)[0]) & 65535 == b,
                "aligned call%x->%x" % (a, b))
    require(driver[0xd6:0xe3].hex() == "a1180101061a017304ff061c01", "IRQ011a plus0118 carry011c")
    require(driver[0x701:0x70b].hex() == "bb4e46f7e3bb6400f7f3", "tempo exact17998 not rounded18000")
    require(driver[0x70d:0x716].hex() == "a31801c7061a010000", "tempo resetsphase notpending")
    require(driver[0x10a6:0x10ad].hex() == "803ed20500745f" and 0x11ad + driver[0x10ac] == 0x120c,
            "5d2zero skipsfade to120c, NOTearlyreturn; modulation continues")
    manifest = json.loads((output / "opening-embedded-music-manifest.json").read_text(encoding="utf-8"))
    events = [c["events"] for c in manifest["channels"]]
    tempo = [(channel, index, e["operands"]) for channel, stream in enumerate(events)
             for index, e in enumerate(stream) if e["opcode"] == 0xf2 and e["kind"] == "control"]
    require(tempo == [(0, 0, "59")], "one F2=89 before all first notes; no loop-segment tempo change")
    scenarios = []
    for divider in range(1, 17):
        result = timing.simulate(events, divider)
        independent_check(events, result, divider)
        require(result["musicTicks"] == 4897 and result["finalIncrement"] == 16018, "tick/tempo scenario result")
        require([c["firstFE"]["tick"] for c in result["channels"]] == [1153] * 4, "fourchannels FE atsame1153tick")
        require([c["firstFF"]["tick"] for c in result["channels"]] == [4897] * 4, "fourchannels firstFFat4897")
        require([c["countdownGateCloses"] for c in result["channels"]] == [191, 280, 103, 98], "gatecountdown closures")
        require(result["irqs"] == (20037 if divider == 4 else 20036), "16BIOS entry countdown idealIRQ alternatives")
        if divider == 1:
            require(result["traceSha256"] == "faece89af597a11931c8113b9c1041393e2a0cdb8e45551c36582b2d496c05f9", "defaultconditional trace regression")
            (output / "opening-music-timing-trace.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
        scenarios.append({k: v for k, v in dict(result, biosEntryCountdown=divider).items() if k != "trace"})
    report = {"kind": "OPEN-music-conditional-IRQ-firstpass-NOT-audio",
              "sources": manifest["sources"],
              "driverTimingBodies": [{"comStart": a, "comEnd": b, "sha256": h} for a, b, h in BODIES],
              "nearCalls": [{"site": a, "target": b} for a, b in calls],
              "initialTempo": 120, "initialIncrement": 21597,
              "firstTickTempo": 89, "runningIncrement": 16018,
              "irqAccumulatorModulus": 65536, "scenarios": scenarios,
              "assumptions": ["Driver128 enabled, initially nonbusy5e5=0 at each service opportunity, music installed, zero pending/accumulator phase0 at entry.",
                              "Initial tempo120; first parsed channel0 F2=89 resetsphase and increment, NOT pending queue.",
                              "Zero handler/CPU/I/O cost; no nested IRQs, locks, external control writes or callback effects.",
                              "5d2=0 skipsglobalfade, NOTsecondarymodulation:11a6 branches120c and stillupdates sixchannels/global5ce. This timing-only model excludes those state/register effects and assumes no effect on its tempo/duration counters; zeroCPUcost. Optional fifth stream absent.",
                              "BIOS chain countdown varied1..16, first-chain path skips drain but not accumulation.",
                              "Instrument eachchannel stop atFIRSTFF; originalrepeat behavior NOT replaced in Player."],
              "limits": ["IdealIRQ counts NOT observed wallclock timing, no claimed seconds/original runtime.",
                         "Pending011c not reset by tempo7fb; unknown track-entry pending/reentrancy excluded explicitly.",
                         "Gate-close records only b84 countdown path, NOT all keyoff/keyon writes or sound.",
                         "Control sideeffects F0/F4/F8 opaque; IRQ+structuraltiming only, NOT fullOPL/instrument/modulation.",
                         "Firstpasses synchronize FE1153/FF4897 under model; corroboration NOT original CPU proof.",
                         "No changes to existing silentPlayer/manualnaming/ordinary frontend; no originalexecution/saves/install."]}
    (output / "opening-music-timing-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS conditional opening music timing:8newdriverbodies/8alignedcalls/4anchors plus fresh embedded audit;16BIOScountdowns independently cumulative+ceil-IRQ checked;4FEtick1153/FFtick4897;20036or20037idealIRQs;NO audio/seconds/originalexecution")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    audit(args.root, args.output)
