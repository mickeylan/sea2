"""Source-authenticated1110/1030/10a5 channel step toward offline WAV, NO audio.

Only fixed original reads (D2 comparison via embeddedaudit), Builds JSON writes.
No original execution/BIOS/saves/research writes/install or runtime changes.
"""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import random
import struct

import OpeningMusicModulation as model
from OpeningMusicWave import WaveState

_spec = importlib.util.spec_from_file_location("embedded", Path(__file__).with_name("Trace-OpeningEmbeddedMusic.py"))
embedded = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(embedded)
require = embedded.require

BODIES = (
    (0x1030, 0x10a5, "14ff6b9454d9326a08756d01ff03d77fbcacf1c9c1d9bd6bfba4c50667dc28e5"),
    (0x10a5, 0x1110, "b24f29b6dd61825ee701005ec5ad4d47497d262b2cabbd661863caac01d77194"),
    (0x79a, 0x7ca, "e136bf362e144801fdaac529aa4a0d7f12f98a971d3f1c5168da63031a322f6e"),
    (0x7ca, 0x7fb, "ac9bcf38cc84150d40a5540283dc455d46bfd16988e04d268026f16f23d2061c"),
    (0x1110, 0x11a6, "71414b5117718abe239bf183db4acb0ea99962e0eb9f25c57de1afbbc0dacc2b"),
)
CALLS = ((0x10a1, 0x7ca), (0x1102, 0x79a), (0x1197, 0x1016),
         (0x119b, 0x1030), (0x119f, 0x10a5), (0x1225, 0x1110))
ANCHORS = (
    (0x111f, "268a5c1083e30fd1e38b87000689451e268b440c89451c0bc07506804d1b03eb62"),
    (0x1157, "268a44140ac0740ffec8741f2ae4d1e0d1e0894520eb3426807c0e04740da1ce05894520eb12ff4d2075232bc0894520894524c74522010080651bfc804d1b02"),
    (0x108a, "f7e303cb7306d1d9d1ead1d8f7f1"),
    (0x10c7, "268a44119832c42ac48ac883e17f8ac433c3f7e1bbfefff7f3"),
)
DEPTH_SHA = "81f697cec46eae7a9f1881b1c5d7b6d0a86ef83432e2d1a827eba7a24c67e2c0"


def validate(driver):
    for a, b, h in BODIES:
        require(embedded.sha(driver[a - 256:b - 256]) == h, "modulationbody%x" % a)
    for a, target in CALLS:
        require(driver[a - 256] == 0xe8 and (a + 3 + struct.unpack_from("<h", driver, a - 255)[0]) & 65535 == target,
                "modulationcall%x" % a)
    for a, h in ANCHORS:
        require(driver[a - 256:a - 256 + len(h) // 2].hex() == h, "modulationanchor%x" % a)
    require(embedded.sha(driver[0x500:0x520]) == DEPTH_SHA and
            struct.unpack_from("<16H", driver, 0x500) == model.DEPTHS, "source16depths")


def reference_pitch(wave, depth, table_depth, base):
    """Separate scalar formula/fault reference, no model DIV/IDIV/word helpers."""
    w = wave - 65536 if wave >= 32768 else wave
    d = depth - 256 if depth >= 128 else depth
    product = w * d
    q = abs(product) // 127 * (-1 if product < 0 else 1)
    if not -32768 <= q <= 32767:
        raise OverflowError("signed quotient")
    n, octave = base % 1024, (base // 1024) % 8
    if q >= 0:
        f = n + ((n * q // 32767) * table_depth // 32767)
        if f - n > 65535:
            raise OverflowError("unsigned quotient")
        f %= 65536
        while f > 1023 and octave < 7:
            f //= 2
            octave += 1
        if f > 1023:
            f = 1023
    else:
        extra = (-q) * table_depth // 32767
        if extra > 65535:
            raise OverflowError("unsigned quotient")
        denominator = 32767 + extra
        numerator = n * 32767
        shift = int(denominator >= 65536)
        f = (numerator // (2 ** shift)) // (denominator // (2 ** shift))
    return octave * 1024 + f


def reference_volume(wave, mode, depth, weights, levels, caches, slot):
    v = wave - 65536 if wave >= 32768 else wave
    if mode == 1:
        shape = 65535 if v < 0 else 0
    elif mode == 2:
        shape = (2 * abs(v)) % 65536
    elif mode == 4:
        shape = 2 * wave % 65536
    else:
        shape = wave
    d = depth - 256 if depth >= 128 else depth
    amount = (65535 - shape if d < 0 else shape) * (abs(d) % 128) // 65534
    counters = tuple(amount * (weight % 16) // 15 for weight in weights)
    new = tuple((63 - ((63 - level % 64) - (63 - level % 64) * counter // 127)) + cache // 64 * 64
                for level, counter, cache in zip(levels, counters, caches))
    writes = tuple((64 + slot + i * 3, new[i]) for i in range(2) if new[i] != caches[i])
    return counters, new, writes


def audit(root, output):
    embedded.audit(root, output)
    driver = (root / "FMDRV.COM").read_bytes()
    opening = (root / "OPEN.EXE").read_bytes()
    require(embedded.sha(driver) == embedded.DRIVER_SHA and embedded.sha(opening) == embedded.OPEN_SHA, "fresh2modulationsources")
    validate(driver)
    for a in [a for a, _, _ in BODIES] + [0x600]:
        changed = bytearray(driver)
        changed[a - 256] ^= 1
        try:
            validate(changed)
        except ValueError:
            pass
        else:
            raise ValueError("modulationsourcemutationaccepted")
    rng = random.Random(0x1030)
    pitch_passes = pitch_faults = 0
    for _ in range(20000):
        wave, dep, table, base = rng.randrange(65536), rng.randrange(256), rng.randrange(65536), rng.randrange(8192)
        try:
            expected = reference_pitch(wave, dep, table, base)
        except OverflowError:
            try:
                model.pitch_word(wave, dep, table, base)
            except OverflowError:
                pitch_faults += 1
            else:
                raise ValueError("modulationoverflowlost")
        else:
            require(model.pitch_word(wave, dep, table, base) == expected, "independentpitchmapping")
            pitch_passes += 1
        mode, depth = rng.randrange(256), rng.randrange(256)
        weights = (rng.randrange(256), rng.randrange(256))
        levels, caches = (rng.randrange(64), rng.randrange(64)), (rng.randrange(256), rng.randrange(256))
        channel = rng.randrange(6)
        result = model.volume_requests(wave, mode, depth, weights, levels, caches, channel)
        expected = reference_volume(wave, mode, depth, weights, levels, caches, (0, 1, 2, 8, 9, 10)[channel])
        require((result.counters, result.level_cache, result.writes) == expected, "independentvolumemapping")
    source = json.loads((output / "opening-embedded-music-manifest.json").read_text())
    records = []
    for target in source["observedSharedPatchTargets"]:
        patch = opening[0x93a0 + target:0x93a0 + target + 22]
        if not patch[21]:
            continue
        # Explicit synthetic sustainednote, onechannel, not reconstructed actualsong.
        wave, aux, table_depth = WaveState(0), 131, 0
        base, pcache = 0x1202, 0x3202
        levels, caches, counters = (20, 8), (148, 72), (0, 0)
        samples = []
        active_steps = writes = 0
        for global_tick in range(512):
            result = model.envelope_step(patch, 192, aux, wave, table_depth, base, pcache,
                                         levels, caches, counters, 3, global_tick)
            if result.wave_output is not None:
                active_steps += 1
                expected_pitch = reference_pitch(result.wave_output, patch[15], result.table_depth, base)
                next_cache = expected_pitch | (pcache & 8192)
                pitch_writes = () if expected_pitch == pcache & 0xdfff else ((163, expected_pitch & 255), (179, next_cache >> 8))
                expected_v = reference_volume(result.wave_output, patch[14], patch[17], patch[18:20], levels, caches, 8)
                require(result.writes == pitch_writes + expected_v[2], "combinedpitchthenvolumeorder")
                require(result.pitch_cache == (pcache if not pitch_writes else next_cache), "combinedpitchcache")
                require((result.volume.counters, result.volume.level_cache) == expected_v[:2], "combinedvolume")
            samples.append({"globalTick": global_tick, "wave": vars(result.wave), "aux": result.aux_flags,
                            "output": result.wave_output, "pitchCache": result.pitch_cache,
                            "counters": result.volume.counters, "levelCache": result.volume.level_cache,
                            "writes": result.writes})
            writes += len(result.writes)
            wave, aux, table_depth, pcache = result.wave, result.aux_flags, result.table_depth, result.pitch_cache
            caches, counters = result.volume.level_cache, result.volume.counters
        encoded = json.dumps(samples, sort_keys=True, separators=(",", ":")).encode("ascii")
        records.append({"patchOffset": target, "patchHex22B": patch.hex(), "steps": 512,
                        "activeSteps": active_steps, "orderedRequests": writes,
                        "traceSha256": hashlib.sha256(encoded).hexdigest(), "first8": samples[:8], "last8": samples[-8:]})
    require([r["patchOffset"] for r in records] == [144, 386, 430, 826, 870], "all5enabledreferencedpatches")
    report = {"kind": "1110-channel-step+1030pitch+10a5volume-NOT-WAV", "sources": source["sources"],
              "driverBodies": [{"comStart": a, "comEnd": b, "sha256": h} for a, b, h in BODIES],
              "nearCalls": CALLS, "anchors": ANCHORS, "sourceDepth16Words": model.DEPTHS, "depthTableSha256": DEPTH_SHA,
              "independentPitchCases": 20000, "matchingPitchCases": pitch_passes, "matchingPitchFaults": pitch_faults,
              "independentVolumeCases": 20000, "sourceMutationNegatives": 6, "syntheticSustainedPatchCases": records,
              "explicitSyntheticInputs": "channel3,flagsC0,aux83,phase/tick/speed0,direction1,seed893,base1202,cache3202,levels20/8,caches148/72,counters0;globaltick0..511 incrementsmanually.",
              "limits": ["WAVchosen butnotgenerated. No OPL/PCM synthesis or actualaudio/originalexecution.",
                         "1110onechannel delay/reload/wave/pitch/volumeupdate nowcomposed. GlobalIRQ ordering/6channelsharedstate/primarynoteevents/F0/F4/callbacks/reentry NOTcomposedfullsong.",
                         "aux40dispatcher glide rejects1110entry explicitly, notsilentlyomitted;1235 enters103d directly andneedsseparatehandling.",
                         "512stepsper5patch=2560syntheticsteps withfixedsustainednote NOTactualopeningfirst2560events orauthenticatedelapsedtime.",
                         "Sourcehashes+different scalarformulas+manualreview NOTCPUexecutionproof. No source expectationschanged.",
                         "16bitDIV/IDIVoverflowfaults raised, nofill/clamping;actualopeningpatchcasespassedwithoutfault.",
                         "No originalCOMEXE/BIOSexecution/saves/researchwrites/install/commit/push; runtime/menu/manualnames/silentpreview unchanged."]}
    (output / "opening-music-modulation-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS channelmodulation audit:5bodies/6calls/4anchors/16depths;20000pitch(%dfaults)+20000volume/6mutations/5patches2560syntheticsteps;NO WAV" % pitch_faults)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    audit(args.root, args.output)
