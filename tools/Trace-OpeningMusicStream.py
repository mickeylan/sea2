"""Audit shortconditionalopening register prefix, NOT actualruntime/WAV/audio.

Only fixedreadonlyoriginals; D2 via priorcomparisonaudit only, never pairedsong.
WritesboundedJSON underBuilds; no COMEXE/BIOS/saves/researchwrites/install/Player.
"""
import argparse
from dataclasses import asdict, replace
import hashlib
import importlib.util
import json
from pathlib import Path
import random
import struct

import OpeningMusicStream as stream
from OpeningMusicSecondary import SecondaryChannel
from OpeningMusicWave import WaveState
from OpeningMusicTiming import simulate as timing_simulate

_spec = importlib.util.spec_from_file_location("secondaryaudit", Path(__file__).with_name("Trace-OpeningMusicSecondary.py"))
prior = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(prior)
embedded = prior.embedded
require = embedded.require

BODIES = (
    (0x1d0, 0x245, "6ce4d769c243c34cbfabf28a9587cd1a0bd74da3555a94bd3cd82426c8aff96c"),
    (0x8ce, 0x932, "7197b5802a3bd70299dbe3f202be366a4de6aa10d12f7a2ef795f3730bda910c"),
    (0xc79, 0xcb5, "7ae93123a770acb90f8436565e3c939ce5bb4e3fc1bb5d0d9d4ba84c2cc8a851"),
    (0x963, 0x9c7, "b87e2341c306936e0735802a7cdb01373f02f6e67c48da8874665a62b1382d4c"),
    (0x818, 0x833, "f97558b5b2a33f13361b0b32cf7040915af53b36267413f19fb7a91e02803291"),
    (0x8a3, 0x8ce, "bb8697781415a95a3edff11069caaa4c66fb7bfa202956321b1af0079095ac86"),
    (0x2a2, 0x317, "ffd1b59420007b03f2134f7d77fcef052e8fa270e8a0df46564197da70e20be0"),
    (0xb6e, 0xb92, "ba8eddb213825afabe629e5d2051ee8689e9084e957d863c5ad9cc2920b16804"),
    (0x9f8, 0xa4d, "c18a4e263ba5b5378fecd8c1664a67235d434c2ea71febe3fe17c677dd1f0669"),
    (0x79a, 0x7ca, "e136bf362e144801fdaac529aa4a0d7f12f98a971d3f1c5168da63031a322f6e"),
    (0xb0e, 0xb12, "70a464deee6289c3a43e89186526d5c9582fd2f942d911c4085178513f845c1b"),
)
CALLS = ((0x23f, 0x8ce), (0x8fa, 0xc79), (0x908, 0x11a6), (0xc8a, 0xb6e),
         (0x97e, 0x818), (0x9b9, 0x79a), (0x2cf, 0x8a3), (0x312, 0x7fb), (0xa49, 0x9c7))
ANCHORS = (
    (0x1e3, "80062001367304ff061e01"),
    (0x8f3, "833e1c01007407e87c03ff0e1c01833e1e01007407e89b08ff0e1e01faa11c010b061e0175d5"),
    (0x8a8, "b926002ac057f3aa5fc6450401c64506ffc6450730c645082dc6450901c745220100"),
    (0x2af, "a2d205a2d305a2d405a2d505"),
    (0x990, "0bc6742f268a740280ce028a652780c440b90200268a4405243fd0ee730802c23c3f7602b03f884512e8defd464780c403e2e1"),
)


def validate(driver):
    prior.validate(driver)
    prior.prior.validate(driver)
    for a, b, digest in BODIES:
        require(embedded.sha(driver[a - 256:b - 256]) == digest, "streambody%x" % a)
    for a, target in CALLS:
        require(driver[a - 256] == 0xe8 and (a + 3 + struct.unpack_from("<h", driver, a - 255)[0]) & 65535 == target,
                "streamalignedcall%x" % a)
    for a, encoded in ANCHORS:
        require(driver[a - 256:a - 256 + len(encoded) // 2].hex() == encoded, "streamanchor%x" % a)


def inputs():
    """Explicitdiagnosticentry, NOToriginalruntimecapture.8a3clears0..25ONLY."""
    channels = tuple(stream.StreamChannel(SecondaryChannel(flags=1, wave=WaveState(0)),
                                         0, 0, 0, 255, 1, 0, 0) for _ in range(4))
    #Twoextra melodic slots NOTresetbytrackselection, supplyexplicitnullstates.
    channels += tuple(stream.StreamChannel(SecondaryChannel(), 0, 0, 0, 255, 1, 0, 0) for _ in range(2))
    return channels


def independent_service_order(events, bios, budget):
    """Cumulative-duration+ceilIRQformulas, notbytecountdown/phaseaccumulation."""
    first = 4 + int(bios == 4)

    def delayed(irq):
        return irq + int((irq - bios) % 16 == 0)

    music = []
    tick = 1
    while True:
        irq = first if tick == 1 else delayed(first + ((tick - 1) * 65536 + 16017) // 16018)
        if irq > budget:
            break
        music.append(irq)
        tick += 1
    secondary = []
    number = 1
    while True:
        irq = delayed((number * 256 + 53) // 54)
        if irq > budget:
            break
        secondary.append(irq)
        number += 1
    expected = []
    for irq in sorted(set(music + secondary)):
        p, s = music.count(irq), secondary.count(irq)
        #Independentzippositions, noproductiondrain_order reuse.
        for i in range(max(p, s)):
            if i < p:
                expected.append((irq, "primary"))
            if i < s:
                expected.append((irq, "secondary"))
    tokens = []
    for index, es in enumerate(events):
        at = 1
        for e in es:
            if at > len(music):
                break
            tokens.append((music[at - 1], at, index, e["offset"], e["opcode"]))
            if e["kind"] == "note-token":
                at += e["duration"] or 256
    return expected, sorted(tokens, key=lambda x: (x[0], x[1], x[2])), len(music), len(secondary)


def audit(root, output):
    embedded.audit(root, output)
    driver, opening = (root / "FMDRV.COM").read_bytes(), (root / "OPEN.EXE").read_bytes()
    require(embedded.sha(driver) == embedded.DRIVER_SHA and embedded.sha(opening) == embedded.OPEN_SHA, "freshstream2sourceidentity")
    require(driver == Path("Logs/ui-static/opening-timer-driver.bin").read_bytes(), "sourcecopyidentity")
    validate(driver)
    for a, _, _ in BODIES:
        changed = bytearray(driver)
        changed[a - 256] ^= 1
        try:
            validate(changed)
        except ValueError:
            pass
        else:
            raise ValueError("streammutationaccepted")
    source = json.loads((output / "opening-embedded-music-manifest.json").read_text())
    events = [c["events"] for c in source["channels"]]
    require(source["directoryWordsRelativeToRecord"][4] == 0, "nullpercussionstream")
    patches = {t: opening[0x93a0 + t:0x93a0 + t + 22] for t in source["observedSharedPatchTargets"]}
    rng = random.Random(0xf096a)
    for _ in range(20000):
        ch = rng.randrange(6)
        patch = patches[rng.choice(sorted(patches))]
        counters = (rng.randrange(128), rng.randrange(128))
        caches = (rng.randrange(256), rng.randrange(256))
        operand, offset, global_volume = rng.randrange(256), rng.randrange(256), rng.randrange(256)
        state = stream.StreamChannel(SecondaryChannel(patch=patch, counters=counters, level_cache=caches),
                                     0, offset, 0, 255, 1, 0, 0)
        result, writes = stream.apply_volume(state, operand, ch, global_volume)
        add = 0 if ch >= 4 else global_volume // 2 if global_volume < 128 else global_volume - 64
        attenuation = min(127, min(127, operand % 128 + offset % 128) + add) // 2
        levels = tuple(min(63, patch[5 + i] % 64 + (attenuation if (patch[2] | 2) & (i + 1) else 0)) for i in range(2))
        expected_cache = tuple((base + (63 - base) * counter // 127) + cache // 64 * 64
                               for base, counter, cache in zip(levels, counters, caches))
        expected_writes = tuple((64 + (0, 1, 2, 8, 9, 10)[ch] + i * 3, expected_cache[i]) for i in range(2) if expected_cache[i] != caches[i])
        require((result.volume, result.secondary.base_levels, result.secondary.level_cache, result.secondary.counters, writes) ==
                (operand % 128, levels, expected_cache, counters, expected_writes), "independentliveF0withcounters")
    scenarios = []
    for bios in range(1, 17):
        result = stream.simulate(events, patches, inputs(), stream.QueueClock(stream.tempo_increment(120), 0, 0, 0, 0, bios), 0, 893, 0, 4096)
        expected, tokens, p, s = independent_service_order(events, bios, 4096)
        require([(e["irq"], e["phase"]) for e in result["services"]] == expected, "independentdualqueueceilIRQorder")
        require([(e["irq"], e["tick"], e["channel"], e["offset"], e["opcode"]) for e in result["consumed"]] == tokens,
                "independentcumulativedurationprefix")
        old = timing_simulate(events, bios)
        old_prefix = [(e["irq"], e["tick"], e["channel"], e["offset"], e["opcode"]) for e in old["trace"]
                      if e["kind"] != "gate-close" and e["irq"] <= 4096]
        require(tokens == old_prefix, "existingtimingtraceprefixunchanged")
        require(p < 1153 and all(e["opcode"] not in (254, 255) for e in result["consumed"]), "prefixbeforeFEFF")
        require(s == result["globalTick"] and result["clock"].irq == 4096, "source54carrycountglobalupdate")
        #ThisopeningprefixhasnoF7, aux40 cannotbeintroducedbyitscontrolgrammar.
        require(all(not c.secondary.flags & 2 and not c.secondary.aux & 64 for c in result["channels"]), "noimplicitglideflagsintheprefix")
        require(result["sharedSeed"] == 893, "prefixmodes2/4donotusefe2random")
        encoded = json.dumps(result["writes"], sort_keys=True, separators=(",", ":")).encode("ascii")
        summary = {"biosEntry": bios, "irqBudget": 4096, "primaryServices": p, "secondaryServices": s,
                   "parsedEvents": len(tokens), "requests": len(result["writes"]),
                   "primaryRequests": sum(e["phase"] == "primary" for e in result["writes"]),
                   "secondaryRequests": sum(e["phase"] == "secondary" for e in result["writes"]),
                   "registerTraceSha256": hashlib.sha256(encoded).hexdigest(), "finalClock": asdict(result["clock"])}
        scenarios.append(summary)
        if bios == 1:
            default = result
    #14/15entryvaluesareobservablebecauseF0mustretainthem; noapproximateaudioacceptance.
    report = {"kind": "conditional4096IRQ-opening-register-prefix-NOT-WAV", "sources": source["sources"],
              "driverBodies": [{"comStart": a, "comEnd": b, "sha256": h} for a, b, h in BODIES],
              "nearCalls": CALLS, "anchors": ANCHORS, "sourceMutationNegatives": 11,
              "independentF0Cases": 20000, "scenarios": scenarios,
              "explicitInputs": {"clock": "tempo120/21597,musicphase0,secondaryphase0,bothpending0,BIOSentry1..16,enabled128/nonbusy5e5,zeroCPU/I/O/reentry", "global": "5d2fade0,5d5volume0,5ce0,5d0seed893,active5d7/nullpercussion", "channels": "0..3 use8a3 fields0..25:flags1,identityFF,remaining1,gate0,phase/tick0,direction1/volume0/nullpatch;2c/2d/cache2a/28/29 explicitly0 NOTclearedby8a3.4..5 explicitnullstates NOTtrackselectionresets."},
              "limits": ["WAVnotgenerated/noOPLPCM/actualaudio. Firstcombinedrequestprefix underexplicitcallerconditionsNOToriginalruntimeentrycapture.",
                         "Source8a3clears38bytesoffset0..25, NOTcache28/29/2a/2c/2d; trackselection2a2clearsfade/globalvolume NOT5ce/seed/pending/secondaryphase. UnknownelapsedIRQs/controlhistory remain callerconditions.",
                         "Source8cealternatesoneprimaryFIRSTthenonesecondaryperdrainloop untilbothzero, notallprimarybeforeallsecondary. IndependentceilIRQ/durationchecksall16BIOSoffsets.",
                         "F0keepsactive14/15counters, F4resetscounters; keyoff/note/F8sharelatestsecondarypitch+levelcache ratherthanindependent snapshots.",
                         "4096IRQprefixstopsbeforefirstFE/FF. Fullrepeat/end858callback/5d6/lifetime unsupported; no audiofade/reentry/CPUcost/chipinitialization capture.",
                         "Needauthenticateactualentry/controlinitialization andcompleteOPLofflinePCM renderer beforefaithfulWAV. RegisterJSON aloneNOTsoundacceptance.",
                         "No originalCOMEXE/BIOS/saves/researchwrites/install/commit/push/Player-menu-manualnamechanges."]}
    trace = {"kind": report["kind"], "inputs": report["explicitInputs"], "scenario": scenarios[0],
             "writes": default["writes"], "services": default["services"], "consumedEvents": default["consumed"],
             "finalChannels": [asdict(c) | {"secondary": asdict(c.secondary) | {"patch": c.secondary.patch.hex() if c.secondary.patch is not None else None}} for c in default["channels"]]}
    (output / "opening-music-register-prefix.json").write_text(json.dumps(trace, indent=2) + "\n", encoding="utf-8")
    report["traceFileSha256"] = embedded.sha((output / "opening-music-register-prefix.json").read_bytes())
    (output / "opening-music-stream-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS shortregisterstream:11bodies/9calls/5anchors/11mutations;20000liveF0cases;16BIOSentryceilIRQorders/unchangedprimaryprefix;%drequests(%dsecondary)/4096IRQs;NO WAV" % (scenarios[0]["requests"], scenarios[0]["secondaryRequests"]))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    audit(args.root, args.output)
