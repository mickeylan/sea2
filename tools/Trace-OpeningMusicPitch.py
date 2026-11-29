"""Authenticate bounded melodic pitch/key requests toward offline WAV rendering.

NO WAV/audio generated. Fixed OPEN/FMDRV/D2 comparison reads only; Builds JSON
only. No execution of originals/BIOS, saves, research writes, dependencies.
"""
import argparse
import importlib.util
import json
from pathlib import Path
import struct

import OpeningMusicPitch as model

_spec = importlib.util.spec_from_file_location("embedded", Path(__file__).with_name("Trace-OpeningEmbeddedMusic.py"))
embedded = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(embedded)
require = embedded.require

BODIES = (
    (0x670, 0x692, "39c34585ba19ddfe3797d55023c4b3d1c1c8b39e68962ef85afd3964cfc90093"),
    (0x692, 0x6ae, "146a0785daa2574557ee88df0cd79b7e18c483375f07aba82a908d36c1652969"),
    (0x7ca, 0x7fb, "ac9bcf38cc84150d40a5540283dc455d46bfd16988e04d268026f16f23d2061c"),
    (0xbd2, 0xbe5, "beb478eb45769f47ef9b21f1a539464511535bc10f07d4e17182f3165fe36a3e"),
    (0xbe5, 0xc17, "8b7d7d75ace7e7fc30128f994c8fdc84b3e204a15bd33f7df88d7921d25dde96"),
    (0xc17, 0xc60, "20eeda47ac3df7dedfbf1e8e1867d25962e1bf97a216eb23e7f7636c810d9676"),
    (0xc60, 0xc79, "7f498b2d96dc348f27bd4f8042d5e9772b1be928c24d20ae5678b85319d886ce"),
)
CALLS = ((0xbe0, 0x692), (0xc2a, 0x692), (0xc43, 0x7ca), (0xc4f, 0x670),
         (0x685, 0x658), (0x6a1, 0x658), (0x7e5, 0x658), (0x7f5, 0x658))
ANCHORS = (
    (0xbe5, "2ae4938a451a9803d88a452d9803c38bd8b10cf6f99384e4750d80fb077613b3078ac70454eb0b2adb84ff740380c70c8ac7"),
    (0xc60, "8a45078845098a650888650a806504dd3ae07604804d0420c3"),
    (0x7ca, "50539380e7df8b452a80e4df3bc3741e8a652680c4a08ac388452ae870fe80c4108a452b24200ac788452be860fe5b58c3"),
)
FNUM_SHA = "2c887d73cfdf709d9baa9a58e950fffb3b3d2898a822815843721da19891c5be"


def check_driver(driver):
    for a, b, h in BODIES:
        require(embedded.sha(driver[a - 256:b - 256]) == h, "pitchbody%x" % a)
    for a, target in CALLS:
        require(driver[a - 256] == 0xe8 and (a + 3 + struct.unpack_from("<h", driver, a - 255)[0]) & 65535 == target,
                "pitchcall%x" % a)
    for a, value in ANCHORS:
        require(driver[a - 256:a - 256 + len(value) // 2].hex() == value, "pitchanchor%x" % a)
    require(embedded.sha(driver[0x520:0x538]) == FNUM_SHA, "frequencytable12words")
    require(tuple(struct.unpack_from("<12H", driver, 0x520)) == model.FNUMS, "exactsource12fnum modelvalues")


def independent_map(raw, a, b, table):
    """Repeated subtraction/addition, no signedIDIV helper or model constants."""
    total = raw + (a - 256 if a & 128 else a) + (b - 256 if b & 128 else b)
    octave = 0
    step = total
    while step < 0:
        step += 12
        octave -= 1
    while step >= 12:
        step -= 12
        octave += 1
    clamped = max(0, min(7, octave))
    return step + 12 * clamped, table[step] + 1024 * clamped


def audit(root, output):
    embedded.audit(root, output)
    opening = (root / "OPEN.EXE").read_bytes()
    driver = (root / "FMDRV.COM").read_bytes()
    require(embedded.sha(opening) == embedded.OPEN_SHA and embedded.sha(driver) == embedded.DRIVER_SHA, "fresh2sourceSHA")
    check_driver(driver)
    table = struct.unpack_from("<12H", driver, 0x520)
    # Every attainable signedtotal[-256,349], represented by exact legal inputs.
    for total in range(-256, 350):
        if total < -128:
            raw, a, b = 0, 128, total + 128
        elif total < 0:
            raw, a, b = 0, total, 0
        elif total <= 127:
            raw, a, b = 0, total, 0
        else:
            raw = min(95, total - 127)
            a, b = 127, total - raw - 127
        a, b = a % 256, b % 256
        require(model.map_pitch(raw, a, b) == independent_map(raw, a, b, table), "all606pitchtotals")
    # Controlled body/table mutations must fail authentication, not be interpreted.
    for address in [a for a, _, _ in BODIES] + [0x620]:
        altered = bytearray(driver)
        altered[address - 256] ^= 1
        try:
            check_driver(altered)
        except ValueError:
            pass
        else:
            raise ValueError("badpitchsource accepted%x" % address)
    embedded_report = json.loads((output / "opening-embedded-music-manifest.json").read_text())
    notes = []
    for c in embedded_report["channels"]:
        patch = None
        transpose = 0
        for e in c["events"]:
            if e["opcode"] == 0xf4:
                patch = e["relative_target"]
                transpose = opening[0x93a0 + patch + 11]
            elif e["kind"] == "note-token":
                identity = word = None
                if e["gate"] != 0:
                    require(patch is not None, "gatedactualnotehasF4patch")
                    identity, word = model.map_pitch(e["raw_pitch"], transpose, 0)
                    require((identity, word) == independent_map(e["raw_pitch"], transpose, 0, table), "actualnoteconditionalmap")
                notes.append({"channel": c["channel"], "opcodeOffset": e["offset"], "rawPitch": e["raw_pitch"],
                              "patchOffset": patch, "patchTransposeByte": transpose if patch is not None else None, "assumedChannelTranspose": 0,
                              "gateZero": e["gate"] == 0, "pitchIdentity": identity, "unkeyedWord": word,
                              "limit": "Pure mapping only; gate0 skipsit in actualbd2. Not live A0/B0 trace or latermodulation."})
    require(len(notes) == 858, "all858actualnotetokensaccounted")
    gate_zero_count = sum(n["gateZero"] for n in notes)
    before_patch_count = sum(n["patchOffset"] is None for n in notes)
    require((gate_zero_count, len(notes) - gate_zero_count, before_patch_count) == (142, 716, 16),
            "exact142gate0/716gated/16preF4sourcepartition")
    require(all(n["gateZero"] for n in notes if n["patchOffset"] is None), "allpreF4notesgate0bypassmapping")
    # Deterministic explicit snapshots, NOT reconstructed execution of all notes.
    cases = []
    for channel in range(6):
        for flags in (0, 2, 32, 34, 128, 160, 194, 255):
            for raw, dur, gate, old_identity, cache in ((0, 48, 45, 255, 0), (2, 0, 1, 2, 0x2181),
                                                       (95, 48, 0, 95, 0x3a87), (49, 48, 49, 1, 0x2157)):
                state = model.NoteState(channel, flags, 255, old_identity, cache, 0x1234, 0)
                result = model.apply_note(raw, dur, gate, state)
                require(result.duration_remaining == dur and result.gate_remaining == gate, "bytecountersinstalled")
                require(bool(result.state.flags & 32) == (gate > dur), "c60nextlegatocondition")
                require(result.state.flags & 2 == 0, "c60clearsflagbit1")
                require(all(address in (0xa0 + channel, 0xb0 + channel) and 0 <= value <= 255
                            for address, value in result.writes), "onlyboundedA0B0requestbytes")
                if gate == 0:
                    require(result.writes == (((0xb0 + channel, (cache >> 8) & 0xdf),) if flags & 128 else ()), "gate0keyoffexact")
                if flags & 32 and gate and old_identity == model.map_pitch(raw)[0]:
                    require(result.writes == () and result.state.base_pitch == 0x1234, "heldsameidentityskip")
                cases.append({"input": {"channel": channel, "flags": flags, "aux": 255,
                                       "raw": raw, "duration": dur, "gate": gate, "identity": old_identity,
                                       "cache": cache, "base": 0x1234, "channelOffset": 0},
                              "writes": result.writes, "state": vars(result.state)})
    report = {"kind": "melodic-pitch-key-handler-snapshot-NOT-WAV", "sources": embedded_report["sources"],
              "driverBodies": [{"comStart": a, "comEnd": b, "sha256": h} for a, b, h in BODIES],
              "nearCalls": CALLS, "anchors": ANCHORS, "fnumSourceMemory": 0x620,
              "fnum12Words": table, "fnumSha256": FNUM_SHA, "independentAttainableTotals": 606,
              "sourceMutationNegatives": 8, "conditionalActualNoteMappings": notes, "explicitSnapshotCases": cases,
              "gateZeroTokenCount": gate_zero_count, "gatedTokenCount": len(notes) - gate_zero_count,
              "beforeFirstPatchTokenCount": before_patch_count,
              "offlineAudioDecision": "User selected WAV: future authenticregisterstream -> OPL PCM render -> WAV -> Tuanjie playback. No MP3required/no replacementmusic.",
              "limits": ["This tool generates JSON, not audio/WAV; no assertionaboutallpossibleexistingfiles/systemtools.",
                         "858tokens accounted; gate0 has nullpitchmapping, including preF4tokens. Other mappings assume channeltranspose0/latestF4patch11; NOT runtime2dwriters/callbacks/modulation/per-tickregistertrace closure.",
                         "192snapshots use explicitly suppliedflags/aux/cache/base/offset, not actualwholemusicexecution.",
                         "All606total arithmetic crosscheck plus fixedsourcebytes authenticate boundedinterpretation; NOT CPU emulator/originalruntime proof.",
                         "Gate0 means bd2keyoff path, rawpitch0doesNOTmeanrest. Negativepitcheswrapsemitone withinclampedoctave0, not clampalltoC. No MIDI assignment.",
                         "ActualF8 enables modulation flags; nonzero patch21 usedbyopening, so mustrestore latermodulationbefore claimingfaithfulsound.",
                         "No originalexecution/saves/researchwrites/install/commit/push. Existing runtime/menu/manualnames/silentpreview unchanged."]}
    require(len(cases) == 192, "192explicitnotecases")
    (output / "opening-music-pitch-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS conditional pitch/key audit:7bodies/8calls/3anchors/12sourceFNUM;606totals/858tokens(%dgate0,%dpreF4)/192explicitcases/8mutations;WAVchosen NOTgenerated" % (gate_zero_count, before_patch_count))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    audit(args.root, args.output)
