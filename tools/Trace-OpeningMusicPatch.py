"""Fixed-source F4 installation/ordered OPL-register requests, NOT audio.

Only reads OPEN.EXE/FMDRV.COM/D2.MML(comparison-only), writes derived Builds JSON.
No original execution/hardware/saves/research writes. The73e local byte consumer
below is NOT a CPU emulator or evidence for full driver/callback lifecycle.
"""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import struct

import OpeningMusicPatch as model

_spec = importlib.util.spec_from_file_location("embedded", Path(__file__).with_name("Trace-OpeningEmbeddedMusic.py"))
embedded = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(embedded)
require = embedded.require

BODIES = (
    (0x638, 0x658, "f83346544dcdea08ea3b40eadcc794e08189346d6cc5d4a08ab2f2cef90f9c20"),
    (0x658, 0x670, "714eae2d5b92a1c0e751c1bf952b880ae48645ea7c566b3743b592ea1eb50241"),
    (0x6ae, 0x6f0, "4e0b9a306caec15a663005feaf9f8970a1847e71eefd487769502bfc1b845973"),
    (0x73e, 0x79a, "f9af76dac54e672278dddbd10db8eab0d58b9e4c6d893d6e2744b0d993cbbaf7"),
    (0x79a, 0x7ca, "e136bf362e144801fdaac529aa4a0d7f12f98a971d3f1c5168da63031a322f6e"),
    (0x818, 0x833, "f97558b5b2a33f13361b0b32cf7040915af53b36267413f19fb7a91e02803291"),
    (0x963, 0x9c7, "b87e2341c306936e0735802a7cdb01373f02f6e67c48da8874665a62b1382d4c"),
    (0x9c7, 0x9d8, "a2b5a0e8f79f27a4d093a770f0b0aa8e9a356d69da2884121574c646bb761fd9"),
    (0x9f8, 0xa4d, "c18a4e263ba5b5378fecd8c1664a67235d434c2ea71febe3fe17c677dd1f0669"),
)
CALLS = ((0x663, 0x638), (0x66a, 0x648), (0x6b9, 0x658), (0x6bf, 0x658),
         (0x6ca, 0x658), (0x6d0, 0x658), (0x6d8, 0x658), (0x6e1, 0x658),
         (0x744, 0x658), (0x74c, 0x658), (0x755, 0x658), (0x75e, 0x658),
         (0x766, 0x658), (0x76e, 0x658), (0x776, 0x658), (0x77e, 0x658),
         (0x786, 0x658), (0x78e, 0x658), (0x796, 0x658), (0x97e, 0x818),
         (0x9b9, 0x79a), (0x9d3, 0x96a), (0xa08, 0x6ae), (0xa12, 0x73e),
         (0xa49, 0x9c7), (0x7c6, 0x658))
ANCHORS = (
    (0x658, "9cfa52ba880386c4ee86c4e8d2ffba8903eee8dbff5a9dc3"),
    (0x9c7, "51c6451400c64515008a4505e894ff59c3"),
    (0xa16, "268a4405884528268a4406884529268a440b88451a80651b7f806504fb26807c1500740e804d0404f64504087404804d1b80"),
)


def consume_73e(code, patch, channel, operator):
    """Independent linear decoder of ONLY this11-LODS/OUT-request body.

    Consumes original instruction bytes, computes AH byte arithmetic instead of
    using model's register table. Rejects all other instruction/control flow.
    """
    pc = sample = 0
    ah = al = None
    writes = []
    while pc < len(code):
        if code[pc:pc + 2] == b"\x26\xac":
            require(sample < len(patch), "73e patch bounds")
            al = patch[sample]
            sample += 1
            pc += 2
        elif code[pc:pc + 1] == b"\xb4":
            require(pc + 2 <= len(code), "73e MOV truncation")
            ah = code[pc + 1]
            pc += 2
        elif code[pc:pc + 2] in (b"\x02\xe7", b"\x02\xe3"):
            require(ah is not None, "73e AH uninitialized")
            ah = (ah + (operator if code[pc + 1] == 0xe7 else channel)) % 256
            pc += 2
        elif code[pc:pc + 2] == b"\x80\xc4":
            require(pc + 3 <= len(code) and ah is not None, "73e ADD bounds")
            ah = (ah + code[pc + 2]) % 256
            pc += 3
        elif code[pc] == 0xe8:
            require(pc + 3 <= len(code) and ah is not None and al is not None, "73e CALL bounds/state")
            target = (0x73e + pc + 3 + int.from_bytes(code[pc + 1:pc + 3], "little", signed=True)) % 65536
            require(target == 0x658, "73e only658 request calls")
            writes.append((ah, al))
            pc += 3
        elif code[pc] == 0xc3:
            require(pc + 1 == len(code) and sample == len(writes) == 11, "73e exact11/finalRET")
            return tuple(writes)
        else:
            raise ValueError("unsupported73e instruction at%x" % pc)
    raise ValueError("73e missingRET")


def independent_snapshot(patch, channel, slot, volume, offset, global_value, flags, aux, raw_writes):
    """Table/state arithmetic crosscheck, no calls into model implementation.

    Assumes9c7 resets14/15 to0: not a full79a modulation model.
    """
    clear_writes = tuple(zip((160 + channel, 176 + channel, 128 + slot, 131 + slot, 64 + slot, 67 + slot),
                            (0, 0, 15, 15, 63, 63)))
    v = volume + offset % 128
    if v > 127:
        v = 127
    if channel <= 3:
        adjustment = global_value >> 1 if global_value < 128 else global_value - 64
        v += adjustment
        if v > 127:
            v = 127
    extra = v >> 1
    levels = [patch[5] % 64, patch[6] % 64]
    if patch[2] % 2:
        levels[0] = min(63, levels[0] + extra)
    levels[1] = min(63, levels[1] + extra)
    caches = tuple(patch[5 + i] // 64 * 64 + levels[i] for i in range(2))
    suffix = tuple((64 + slot + 3 * i, caches[i]) for i in range(2) if caches[i] != patch[5 + i])
    f = sum(flags & (1 << bit) for bit in (0, 1, 3, 4))
    a = aux % 64
    if patch[21]:
        f += 4
        if flags & 8:
            a += 128
    return clear_writes + raw_writes + suffix, f, a, caches, tuple(levels), patch[11]


def audit(root, output):
    embedded.audit(root, output)  # includes safeoutput restriction and fresh3sourceSHA/streams/relocation.
    original = (root / "OPEN.EXE").read_bytes()
    driver = (root / "FMDRV.COM").read_bytes()
    require(embedded.sha(original) == embedded.OPEN_SHA and embedded.sha(driver) == embedded.DRIVER_SHA, "fresh2sources")
    for start, end, digest in BODIES:
        require(embedded.sha(driver[start - 256:end - 256]) == digest, "patch body%x" % start)
    for call, target in CALLS:
        at = call - 256
        require(driver[at] == 0xe8 and (call + 3 + struct.unpack_from("<h", driver, at + 1)[0]) & 65535 == target,
                "alignedpatchcall%x" % call)
    for address, value in ANCHORS:
        require(driver[address - 256:address - 256 + len(value) // 2].hex() == value, "patchanchor%x" % address)
    require(embedded.sha(driver[0x38c:0x4a0]) == "71c442a1365cfa3115c90fcf735b601e19177aec0d912f1622fa0792020289ff", "6channeltemplate")
    pairs = [tuple(driver[0x38c + i * 46 + 38:0x38c + i * 46 + 40]) for i in range(6)]
    require(pairs == [(0, 0), (1, 1), (2, 2), (3, 8), (4, 9), (5, 10)], "channel/operator fields26/27")
    report = json.loads((output / "opening-embedded-music-manifest.json").read_text())
    targets = report["observedSharedPatchTargets"]
    rawcode = driver[0x63e:0x69a]
    records = []
    checked = 0
    for target in targets:
        patch = original[0x93a0 + target:0x93a0 + target + 22]
        cases = []
        for channel, slot in pairs:
            raw_writes = consume_73e(rawcode, patch, channel, slot)
            for volume, offset, global_value in ((0, 0, 0), (32, 0, 0), (127, 0, 0),
                                                 (63, 127, 127), (0, 128, 128), (1, 255, 255)):
                for flags, aux in ((1, 0), (255, 255), (8, 128), (0, 64)):
                    result = model.install_patch(patch, channel, volume, offset, global_value, flags, aux)
                    expected = independent_snapshot(patch, channel, slot, volume, offset, global_value, flags, aux, raw_writes)
                    require((result.writes, result.flags, result.aux_flags, result.level_cache, result.base_levels,
                             result.patch_extra) == expected, "independent patch/state/write check")
                    require(result.pitch_cache == 0 and result.envelope_counters == (0, 0), "9c7/6ae reset states")
                    checked += 1
                    if volume == offset == global_value == 0 and flags == 1:
                        cases.append({"channel": channel, "operatorSlot": slot, "writes": result.writes,
                                      "finalFlags": result.flags, "finalAux": result.aux_flags,
                                      "levelCache": result.level_cache, "extra1a": result.patch_extra})
        records.append({"segmentOffset": target, "fileOffset": 0x93a0 + target, "hex22B": patch.hex(),
                        "sha256": embedded.sha(patch), "zeroVolumeFlag1Snapshots": cases})
    # Mutation negatives for local byte decoder, not relaxedsource checks.
    bad_programs = (b"\x90" + rawcode[1:], rawcode[:-1],
                    rawcode[:6] + b"\x00" + rawcode[7:],
                    rawcode[:7] + b"\x12" + rawcode[8:],  # wrong near-call target
                    rawcode[:2] + b"\xc3", rawcode + b"\x00",
                    rawcode[:3],  # incomplete MOV AH,imm
                    rawcode[:2] + rawcode[4:],  # ADD AH before initialization
                    rawcode[2:])  # no first LODS AL
    negative_count = 0
    for changed in bad_programs:
        try:
            consume_73e(changed, bytes(22), 0, 0)
        except ValueError:
            negative_count += 1
        else:
            raise ValueError("mutated73e unexpectedly accepted")
    try:
        consume_73e(rawcode, bytes(10), 0, 0)
    except ValueError:
        negative_count += 1
    else:
        raise ValueError("73e truncatedpatch accepted")
    # Valid instruction with changed register immediate should decode differently,
    # not be rejected as invalidmachinecode; crosscheck must catch the badaddress.
    changed_address = rawcode[:3] + b"\x21" + rawcode[4:]
    require(consume_73e(changed_address, bytes(22), 0, 0) !=
            model.install_patch(bytes(22), 0).writes[6:17], "changed register immediate detected")
    negative_count += 1
    # Real first-pass F4 references are linked, but unknown live flags/volume are NOT guessed.
    uses = [{"channel": c["channel"], "opcodeOffset": e["offset"], "patchOffset": e["relative_target"]}
            for c in report["channels"] for e in c["events"] if e["opcode"] == 0xf4]
    manifest = {"kind": "bounded-F4-installation-register-requests-NOT-audio", "sources": report["sources"],
                "driverBodies": [{"comStart": a, "comEnd": b, "sha256": h} for a, b, h in BODIES],
                "nearCalls": CALLS, "anchors": ANCHORS, "channelOperatorPairs": pairs,
                "patchRecords": records, "firstPassF4References": uses, "independentSnapshotCases": checked,
                "negativeDecoderCases": negative_count,
                "ioBoundary": "658:AH address->OUT388;4 status IN388;AL value->OUT389;23statusIN388. PreservesFLAGS/CLI; no wallclock claim or hardware access.",
                "scope": ["6ae reset->73e11rawrequests->9f8localflags/caches->9c7reset14/15->96a/818/79a immediatevolume.",
                          "17..19 ordered writes; no dedup of reset/rawwrites, only79a cache comparison. All6 melodic slots modeled, only4 used by installed OPEN directory.",
                          "22B is bounded installation metadata view, not full instrument/modulation semantic certification.",
                          "Zero-volume snapshots explicitly suppliedflags1/aux0/offset0/global0, NOT all actualF4 live states; references alone do not establish live state.",
                          "No callback/reentrant mutation withinhandler. Subsequent pitch/keyon/volume/modulation/loops/lifetime remain unmodeled; NOT full chip initialization or actual sound.",
                          "Independent local73e instruction consumer/table crosscheck NOT CPU emulator/full execution proof.",
                          "Existing ordinary frontend/manualnaming/silentpreview unchanged; no original execution/saves/research writes/install/commit/push."]}
    (output / "opening-music-patch-manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print("PASS conditional F4 patch installation:9bodies/26calls/3anchors/6slots;10referenced22Bviews/%dcases/%dF4references/%ddecodernegatives;NO sound/fullOPL" % (checked, len(uses), negative_count))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    audit(args.root, args.output)
