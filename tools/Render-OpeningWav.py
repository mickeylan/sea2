"""Render the authenticated conditional opening prefix to real YM3812 PCM WAV.

Offline tool only. Requires existing g++; installs nothing. The original score's
instrument/register values are unchanged. This is a CONDITIONAL short excerpt,
not a recording/validation of the original runtime entry or a complete song.
"""
import argparse
from array import array
import hashlib
import importlib.util
import json
import math
from pathlib import Path
import shutil
import struct
import subprocess
import sys
import wave

PIT_HZ = 1193182  # nominal engineering clock, not measured original wall time
OPL_HZ = 3 * PIT_HZ  # nominal YM3812 clock 3579546; 72 clocks per native sample
SAMPLE_RATE = 48000
REVISION = "81aec25ccbb98f4873a255f7551ac4dadac59b4a"
VENDOR = Path("tools/third_party/ymfm")
VENDOR_HASHES = {
    "LICENSE": "2d2e9213c170a9866c616fa85b6da993a6724e10befc61f468ed9bfb84c4691c",
    "ymfm.h": "f5ab6fed63c8669abab8403e0e93132e1dad0ae4d8e4954e7836ab9e5b228405",
    "ymfm_opl.h": "b01d13720c61cf040d10a2e68ee3e002e4467b9c795978514d58be6245dcbda5",
    "ymfm_opl.cpp": "e745673678d0de9733488427397e794d42348bb000dd45f6665d6f063963d517",
    "ymfm_fm.h": "1b27bfb7fa4963d7c54cb06fd9bf659450362d8ed496c6af7d487b068cac45c9",
    "ymfm_fm.ipp": "4fb7fe59d4494a19e9f9c7888eb644a63d86e109fdefb27a8117bf6a5f6ab4b9",
    "ymfm_adpcm.h": "5933691971493b853a9be443f6e6fd74f63869aa21225f66dd89fc20de20914d",
    "ymfm_adpcm.cpp": "74e5ded129ea7e532112e5b637d0a7bd4e127fd83331f1fac32011723051d4e0",
    "ymfm_pcm.h": "d738b45f9406da413d29334ec062f217c42811af68ffa599ae4a2dc839cc2200",
    "ymfm_pcm.cpp": "3099d770b876dcdcb8a4c15df48fcc3475f22eca5a144b66581bfa7ebbf499ab",
}
DRIVER_SHA = "eec697595070ee6aae0fdd520e27e4e5849f5123584e1c3a99171f4b845418fe"
TRACE_SHA = "f6ec72e14defcd3a34098d8280d7cf90367f5dfe92f9da6d0244a68e60864d83"


def sha(data):
    return hashlib.sha256(data).hexdigest()


def require(value, message):
    if not value:
        raise ValueError(message)


def ceil_div(a, b):
    return (a + b - 1) // b


def run(args):
    result = subprocess.run([str(x) for x in args], capture_output=True, text=True)
    if result.returncode:
        raise RuntimeError("command exit%d: %s\n%s\n%s" % (result.returncode, args, result.stdout, result.stderr))
    if result.stdout:
        print(result.stdout.strip())
    return result


def build(directory):
    for name, digest in VENDOR_HASHES.items():
        require(sha((VENDOR / name).read_bytes()) == digest, "pinned YMFM source changed: " + name)
    compiler = shutil.which("g++")
    require(compiler is not None, "existing g++ required; no installation attempted")
    directory.mkdir(parents=True, exist_ok=True)
    executable = directory / "Sea2OplRender.exe"
    run([compiler, "-std=c++14", "-O2", "-Wall", "-Wextra", "-Wno-unused-parameter",
         "-static-libgcc", "-static-libstdc++", "tools/Render-OpeningOpl.cpp",
         VENDOR / "ymfm_opl.cpp", VENDOR / "ymfm_adpcm.cpp", VENDOR / "ymfm_pcm.cpp",
         "-o", executable])
    return executable


def startup_requests(driver):
    """1267 reset + 6AE/6F0 + 2A2 BD0, collapsed at time0 (explicit condition)."""
    require(sha(driver) == DRIVER_SHA, "fixed FMDRV identity")
    require(sha(driver[0x1167:0x1194]) == "613246da08825cd9b44a5302824254ca328313b8455ca48b82c5066f1d69b493", "1267 reset body")
    require(sha(driver[0x5f0:0x63e]) == "d0606fdbf303c50a1057850cd94cee3e5f59235d32eb6ed4bf7f6d7534b00631", "6f0 percussion reset body")
    require(driver[0x1167:0x1179].hex() == "b82001e8ebf3b84008e8e5f3b800bde8dff3", "01=20/08=40/BD=0 reset source")
    require(driver[0x208:0x210].hex() == "a2e405b4bde84803", "track select BD=0 source")
    result = [(0, 1, 32), (0, 8, 64), (0, 0xbd, 0)]
    for channel, slot in enumerate((0, 1, 2, 8, 9, 10)):
        start = 0x48c - 256 + 46 * channel
        require(tuple(driver[start + 38:start + 40]) == (channel, slot), "reset channel/operator slots")
        result.extend((0, address, value) for address, value in
                      ((0xa0 + channel, 0), (0xb0 + channel, 0),
                       (0x80 + slot, 15), (0x83 + slot, 15),
                       (0x40 + slot, 63), (0x43 + slot, 63)))
    require(driver[0x4e4] == 0, "initial rhythm control source")
    result.append((0, 0xbd, 32))
    for channel in range(6, 9):
        result.extend(((0, 0xa0 + channel, 0), (0, 0xb0 + channel, 0)))
    for slot in range(16, 19):
        result.extend(((0, 0x80 + slot, 15), (0, 0x83 + slot, 15)))
    for slot in range(16, 19):
        result.extend(((0, 0x40 + slot, 63), (0, 0x43 + slot, 63)))
    result.append((0, 0xbd, 0))  # 2a2 selects the null-percussion opening record
    require(len(result) == 59, "startup request count")
    return result


def sequence(trace, initial):
    accepted = {"conditional4096IRQ-opening-register-prefix-NOT-WAV": (4096, 1522),
                "conditional4896tick-opening-firstpass-beforeFF-NOT-runtime": (20036, 14221),
                "conditional8640tick-opening-firstpass-plus-oneFF-FE-repeat-NOT-fullscene": (35354, 26552)}
    require(trace["kind"] in accepted, "wrong trace kind")
    budget, request_count = accepted[trace["kind"]]
    require(trace["scenario"]["irqBudget"] == budget, "only independently checked default entry accepted")
    events = list(initial)
    previous = 0
    for item in trace["writes"]:
        irq, register, value = item["irq"], item["register"], item["value"]
        require(type(irq) is int and previous <= irq <= budget, "ordered IRQ sequence required")
        require(type(register) is int and 0 <= register <= 255 and type(value) is int and 0 <= value <= 255,
                "register/value bytes required")
        # ceil(IRQ * 4096/PIT * OPL/72) = ceil(IRQ * 512/3).
        events.append((ceil_div(irq * 512, 3), register, value))
        previous = irq
    require(len(events) == 59 + request_count, "complete source requests required")
    # Two real chip samples past the boundary support interpolation; no padded
    # tail is included in the delivered excerpt.
    frames = ceil_div(budget * 512, 3) + 2
    return frames, events


def encode(frames, events):
    return b"SEA2OPL1" + struct.pack("<II", frames, len(events)) + b"".join(
        struct.pack("<IHBB", frame, register, value, 0) for frame, register, value in events)


def pcm_array(raw):
    require(len(raw) % 2 == 0, "PCM16 byte length")
    values = array("h")
    values.frombytes(raw)
    if sys.byteorder != "little":
        values.byteswap()
    return values


def resample(native, frames):
    """Exact rational clock mapping, linear PCM interpolation, no gain/fade/EQ.

    Instrument/envelope/feedback/waveform synthesis is entirely YM3812. This
    interpolation only converts chip PCM at OPL_HZ/72 to standard 48000Hz WAV.
    """
    result = array("h")
    denominator = SAMPLE_RATE * 72
    for i in range(frames):
        index, remainder = divmod(i * OPL_HZ, denominator)
        require(index + 1 < len(native), "native interpolation guard")
        numerator = native[index] * (denominator - remainder) + native[index + 1] * remainder
        # Symmetric integer nearest rounding, no float clock accumulation.
        value = (abs(numerator) + denominator // 2) // denominator
        result.append(-value if numerator < 0 else value)
    if sys.byteorder != "little":
        result.byteswap()
    return result.tobytes()


def inspect_wav(path, expected_frames):
    with wave.open(str(path), "rb") as reader:
        require((reader.getnchannels(), reader.getsampwidth(), reader.getframerate(), reader.getnframes(), reader.getcomptype()) ==
                (1, 2, SAMPLE_RATE, expected_frames, "NONE"), "PCM WAV format/length")
        raw = reader.readframes(expected_frames + 1)
    require(len(raw) == expected_frames * 2 and path.stat().st_size == len(raw) + 44, "WAV exact size/no padding")
    values = pcm_array(raw)
    nonzero = sum(v != 0 for v in values)
    rms = math.sqrt(sum(v * v for v in values) / len(values))
    clipped = sum(v <= -32768 or v >= 32767 for v in values)
    require(nonzero > SAMPLE_RATE and rms > 1 and len(set(values)) > 256, "refuse empty/near-empty/constant substitute audio")
    require(clipped == 0, "refuse clipped output")
    return {"sampleRate": SAMPLE_RATE, "channels": 1, "bits": 16, "frames": expected_frames,
            "seconds": expected_frames / SAMPLE_RATE, "bytes": path.stat().st_size,
            "nonzeroSamples": nonzero, "rms": rms, "minimum": min(values), "maximum": max(values),
            "clippedSamples": clipped, "pcmSha256": sha(raw), "fileSha256": sha(path.read_bytes())}


def self_test():
    require(ceil_div(512, 3) == 171 and ceil_div(1536, 3) == 512, "ceil IRQ sample boundaries")
    # Unit test PCM interpolation only, not a replacement score/instrument.
    require(pcm_array(resample(array("h", [0, 3000, -3000, 0]), 2))[0] == 0, "resampler origin")
    for value in (0, 1, 4095, 4096):
        mapped = ceil_div(value * 512, 3)
        require(mapped * 3 >= value * 512 and (mapped == 0 or (mapped - 1) * 3 < value * 512), "exact sample ceiling")
    require(encode(1024, []) == b"SEA2OPL1" + struct.pack("<II", 1024, 0), "binary contract")
    for name, digest in VENDOR_HASHES.items():
        require(sha((VENDOR / name).read_bytes()) == digest, "vendor identity " + name)
    print("PASS WAV conversion self-test: clocks/interpolation/binary contract/10 pinned BSD source files")


def firstpass_trace(root, evidence, sourceaudit, prefix):
    """Use ALL firstpass notes, cut precisely before synchronized firstFF effects."""
    import OpeningMusicStream as model
    from OpeningMusicTiming import simulate as old_timing
    source = json.loads((evidence / "opening-embedded-music-manifest.json").read_text())
    score = (root / "OPEN.EXE").read_bytes()
    require(sha(score) == sourceaudit.embedded.OPEN_SHA, "fresh original score identity")
    events = [c["events"] for c in source["channels"]]
    patches = {t: score[0x93a0 + t:0x93a0 + t + 22] for t in source["observedSharedPatchTargets"]}
    result = model.simulate_first_pass(events, patches, sourceaudit.inputs(),
              model.QueueClock(model.tempo_increment(120), 0, 0, 0, 0, 1), 0, 893, 0)
    old = old_timing(events, 1)
    expected = [(e["irq"], e["tick"], e["channel"], e["offset"], e["opcode"]) for e in old["trace"]
                if e["kind"] != "gate-close" and e["opcode"] != 255]
    require([(e["irq"], e["tick"], e["channel"], e["offset"], e["opcode"]) for e in result["consumed"]] == expected,
            "every fullfirstpass event agrees with independent timing")
    cutoff = result["cutoffIRQ"]
    require(result["stoppedBeforeFirstFF"] and result["firstFFTick"] == 4897 and cutoff == old["irqs"] == 20036,
            "stop before FF effects at proven conditional boundary")
    service_order, _, p, s = sourceaudit.independent_service_order(events, 1, cutoff - 1)
    require([(e["irq"], e["phase"]) for e in result["services"]] == service_order and p == 4896 and s == 4226,
            "independent allfullpass dualqueue IRQ order")
    require(len(result["consumed"]) == 1181 and sum(e["opcode"] == 254 for e in result["consumed"]) == 4 and
            not any(e["opcode"] == 255 for e in result["consumed"]), "all1181events/4FE/noFF")
    require(len(result["writes"]) == 14221 and [e for e in result["writes"] if e["irq"] <= 4096] == prefix["writes"],
            "allfullpass request count and delivered shortprefix unchanged")
    return {"kind": "conditional4896tick-opening-firstpass-beforeFF-NOT-runtime", "inputs": prefix["inputs"],
            "scenario": {"irqBudget": cutoff, "primaryServices": p, "secondaryServices": s, "parsedEvents": 1181,
                         "requests": 14221, "firstFFTick": 4897, "FFEffectsExecuted": False},
            "writes": result["writes"], "consumedEvents": result["consumed"]}


def render(root, evidence, output, first_pass=False, one_repeat=False):
    self_test()
    spec = importlib.util.spec_from_file_location("streamaudit", Path(__file__).with_name("Trace-OpeningMusicStream.py"))
    sourceaudit = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(sourceaudit)
    sourceaudit.audit(root, evidence)  # fixed-file static decoding; never original execution
    trace_path = evidence / "opening-music-register-prefix.json"
    require(sha(trace_path.read_bytes()) == TRACE_SHA, "fresh audited trace identity")
    trace = json.loads(trace_path.read_text())
    output.mkdir(parents=True, exist_ok=True)
    require(not (first_pass and one_repeat), "choose one bounded extent")
    basename = "opening-one-repeat" if one_repeat else "opening-firstpass" if first_pass else "opening-prefix"
    if one_repeat:
        repeat_spec = importlib.util.spec_from_file_location("repeataudit", Path(__file__).with_name("Trace-OpeningMusicRepeat.py"))
        repeataudit = importlib.util.module_from_spec(repeat_spec)
        repeat_spec.loader.exec_module(repeataudit)
        trace = repeataudit.trace(root, evidence, trace, False)
        trace_path = output / "opening-one-repeat-registers.json"
        trace_path.write_text(json.dumps(trace, separators=(",", ":")) + "\n", encoding="utf-8")
    elif first_pass:
        trace = firstpass_trace(root, evidence, sourceaudit, trace)
        trace_path = output / "opening-firstpass-registers.json"
        trace_path.write_text(json.dumps(trace, separators=(",", ":")) + "\n", encoding="utf-8")
    trace_digest = sha(trace_path.read_bytes())
    driver = (root / "FMDRV.COM").read_bytes()
    initial = startup_requests(driver)
    frames, events = sequence(trace, initial)
    output.mkdir(parents=True, exist_ok=True)
    executable = build(Path("Builds/AudioTools"))
    seq, native_path = output / (basename + ".seq"), output / (basename + ".native.pcm")
    seq.write_bytes(encode(frames, events))
    run([executable, seq, native_path])
    native_raw = native_path.read_bytes()
    require(len(native_raw) == frames * 2, "native frames")
    # Real renderer replay must reproduce every native sample exactly.
    replay = output / (basename + ".replay.pcm")
    run([executable, seq, replay])
    require(replay.read_bytes() == native_raw, "deterministic whole PCM replay")
    # Key-off negative: same score/instruments/control timing but remove EVERY
    # melody key-on and rhythm trigger. Silence must result, not a canned WAV.
    muted = [(f, r, v & ~32 if 0xb0 <= r <= 0xb8 else v & 0xe0 if r == 0xbd else v) for f, r, v in events]
    mute_seq, mute_pcm = output / (basename + ".muted.seq"), output / (basename + ".muted.pcm")
    mute_seq.write_bytes(encode(frames, muted))
    run([executable, mute_seq, mute_pcm])
    require(mute_pcm.read_bytes() == bytes(frames * 2), "all key-ons removed must produce exact silence")
    final_frames = ceil_div(trace["scenario"]["irqBudget"] * 4096 * SAMPLE_RATE, PIT_HZ)
    pcm = resample(pcm_array(native_raw), final_frames)
    wav_path = output / (basename + "-conditional-ym3812.wav")
    prefix_wav = output / "opening-prefix-conditional-ym3812.wav"
    if (first_pass or one_repeat) and prefix_wav.exists():
        with wave.open(str(prefix_wav), "rb") as prior:
            prior_pcm = prior.readframes(prior.getnframes())
        require(pcm[:len(prior_pcm)] == prior_pcm, "delivered short WAV is exact sample prefix")
    if one_repeat:
        prior_path = output / "opening-firstpass-conditional-ym3812.wav"
        if prior_path.exists():
            require(sha(prior_path.read_bytes()) == "d0ad2fcbe12a8eb2aa21fe81a5e405e5f57952cdc8399fc77ccc8358ae0d9ce6", "preserve user-listened firstpass file")
            with wave.open(str(prior_path), "rb") as prior:
                prior_pcm = prior.readframes(prior.getnframes())
            # A firstpass cut used two real samples beyond its cutoff for linear
            # interpolation. In continuous playback FF legitimately changes those
            # future samples. All native samples BEFORE the FF write must match;
            # exactly the final48k sample (179->250) straddles that chip boundary.
            # Do not patch PCM to force that obsolete future assumption to match.
            boundary = ceil_div(20036 * 512, 3)
            prior_native = (output / "opening-firstpass.native.pcm").read_bytes()
            require(native_raw[:boundary * 2] == prior_native[:boundary * 2], "every preFF native sample unchanged")
            require(pcm[:len(prior_pcm) - 2] == prior_pcm[:-2] and
                    struct.unpack("<h", prior_pcm[-2:])[0] == 179 and
                    struct.unpack("<h", pcm[len(prior_pcm) - 2:len(prior_pcm)])[0] == 250,
                    "only analytically boundary-crossing final48k firstpass sample may change")
            last = len(prior_pcm) // 2 - 1
            index, remainder = divmod(last * OPL_HZ, SAMPLE_RATE * 72)
            require(index + 1 == boundary and remainder > 0, "last sample interpolates first true FF native sample")
    with wave.open(str(wav_path), "wb") as writer:
        writer.setnchannels(1)
        writer.setsampwidth(2)
        writer.setframerate(SAMPLE_RATE)
        writer.writeframes(pcm)
    stats = inspect_wav(wav_path, final_frames)
    manifest = {"kind": "real-PCM-WAV-of-conditional-original-score-NOT-full-original-runtime-acceptance",
                "extent": "firstpass plus one original FF->FE repeat, before secondFF; NOT fullscene/natural ending" if one_repeat else "all firstpass notes before firstFF" if first_pass else "4096IRQ shortprefix",
                "wav": stats, "traceFileSha256": trace_digest, "sourceIdentities": trace["scenario"],
                "entryConditions": trace["inputs"], "synthesizer": {"name": "YMFM ym3812", "revision": REVISION,
                "license": "BSD-3-Clause; tools/third_party/ymfm/LICENSE", "sourceSha256": VENDOR_HASHES},
                "startup": {"driverSha256": DRIVER_SHA, "requests": initial, "count": len(initial),
                "condition": "1267 six-channel/percussion reset plus2a2 BD0 collapsed atsample0; originalelapsedpre-roll/controlhistory notcaptured"},
                "conversion": {"pitHzNominal": PIT_HZ, "oplClockHzNominal": OPL_HZ, "nativeSamples": frames,
                "clockDivider": 72, "eventSampleMapping": "ceil(irq*512/3), preserve all sameIRQ writes in source order; zero CPU/I/O cost",
                "resampling": "exact rational position linear PCM interpolation to48000Hz; no normalization/gain/EQ/fade/blanktail"},
                "verification": {"nativeReplayIdentical": True, "allKeyOnsRemovedIsExactSilence": True,
                "sequenceSha256": sha(seq.read_bytes()), "nativePcmSha256": sha(native_raw),
                "rendererCppSha256": sha(Path("tools/Render-OpeningOpl.cpp").read_bytes()),
                "rendererExeSha256": sha(executable.read_bytes())},
                "limits": ["Actual playable WAV generated. One-repeat mode executes actual FF->FE from retained driver/queue/modulation state through ONE continuously running YM3812. It is not a PCM copy or fresh chip reset at the join.",
                "No complete opening-scene lifetime claim: OPEN later disables repeat and requests fade40; scene-driven elapsed IRQ/control timing not yet authenticated. One-repeat mode cuts before secondFF, not a natural ending.",
                "Firstpass mode stops before firstFF; prefix remains short. All modes are conditional synthesis, not original runtime recordings or measured wallclock.",
                "YMFM upstream notes YM3812 mixing details need verification; no hardware-identical or analog fidelity acceptance claim.",
                "Explicit register entry conditions remain: BIOS count1/zero pending phases/globaltick0/seed893/offsets0/extra slots null; not proven actual OPEN entry.",
                "Accurate-chip emulator rather than substitute MIDI instruments; analog output hardware/filter, sameIRQ real I/O spacing, original entry history not authenticated.",
                "No original executable/BIOS/save execution/read, original/research changes, dependency installation, Player integration, commit or push."]}
    (output / (basename + "-wav-manifest.json")).write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print("PASS REAL WAV %s: %.6fs/%dframes/%dnonzero/RMS%.2f/peak%d/no clipped samples; deterministic replay and exact-silence negative" %
          (wav_path, stats["seconds"], stats["frames"], stats["nonzeroSamples"], stats["rms"], max(abs(stats["minimum"]), abs(stats["maximum"]))))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    extent = parser.add_mutually_exclusive_group()
    extent.add_argument("--first-pass", action="store_true", help="all original firstpass notes; cut before firstFF effects, not an invented ending")
    extent.add_argument("--one-repeat", action="store_true", help="firstpass + one actual FF->FE traversal; not a complete scene lifetime or natural ending")
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--evidence", type=Path, default=Path("Builds/OriginalUiEvidence"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OpeningAudio"))
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        render(args.root, args.evidence, args.output, args.first_pass, args.one_repeat)
