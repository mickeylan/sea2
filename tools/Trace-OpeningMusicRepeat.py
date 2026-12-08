"""Source-audited first pass + one continuous FF->FE traversal, NOT a full song.

Fixed read-only OPEN.EXE/FMDRV.COM (D2 comparison only via prior audit).
No original execution/BIOS/saves/research writes. Output stays under Builds.
"""
import argparse
from dataclasses import replace
import importlib.util
import json
from pathlib import Path
import struct

import OpeningMusicStream as stream

_spec = importlib.util.spec_from_file_location("streamaudit", Path(__file__).with_name("Trace-OpeningMusicStream.py"))
prior = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(prior)
require, sha = prior.require, prior.embedded.sha


def validate(driver, opening):
    require(sha(driver) == prior.embedded.DRIVER_SHA and sha(opening) == prior.embedded.OPEN_SHA, "repeat source identities")
    prior.validate(driver)
    require(sha(driver[0xa12:0xa44]) == "dae25d1ed4045919a3e68468cf9e038486725845c77e8eed56c3a04df5acbd7c", "b12 FF body")
    require(sha(driver[0xa6e:0xad2]) == "47168eac62c04663c494b804e363a30c980f9d04e679922ad6d5472649ace86c", "b6e/b92 parser body")
    require(driver[0xa24:0xa40].hex() == "c6450730c645082dc6450901c6450a00c6450b00c7450c00008b7502", "FF exact reset fields and repeat SI")
    require(driver[0xa15:0xa24].hex() == "2bf6803ed605007422f6450401751c", "FF 5d6/flag0 guards")
    # OPEN starts the embedded tune and enables repeat, later disables repeat
    # and requests fade. These call bytes do NOT determine elapsed scene time.
    for site, target in ((0x55eb, 0x4b80), (0x4bd7, 0x4be4), (0x860c, 0x4be4), (0x8664, 0x4c0b)):
        require(opening[site] == 0xe8 and site + 3 + struct.unpack_from("<h", opening, site + 1)[0] == target,
                "aligned OPEN music control call%x" % site)
    require(opening[0x8608:0x860c].hex() == "2ac0900e" and opening[0x8660:0x8664].hex() == "b028900e", "OPEN disable repeat then AH2 fade40")


def focused_tests(events, patches):
    count = 0
    args = (patches, prior.inputs(), stream.QueueClock(stream.tempo_increment(120), 0, 0, 0, 0, 1), 0, 893, 0)
    # Invalid targets/compact first note/changed loop duration/unsupported control
    # must not silently use predecoded firstpass duration after a real FF reset.
    variants = []
    for change in ("marker", "compact", "duration", "control", "pointer"):
        es = [[dict(e) for e in channel] for channel in events]
        marker = next(i for i, e in enumerate(es[0]) if e["opcode"] == 254)
        note = next(e for e in es[0][marker + 1:] if e["kind"] == "note-token")
        if change == "marker":
            es[0][marker]["opcode"] = 248
        elif change == "compact":
            note["opcode"] += 96
        elif change == "duration":
            note["duration"] += 1
        elif change == "control":
            es[0][marker + 1]["opcode"] = 0xf7
        else:
            es[0][-1]["repeat_pointer"] += 1
        variants.append(es)
    for es in variants:
        try:
            stream.simulate_repeat_once(es, *args)
        except ValueError:
            count += 1
        else:
            raise ValueError("invalid repeat accepted")
    # Exhaustive flags plus representative aux: keyoff preserves all unrelated
    # driver/modulation fields. FF must not manufacture a fresh channel reset.
    base = prior.inputs()[0]
    for flags in range(256):
        for aux in (0, 63, 192, 255):
            s = replace(base.secondary, flags=flags, aux=aux, pitch_cache=0x3abc,
                        wave=replace(base.secondary.wave, tick=123))
            c = replace(base, secondary=s, volume=37, identity=42, offset=9, transpose=11, cursor=17)
            result, writes = stream.key_off(c, 0)
            require(result == replace(c, secondary=replace(s, flags=flags & 0x5f, aux=aux & 0xbf, pitch_cache=0x1abc)) and
                    writes == ((0xb0, 0x1a),), "keyoff masks preserve unrelated snapshot")
            count += 1
    return count


def trace(root, evidence, prefix, fresh_audit=True):
    if fresh_audit:
        prior.audit(root, evidence)
    driver = (root / "FMDRV.COM").read_bytes()
    opening = (root / "OPEN.EXE").read_bytes()
    validate(driver, opening)
    for position in (0xa12, 0xa24, 0xa3d, 0xab8):
        changed = bytearray(driver)
        changed[position] ^= 1
        try:
            validate(changed, opening)
        except ValueError:
            pass
        else:
            raise ValueError("FF/parser mutation accepted")
    source = json.loads((evidence / "opening-embedded-music-manifest.json").read_text())
    events = [c["events"] for c in source["channels"]]
    patches = {t: opening[0x93a0 + t:0x93a0 + t + 22] for t in source["observedSharedPatchTargets"]}
    tests = focused_tests(events, patches)
    expanded = []
    for es in events:
        marker = next(i for i, e in enumerate(es) if e["opcode"] == 254)
        expanded.append(es + es[marker + 1:-1])
    result = stream.simulate_repeat_once(events, patches, prior.inputs(),
             stream.QueueClock(stream.tempo_increment(120), 0, 0, 0, 0, 1), 0, 893, 0)
    cutoff = result["cutoffIRQ"]
    require(cutoff == 35354 and result["cutoffTick"] == 8641 and result["firstFFTick"] == 4897 and
            not result["stoppedBeforeFirstFF"] and result["stoppedBeforeSecondFF"], "one repeat conditional boundary")
    # Independent cumulative-duration + ceil-IRQ formulas, not loop simulation.
    order, tokens, p, s = prior.independent_service_order(expanded, 1, cutoff - 1)
    require([(e["irq"], e["phase"]) for e in result["services"]] == order and p == 8640 and s == 7457,
            "all continuation dualqueue service times independently agree")
    actual = [(e["irq"], e["tick"], e["channel"], e["offset"], e["opcode"]) for e in result["consumed"]]
    require(actual == tokens and len(actual) == 2142, "every firstpass+repeat event independently timed")
    ff = [e for e in result["consumed"] if e["opcode"] == 255]
    require(len(ff) == 4 and all(e["irq"] == 20036 and e["tick"] == 4897 for e in ff), "four firstFF handled within same tick")
    require(len(result["writes"]) == 26552 and [e for e in result["writes"] if e["irq"] <= 4096] == prefix["writes"], "request count and delivered shortprefix")
    first = stream.simulate_first_pass(events, patches, prior.inputs(),
            stream.QueueClock(stream.tempo_increment(120), 0, 0, 0, 0, 1), 0, 893, 0)
    require(result["writes"][:len(first["writes"])] == first["writes"], "delivered fullfirstpass requests unchanged")
    # At the actual FF boundary each channel first issues its retained live B0
    # keyoff; no reinitialization writes or chip reset inserted at the join.
    for ch in range(4):
        boundary = [e for e in result["writes"] if e["irq"] == 20036 and e["phase"] == "primary" and e["channel"] == ch]
        require(boundary and (boundary[0]["register"], boundary[0]["value"]) ==
                (0xb0 + ch, (first["channels"][ch].secondary.pitch_cache & 0xdfff) >> 8), "FF off uses current live cache")
    print("PASS original FF->FE continuation:2sourceSHA/FF+parser bodies/4OPEN controlcalls/4mutations/%dfocusedtests;2142events/8640primary+7457secondary exact times/26552requests;NOT natural ending/fullscene" % tests)
    return {"kind": "conditional8640tick-opening-firstpass-plus-oneFF-FE-repeat-NOT-fullscene",
            "inputs": dict(prefix["inputs"], repeat="5d6=1 throughout; original enables repeat, OPEN scene-driven disable/fade elapsed time NOT modeled"),
            "scenario": {"irqBudget": cutoff, "primaryServices": p, "secondaryServices": s,
                         "parsedEvents": len(actual), "requests": 26552, "FFEffectsExecuted": True,
                         "completedFFRestartsPerChannel": 1, "cutoffBeforeSecondFFTick": 8641,
                         "extent": "4896-tick firstpass + actual3744-tick FE section reexecuted; not new hidden notes or PCM copy"},
            "writes": result["writes"], "consumedEvents": result["consumed"]}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--evidence", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    prior.audit(args.root, args.evidence)
    prefix = json.loads((args.evidence / "opening-music-register-prefix.json").read_text())
    result = trace(args.root, args.evidence, prefix, False)
    (args.evidence / "opening-one-repeat-registers.json").write_text(json.dumps(result, separators=(",", ":")) + "\n", encoding="utf-8")
