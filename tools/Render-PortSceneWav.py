"""Evidence-only bounded first-pass renderer for three authenticated D2 scene tracks.

Reads only D2.MML and FMDRV.COM from the original root.  The explicit diagnostic
entry state is conditional (zero phases/global volume, seed 893, BIOS 1), not a
runtime capture.  Outputs evidence under Builds/SceneMusicAudio; no player or
runtime integration is performed.
"""
import argparse
from array import array
import hashlib
import importlib.util
import json
import math
from pathlib import Path
import struct
import subprocess
import sys
import wave

TOOLS = Path(__file__).resolve().parent
if str(TOOLS) not in sys.path:
    sys.path.insert(0, str(TOOLS))
import OpeningMusicStream as stream

PIT_HZ = 1193182
SAMPLE_RATE = 48000
D2_SHA = "dbf29098e4b5c0e3130a8ce367465b20e8d370247b565e4c0752148078403dae"
DRIVER_SHA = "eec697595070ee6aae0fdd520e27e4e5849f5123584e1c3a99171f4b845418fe"
TRACKS = {18: ("title", 1448), 11: ("john-city", 4623), 20: ("facility-slot1", 6144), 16: ("facility-slot5", 5088)}
ALLOWED_CONTROLS = {0xf0, 0xf2, 0xf4, 0xf8, 0xfe, 0xff}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def ceil_div(a, b):
    return (a + b - 1) // b


def load_module(name, filename):
    spec = importlib.util.spec_from_file_location(name, TOOLS / filename)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def run(command):
    result = subprocess.run([str(x) for x in command], capture_output=True, text=True)
    if result.returncode:
        raise RuntimeError("command exit%d: %s\n%s\n%s" % (result.returncode, command, result.stdout, result.stderr))
    return result


def authenticate(structure_path, d2, driver):
    require(sha(d2) == D2_SHA, "fixed D2.MML identity")
    require(sha(driver) == DRIVER_SHA, "fixed FMDRV.COM identity")
    audit = json.loads(structure_path.read_text(encoding="utf-8"))
    require(audit.get("kind") == "STRUCTURE-ONLY-first-pass-NOT-audio" and audit.get("source_sha256") == D2_SHA,
            "fresh fixed structure audit required")
    trace = load_module("portscene_trace", "Trace-OpeningMusicStream.py")
    trace.validate(driver)  # static driver-body validation only; never executes COM
    require(driver[0xa6e:0xa92].hex() == '8b350bf67413fe4d09740f807d0a007408fe4d0a7503e80bfbc3e807008935806504fec3', 'B6E null current-pointer returns before both countdowns')
    require(sha(driver[0xa12:0xa44]) == 'dae25d1ed4045919a3e68468cf9e038486725845c77e8eed56c3a04df5acbd7c', 'FF body/keyoff/repeat guards/reset fields')
    require(sha(driver[0xa6e:0xad2]) == '47168eac62c04663c494b804e363a30c980f9d04e679922ad6d5472649ace86c', 'parser body')
    wav = load_module("portscene_wav", "Render-OpeningWav.py")
    startup = wav.startup_requests(driver)
    return audit, trace, wav, startup


def prepare_track(audit, d2, resource, expected_ticks):
    matches = [t for t in audit["tracks"] if t["driver_resource_id"] == resource]
    require(len(matches) == 1, "unique audited resource %d" % resource)
    track = matches[0]
    require(len(track['channels']) == 4, 'four directory slots required')
    import OpeningMusicStructure as structure
    entry = (resource - 1) * 10
    offsets = [at + value for at in range(0, 220, 10)
               for value in struct.unpack_from('<5H', d2, at) if value]
    events, durations = [], []
    for index, channel in enumerate(track["channels"]):
        relative = struct.unpack_from('<H', d2, entry + index * 2)[0]
        require(channel['channel'] == index, 'channel order')
        if relative == 0:
            require(channel == {'channel': index, 'absent': True}, 'authenticated null directory slot only')
            events.append(None); durations.append(0)
            continue
        require(not channel.get('absent'), 'non-null directory cannot be suppressed')
        start = entry + relative
        upper = min((at for at in offsets if at > start), default=len(d2))
        fresh = structure.walk(d2, start, upper)
        require(channel['start'] == start and channel['engineering_upper'] == upper
                and channel['end'] == fresh.end_offset
                and channel['events'] == fresh.events
                and channel['event_sha256'] == fresh.event_sha256
                and channel['repeat_pointer'] == fresh.repeat_pointer,
                'fresh D2 directory/entire decoded event stream/restart authentication')
        es = fresh.events
        require(channel["channel"] == index and es and es[-1]["opcode"] == 0xff,
                "resource %d channel ordering/terminal FF" % resource)
        require(all(e["opcode"] in ALLOWED_CONTROLS for e in es if e["kind"] == "control"),
                "unsupported opcode in resource %d" % resource)
        require(all(e["kind"] in ("control", "note-token") for e in es), "unsupported event kind")
        duration = sum((e["duration"] or 256) for e in es if e["kind"] == "note-token")
        durations.append(duration)
        events.append(es)
    require(any(events) and all(d == expected_ticks for d, es in zip(durations, events) if es is not None),
            "resource %d synchronized parsed duration boundary: %r" % (resource, durations))
    patches = {}
    for item in track["patch_metadata"]:
        offset, raw = item["offset"], bytes.fromhex(item["raw22"])
        require(len(raw) == 22 and sha(raw) == item["sha256"] and d2[offset:offset + 22] == raw,
                "unauthenticated patch %d for resource %d" % (offset, resource))
        patches[offset] = raw
    targets = {e["relative_target"] for es in events if es is not None for e in es if "relative_target" in e}
    require(targets == set(patches), "unresolved or surplus patch metadata for resource %d" % resource)
    return events, patches, durations


def simulate_first_pass(events, patches, trace, ticks):
    # Adapter around the existing generic stop_tick support.  Its firstFFTick
    # return field is opening-specific (4897), so derive and validate ours from
    # cutoffTick rather than accepting that metadata.
    result = stream._simulate(events, patches, trace.inputs(),
        stream.QueueClock(stream.tempo_increment(120), 0, 0, 0, 0, 1),
        0, 893, 0, 200000, True, None, ticks)
    require(result["stoppedBeforeFirstFF"] and result["cutoffTick"] == ticks + 1,
            "generic synchronized first-FF boundary")
    at_ff = [c.remaining == 1 and c.cursor < len(es) and es[c.cursor]["opcode"] == 0xff
             for c, es in zip(result["channels"][:4], events) if es is not None]
    require(all(at_ff), 'all active channels must stop before synchronized FF')
    for index, es in enumerate(events):
        if es is None:
            require(result['channels'][index].remaining == 1 and result['channels'][index].gate == 0
                    and result['channels'][index].cursor == 0
                    and not any(w['channel'] == index for w in result['writes']), 'absent channel no parse/countdown/register writes')
    return result


def simulate_one_repeat(events, patches, trace, ticks):
    targets, lengths = [], []
    for es in events:
        if es is None:
            targets.append(None)
            continue
        pointer = es[-1]['repeat_pointer']
        matches = [i for i, e in enumerate(es) if e['offset'] == pointer]
        require(len(matches) == 1, 'restart pointer resolves exactly once')
        target = matches[0]
        markers = [e for e in es if e['opcode'] == 0xfe]
        require(len(markers) <= 1, 'only authenticated single FE or stream-start repeat')
        require(pointer == (markers[0]['next_offset'] if markers else es[0]['offset']), 'source FE/start pointer')
        notes = [e for e in es[target:] if e['kind'] == 'note-token']
        require(notes and notes[0]['opcode'] <= 0x5f, 'explicit first repeated note after FF duration reset')
        targets.append(target)
        lengths.append(sum((e['duration'] or 256) for e in notes))
    require(len(set(lengths)) == 1, 'synchronized repeat duration')
    boundary = ticks + lengths[0]
    first = simulate_first_pass(events, patches, trace, ticks)
    result = stream._simulate(events, patches, trace.inputs(),
        stream.QueueClock(stream.tempo_increment(120), 0, 0, 0, 0, 1),
        0, 893, 0, 200000, True, tuple(targets), boundary)
    require(result['stoppedBeforeSecondFF'] and result['cutoffTick'] == boundary + 1, 'second FF boundary')
    require(result['writes'][:len(first['writes'])] == first['writes'], 'entire firstpass register prefix unchanged')
    endings = [e for e in result['consumed'] if e['opcode'] == 0xff]
    require(len(endings) == sum(es is not None for es in events) and all(e['tick'] == ticks + 1 for e in endings), 'exactly four first FF effects, no second FF')
    result['repeatLength'] = lengths[0]
    return result


def write_wav(path, pcm):
    with wave.open(str(path), "wb") as writer:
        writer.setnchannels(1); writer.setsampwidth(2); writer.setframerate(SAMPLE_RATE)
        writer.writeframes(pcm)


def render_one(output, executable, wavmod, startup, trace, audit, d2, resource, label, ticks, repeat_once=False):
    events, patches, durations = prepare_track(audit, d2, resource, ticks)
    result = simulate_one_repeat(events, patches, trace, ticks) if repeat_once else simulate_first_pass(events, patches, trace, ticks)
    extent = 'one-repeat' if repeat_once else 'firstpass'
    irq = result["cutoffIRQ"]
    native_frames = ceil_div(irq * 512, 3) + 2
    requests = list(startup) + [(ceil_div(x["irq"] * 512, 3), x["register"], x["value"]) for x in result["writes"]]
    base = output / ("scene-%02d-%s-%s" % (resource, label, extent))
    seq, native, replay, muted = (base.with_suffix(x) for x in (".seq", ".native.pcm", ".replay.pcm", ".muted.pcm"))
    seq.write_bytes(wavmod.encode(native_frames, requests))
    run([executable, seq, native]); run([executable, seq, replay])
    raw = native.read_bytes()
    require(len(raw) == native_frames * 2 and replay.read_bytes() == raw, "deterministic native replay/sample count")
    muted_events = [(f, r, v & ~32 if 0xb0 <= r <= 0xb8 else v & 0xe0 if r == 0xbd else v) for f, r, v in requests]
    muted_seq = base.with_suffix(".muted.seq")
    muted_seq.write_bytes(wavmod.encode(native_frames, muted_events)); run([executable, muted_seq, muted])
    require(muted.read_bytes() == bytes(native_frames * 2), "key-off negative control must be exact zero")
    final_frames = ceil_div(irq * 4096 * SAMPLE_RATE, PIT_HZ)
    pcm = wavmod.resample(wavmod.pcm_array(raw), final_frames)
    require(len(pcm) == final_frames * 2 and any(pcm), "nonzero exact-sized resampled PCM")
    wav_path = base.with_suffix(".wav"); write_wav(wav_path, pcm)
    with wave.open(str(wav_path), "rb") as reader:
        require((reader.getnchannels(), reader.getsampwidth(), reader.getframerate(), reader.getnframes()) ==
                (1, 2, SAMPLE_RATE, final_frames), "correct WAV sample count/format")
    values = array("h"); values.frombytes(pcm)
    if sys.byteorder != "little": values.byteswap()
    require(any(values) and math.sqrt(sum(v*v for v in values) / len(values)) > 1, "nonzero audible evidence")
    manifest = {
      "kind": "conditional-D2-scene-%s-evidence-NOT-runtime-capture-NOT-complete-BGM" % extent,
      "resource": resource, "label": label, "parsedSynchronizedTicks": durations,
      "boundary": {"cutoffTick": result['cutoffTick'], "firstFFTick": ticks + 1, "cutoffIRQ": irq,
                   "FFEffectsExecuted": repeat_once, "repeatLength": result.get('repeatLength'),
                   "continuousStateAndChip": True, "firstpassRegisterPrefixExact": repeat_once},
      "entryCondition": "diagnostic only: zero phases/global volume, seed893, BIOS1; not runtime capture",
      "wav": {"path": wav_path.as_posix(), "sampleRate": SAMPLE_RATE, "frames": final_frames,
              "seconds": final_frames / SAMPLE_RATE, "pcmSha256": sha(pcm), "fileSha256": sha(wav_path.read_bytes())},
      "verification": {"nativeFrames": native_frames, "requestCount": len(requests), "nativeReplayIdentical": True,
                       "allKeyOnsRemovedExactZero": True, "sequenceSha256": sha(seq.read_bytes()),
                       "nativePcmSha256": sha(raw), "rendererExeSha256": sha(executable.read_bytes())},
      "sources": {"d2Sha256": D2_SHA, "driverSha256": DRIVER_SHA},
      "limits": ["Bounded %s ending before synchronized FF; no infinite loop, fade, player, or complete BGM claim." % extent,
                 "Nominal PIT/YM3812 clocks and source register order retained; no normalization, PCM fade, copy repeat, or substitute synth."]}
    manifest_path = base.with_suffix(".manifest.json")
    manifest_path.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print("PASS resource%d %s: %dticks %dframes sha256=%s" % (resource, label, ticks, final_frames, manifest["wav"]["fileSha256"]))


def negative_tests(audit, d2):
    import copy
    bad = copy.deepcopy(audit)
    t = next(t for t in bad["tracks"] if t["driver_resource_id"] == 18)
    t["channels"][0]["events"][0]["opcode"] = 0xf7
    try: prepare_track(bad, d2, 18, 1448)
    except ValueError: pass
    else: raise AssertionError("unsupported opcode accepted")
    bad = copy.deepcopy(audit)
    t = next(t for t in bad["tracks"] if t["driver_resource_id"] == 18)
    t["patch_metadata"][0]["raw22"] = "00" * 22
    try: prepare_track(bad, d2, 18, 1448)
    except ValueError: pass
    else: raise AssertionError("changed patch accepted")
    for field in ('operands', 'duration', 'repeat_pointer', 'start'):
        bad = copy.deepcopy(audit)
        channel = next(t for t in bad['tracks'] if t['driver_resource_id'] == 18)['channels'][0]
        if field == 'start': channel['start'] += 1
        elif field == 'repeat_pointer': channel['events'][-1][field] += 1
        elif field == 'duration': next(e for e in channel['events'] if e['kind'] == 'note-token')[field] += 1
        else: channel['events'][0][field] = '00'
        try: prepare_track(bad, d2, 18, 1448)
        except ValueError: pass
        else: raise AssertionError('changed audited %s accepted' % field)
    print('PASS fresh-source authentication rejects six modified audit cases: opcode/patch/operand/duration/restart/directory')


def main(root, structure_path, output, repeat_once=False):
    d2 = (root / "D2.MML").read_bytes(); driver = (root / "FMDRV.COM").read_bytes()
    audit, trace, wavmod, startup = authenticate(structure_path, d2, driver)
    negative_tests(audit, d2)
    output.mkdir(parents=True, exist_ok=True)
    executable = Path("Builds/AudioTools/Sea2OplRender.exe")
    if not executable.exists(): executable = wavmod.build(Path("Builds/AudioTools"))
    require(executable.is_file(), "native renderer unavailable")
    for resource, (label, ticks) in TRACKS.items():
        render_one(output, executable, wavmod, startup, trace, audit, d2, resource, label, ticks, repeat_once)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--structure", type=Path, default=Path("Builds/SceneMusicStatic/structure-audit.json"))
    parser.add_argument("--output", type=Path, default=Path("Builds/SceneMusicAudio"))
    parser.add_argument('--repeat-once', action='store_true', help='one actual FF traversal in a continuous register/chip timeline; not PCM looping')
    args = parser.parse_args(); main(args.root, args.structure, args.output, args.repeat_once)
