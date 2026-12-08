"""Conditional bounded original-opening score -> timed OPL register requests.

NOT OPL/PCM/WAV or original execution. Caller supplies authenticated parsed first-
pass events, resolved patches, six channel snapshots and explicit IRQ entry state.
Enabled, nonbusy at service, zero CPU/I/Ocost, no reentry/control/callback writes,
no fade; four melodicstreams, null percussion. F7/end callbacks rejected.
An explicit one-repeat API supports observed FF->FE, without reset/PCM copying.
"""
from dataclasses import dataclass, replace
from OpeningMusicPatch import byte, effective_volume, install_patch
from OpeningMusicPitch import NoteState, apply_note
from OpeningMusicSecondary import SecondaryChannel, secondary_step, enable_f8
from OpeningMusicTiming import tempo_increment, countdown_step
from OpeningMusicWave import word


@dataclass(frozen=True)
class StreamChannel:
    secondary: SecondaryChannel
    volume: int
    offset: int
    transpose: int
    identity: int
    remaining: int
    gate: int
    cursor: int

    def validate(self):
        self.secondary.validate()
        for x in (self.volume, self.offset, self.transpose, self.identity, self.remaining, self.gate):
            byte(x)
        if self.volume > 127 or type(self.cursor) is not int or self.cursor < 0:
            raise ValueError("7bitvolume/nonnegativeeventcursor required")
        if any(x > 127 for x in self.secondary.counters):
            raise ValueError("currentmodel requiresreachable7bitenvelopecounters")


def apply_volume(state, operand, channel, global_volume):
    """F0/963->96a: store7bitvolume, keep14/15 envelope counters (NOT9c7reset)."""
    state.validate()
    byte(operand)
    s = state.secondary
    effective = effective_volume(operand & 127, state.offset, global_volume, channel) // 2
    levels, caches, writes = list(s.base_levels), list(s.level_cache), []
    if s.patch is not None:
        for i in range(2):
            base = min(63, (s.patch[5 + i] & 63) + (effective if (s.patch[2] | 2) & (1 << i) else 0))
            levels[i] = base
            inverse = 63 - base
            level = 63 - max(0, inverse - inverse * s.counters[i] // 127)
            level |= caches[i] & 192
            if level != caches[i]:
                writes.append((0x40 + (0, 1, 2, 8, 9, 10)[channel] + 3 * i, level))
                caches[i] = level
    return replace(state, volume=operand & 127,
                   secondary=replace(s, base_levels=tuple(levels), level_cache=tuple(caches))), tuple(writes)


def key_off(state, channel):
    s = state.secondary
    cache = s.pitch_cache & 0xdfff
    return replace(state, secondary=replace(s, flags=s.flags & 0x5f, aux=s.aux & 0xbf, pitch_cache=cache)), ((0xb0 + channel, cache >> 8),)


def primary_step(channels, events, patches, global_volume, repeat_targets=None):
    """C79 four melodicchannels; caller guaranteesactive5d7 andnullpercussion.

    FF->FE is enabled only with explicit validated repeat targets. Disabled-end,
    callback and global-lifetime control remain unsupported. Existing default
    still rejects FF. Returns channels, requests, events and tempo operands.
    """
    channels, events = tuple(channels), tuple(events)
    if len(channels) != 6 or len(events) != 4:
        raise ValueError("six snapshots/four authenticatedeventstreams required")
    byte(global_volume)
    updated, writes, consumed, tempos = list(channels), [], [], []
    for index in range(4):
        state = channels[index]
        state.validate()
        # B6E loads the current stream pointer and returns at B87 when null,
        # before decrementing either countdown. None denotes an authenticated
        # absent directory stream, not a synthetic rest/note or disabled slot.
        if events[index] is None:
            continue
        remaining, gate, action = countdown_step(state.remaining, state.gate)
        state = replace(state, remaining=remaining, gate=gate)
        local = ()
        if action == "gate-close":
            state, local = key_off(state, index)
        elif action == "parse":
            for _ in range(4096):  # explicitboundedcontrolchain, notunboundedparse
                if state.cursor >= len(events[index]):
                    raise ValueError("missingnote/unsupportedFFboundary")
                event = events[index][state.cursor]
                consumed.append((index, event["offset"], event["opcode"]))
                state = replace(state, cursor=state.cursor + 1)
                s = state.secondary
                if event["kind"] == "note-token":
                    transpose = s.patch[11] if s.patch is not None else 0
                    if event["gate"] and s.patch is None:
                        raise ValueError("gatednote requiresauthenticatedpatch, no guessedinitialinstrument")
                    n = apply_note(event["raw_pitch"], event["duration"], event["gate"],
                                   NoteState(index, s.flags, s.aux, state.identity, s.pitch_cache,
                                             s.base_pitch, state.offset), transpose, state.transpose)
                    state = replace(state, identity=n.state.pitch_identity, remaining=n.duration_remaining,
                                    gate=n.gate_remaining, secondary=replace(s, flags=n.state.flags & 254,
                                    aux=n.state.aux_flags, pitch_cache=n.state.opl_cache, base_pitch=n.state.base_pitch))
                    local += n.writes
                    break
                op = event["opcode"]
                if op == 0xf0:
                    state, volume_writes = apply_volume(state, int(event["operands"], 16), index, global_volume)
                    local += volume_writes
                elif op == 0xf2:
                    tempos.append(int(event["operands"], 16))
                elif op == 0xf4:
                    target = event["relative_target"]
                    if target not in patches:
                        raise ValueError("missingresolvedF4target")
                    patch = patches[target]
                    installed = install_patch(patch, index, state.volume, state.offset, global_volume, s.flags, s.aux)
                    state = replace(state, secondary=replace(s, patch=bytes(patch), flags=installed.flags,
                                    aux=installed.aux_flags, pitch_cache=installed.pitch_cache,
                                    base_levels=installed.base_levels, level_cache=installed.level_cache,
                                    counters=installed.envelope_counters))
                    local += installed.writes
                elif op == 0xf8:
                    state = replace(state, secondary=enable_f8(s))
                elif op == 0xfe:
                    pass  # b0e stores SI; validated targets resolve this exact marker.
                elif op == 0xff and repeat_targets is not None:
                    if s.flags & 1:
                        raise ValueError("FF initialflag end/callback not a repeat")
                    state, off = key_off(state, index)  # b12 calls692 unconditionally
                    local += off
                    # b12 resets07/08 to30/2d,09=1,0a/0b/0c=0, but NOT
                    # patch/volume/identity/modulation/seed/globaltick/OPL state.
                    # Validated postFE first note is explicit and overwrites07/08
                    # before any compact token; no Dn/FD counted loops present.
                    state = replace(state, remaining=1, gate=0, cursor=repeat_targets[index])
                else:
                    raise ValueError("unsupportedprimaryopcode%02x; FF/controlclosure required" % op)
            else:
                raise ValueError("primarycontrolchainbudget")
        updated[index] = state
        writes.extend((index, address, value) for address, value in local)
    return tuple(updated), tuple(writes), tuple(consumed), tuple(tempos)


@dataclass(frozen=True)
class QueueClock:
    increment: int
    music_phase: int
    secondary_phase: int
    music_pending: int
    secondary_pending: int
    bios_remaining: int
    irq: int = 0

    def validate(self):
        for x in (self.increment, self.music_phase, self.music_pending, self.secondary_pending):
            word(x)
        byte(self.secondary_phase)
        if type(self.bios_remaining) is not int or not 1 <= self.bios_remaining <= 16:
            raise ValueError("explicitBIOSremaining1..16")
        if type(self.irq) is not int or self.irq < 0:
            raise ValueError("nonnegativeIRQ required")


def accumulate_irq(clock):
    clock.validate()
    music = clock.music_phase + clock.increment
    secondary = clock.secondary_phase + 54  # IRQbyte120 isNOTopeningcounterF0/F1phase
    bios = clock.bios_remaining - 1
    return replace(clock, irq=clock.irq + 1, music_phase=music & 65535,
                   secondary_phase=secondary & 255, music_pending=(clock.music_pending + (music >> 16)) & 65535,
                   secondary_pending=(clock.secondary_pending + (secondary >> 8)) & 65535,
                   bios_remaining=bios if bios else 16), bool(bios)


def drain_order(music_pending, secondary_pending):
    """8ce eachloop oneprimaryFIRST then onesecondary, notdrainallprimaryfirst."""
    word(music_pending)
    word(secondary_pending)
    for _ in range(max(music_pending, secondary_pending)):
        if music_pending:
            yield "primary"
            music_pending -= 1
        if secondary_pending:
            yield "secondary"
            secondary_pending -= 1


def simulate(events, patches, channels, clock, global_tick, shared_seed, global_volume, irq_budget):
    """DiagnosticboundedIRQprefix; original1..4096 API/expectations preserved."""
    if type(irq_budget) is not int or not 1 <= irq_budget <= 4096:
        raise ValueError("boundedIRQbudget1..4096; nofullsonglifetime")
    return _simulate(events, patches, channels, clock, global_tick, shared_seed, global_volume, irq_budget, False)


def simulate_first_pass(events, patches, channels, clock, global_tick, shared_seed, global_volume):
    """Conditional observed4896-tick first pass; stop BEFORE any firstFF effect.

    Does not infer FF restart/end/callback or invent a fade/song ending. Requires
    four complete parsed streams, synchronizedfirstFF, bounded20040 IRQs.
    """
    events = tuple(tuple(es) for es in events)
    if len(events) != 4 or any(not es or es[-1]["opcode"] != 255 for es in events):
        raise ValueError("four complete streams ending in firstFF required")
    if any(sum((e["duration"] or 256) for e in es if e["kind"] == "note-token") != 4896 for es in events):
        raise ValueError("only observed synchronized4896-tick firstpasses supported")
    return _simulate(events, patches, channels, clock, global_tick, shared_seed, global_volume, 20040, True)


def simulate_repeat_once(events, patches, channels, clock, global_tick, shared_seed, global_volume):
    """First pass plus ONE real FF->FE traversal; cut BEFORE second FF.

    Bounded listening extent, not whole opening-scene lifetime or natural ending.
    Retains the same channel/queue/modulation/chip-request state throughout.
    Only observed four synchronized4896/3744-tick streams are accepted.
    """
    events = tuple(tuple(es) for es in events)
    if len(events) != 4:
        raise ValueError("four authenticatedstreams required")
    targets = []
    for es in events:
        markers = [i for i, e in enumerate(es) if e["opcode"] == 254]
        if len(markers) != 1 or not es or es[-1]["opcode"] != 255:
            raise ValueError("one FE and finalFF required")
        target = markers[0] + 1
        segment = es[target:]
        notes = [e for e in segment if e["kind"] == "note-token"]
        if (not notes or notes[0]["opcode"] > 0x5f or
                any(e["opcode"] not in (0xf0, 0xf4, 0xf8, 0xff) for e in segment if e["kind"] != "note-token") or
                es[target]["offset"] != es[-1]["repeat_pointer"] or
                sum((e["duration"] or 256) for e in notes) != 3744 or
                sum((e["duration"] or 256) for e in es if e["kind"] == "note-token") != 4896):
            raise ValueError("only observed explicitfirstnote/3744tick/no countedloop repeat supported")
        targets.append(target)
    return _simulate(events, patches, channels, clock, global_tick, shared_seed, global_volume,
                     35370, True, tuple(targets), 8640)


def _simulate(events, patches, channels, clock, global_tick, shared_seed, global_volume, irq_budget,
              stop_before_ff, repeat_targets=None, stop_tick=4896):
    clock.validate()
    word(global_tick)
    word(shared_seed)
    byte(global_volume)
    channels = tuple(channels)
    if len(channels) != 6:
        raise ValueError("six snapshotsrequired")
    for c in channels:
        c.validate()
    services, trace, consumed = [], [], []
    primary_tick = secondary_tick = 0
    for _ in range(irq_budget):
        clock, service = accumulate_irq(clock)
        if not service:
            continue
        order = tuple(drain_order(clock.music_pending, clock.secondary_pending))
        for phase in order:
            if phase == "primary":
                if stop_before_ff:
                    at_ff = [c.remaining == 1 and c.cursor < len(es) and es[c.cursor]["opcode"] == 255
                             for c, es in zip(channels[:4], events) if es is not None]
                    if any(at_ff) and (repeat_targets is None or primary_tick >= stop_tick):
                        if not all(at_ff) or primary_tick != stop_tick:
                            raise ValueError("FF not synchronized at requested observed boundary")
                        return {"writes": trace, "services": services, "consumed": consumed,
                                "clock": clock, "channels": channels, "globalTick": global_tick,
                                "sharedSeed": shared_seed, "stoppedBeforeFirstFF": repeat_targets is None,
                                "stoppedBeforeSecondFF": repeat_targets is not None,
                                "firstFFTick": 4897, "cutoffTick": primary_tick + 1, "cutoffIRQ": clock.irq}
                primary_tick += 1
                channels, writes, tokens, tempos = primary_step(channels, events, patches, global_volume, repeat_targets)
                consumed.extend({"irq": clock.irq, "tick": primary_tick, "channel": ch,
                                 "offset": offset, "opcode": op} for ch, offset, op in tokens)
                for tempo in tempos:
                    inc = tempo_increment(tempo)
                    if inc is not None:
                        clock = replace(clock, increment=inc, music_phase=0)
            else:
                secondary_tick += 1
                result = secondary_step(tuple(c.secondary for c in channels), global_tick, shared_seed)
                channels = tuple(replace(c, secondary=s) for c, s in zip(channels, result.channels))
                global_tick, shared_seed, writes = result.global_tick, result.shared_seed, result.writes
            services.append({"irq": clock.irq, "phase": phase, "primaryTick": primary_tick,
                             "secondaryTick": secondary_tick, "writes": len(writes)})
            trace.extend({"irq": clock.irq, "phase": phase, "primaryTick": primary_tick,
                          "secondaryTick": secondary_tick, "channel": ch, "register": address,
                          "value": value} for ch, address, value in writes)
        clock = replace(clock, music_pending=0, secondary_pending=0)
    if stop_before_ff:
        raise ValueError("conditional firstpass IRQ bound exhausted before synchronizedFF")
    return {"writes": trace, "services": services, "consumed": consumed,
            "clock": clock, "channels": channels, "globalTick": global_tick, "sharedSeed": shared_seed}


def self_test():
    count = 0

    def check(condition):
        nonlocal count
        if not condition:
            raise AssertionError("streamselftest%d" % count)
        count += 1

    def rejects(call):
        try:
            call()
        except ValueError:
            check(True)
        else:
            check(False)

    for p in range(33):
        for s in range(33):
            order = tuple(drain_order(p, s))
            check(order.count("primary") == p and order.count("secondary") == s)
            check(order[:min(p, s) * 2] == ("primary", "secondary") * min(p, s))
    for phase in range(256):
        c = QueueClock(16018, 65535, phase, 65535, 65535, 1)
        r, service = accumulate_irq(c)
        check(r.music_phase == 16017 and r.music_pending == 0 and not service)
        check(r.secondary_phase == (phase + 54) % 256 and r.secondary_pending == (0 if phase >= 202 else 65535))
    patch = bytearray(22)
    patch[2], patch[5], patch[6] = 1, 193, 130
    for counter in range(128):
        for volume in range(256):
            sc = SecondaryChannel(patch=bytes(patch), counters=(counter, 127 - counter),
                                  level_cache=(192, 128))
            state = StreamChannel(sc, 0, 0, 0, 255, 1, 0, 0)
            result, writes = apply_volume(state, volume, 3, 0)
            level0, level1 = min(63, 1 + (volume % 128) // 2), min(63, 2 + (volume % 128) // 2)
            expected = tuple(base + (63 - base) * n // 127 + high for base, n, high in
                             ((level0, counter, 192), (level1, 127 - counter, 128)))
            check(result.secondary.level_cache == expected and result.volume == volume % 128)
            check(result.secondary.counters == (counter, 127 - counter))
    base = StreamChannel(SecondaryChannel(), 0, 0, 0, 255, 1, 0, 0)
    null, writes = apply_volume(base, 255, 0, 0)
    check(null.volume == 127 and not writes and null.secondary == base.secondary)
    #SyntheticF8/F4/F0/note primary thenmodulation inoneservice; sourceorder observable.
    patch[12], patch[14], patch[15], patch[16], patch[21] = 1, 2, 127, 13, 1
    control = lambda op, **kw: dict(kind="control", offset=op, opcode=op, operands="", **kw)
    note = dict(kind="note-token", offset=5, opcode=48, raw_pitch=48, duration=48, gate=45)
    events = [[control(248), control(244, relative_target=12), dict(kind="control", offset=4, opcode=240, operands="20"), note]] * 4
    out = simulate(events, {12: bytes(patch)}, (base,) * 6,
                   QueueClock(0, 0, 0, 1, 1, 2), 0, 893, 0, 1)
    check([s["phase"] for s in out["services"]] == ["primary", "secondary"])
    check(out["globalTick"] == 1 and all(c.cursor == 4 for c in out["channels"][:4]))
    check(all(c.secondary.counters == (0, 0) for c in out["channels"][:4]))
    check(all(c.secondary.flags & 1 == 0 for c in out["channels"][:4]))
    #speed1 giveswave2:343*2//32767=0, noA0/B0change isCORRECTintegerdedup.
    check(not any(x["phase"] == "secondary" for x in out["writes"]))
    #Retainzeroquantizationcaseandaddindependentnonzero fixture (notproductionfix).
    patch[12:14] = (1200).to_bytes(2, "little")
    changed = simulate(events, {12: bytes(patch)}, (base,) * 6,
                       QueueClock(0, 0, 0, 1, 1, 2), 0, 893, 0, 1)
    check(len([x for x in changed["writes"] if x["phase"] == "secondary"]) == 8)
    check([x["value"] for x in changed["writes"] if x["phase"] == "secondary"] == [112, 49] * 4)
    for remaining in range(256):
        absent = replace(base, remaining=remaining, gate=remaining)
        empty = primary_step((absent,) * 6, (None,) * 4, {}, 0)
        check(empty == ((absent,) * 6, (), (), ()))
    for invalid in (-1, 65536):
        rejects(lambda: tuple(drain_order(invalid, 0)))
    rejects(lambda: simulate(events, {}, (base,) * 6, QueueClock(0, 0, 0, 1, 0, 2), 0, 893, 0, 1))
    rejects(lambda: simulate(events, {12: bytes(patch)}, (base,) * 6, QueueClock(0, 0, 0, 0, 0, 2), 0, 893, 0, 0))
    rejects(lambda: simulate(events, {12: bytes(patch)}, (base,) * 6, QueueClock(0, 0, 0, 0, 0, 2), 0, 893, 0, 4097))
    rejects(lambda: simulate_first_pass(events, {}, (base,) * 6, QueueClock(0, 0, 0, 0, 0, 2), 0, 893, 0))
    rejects(lambda: simulate_first_pass([[note, control(255)]] * 4, {}, (base,) * 6,
                                       QueueClock(0, 0, 0, 0, 0, 2), 0, 893, 0))
    print("PASS conditionalstream:%d assertions;F0keepsenvelope/primary-secondaryorder/IRQ54carry/F4notecompose;NO PCM" % count)


if __name__ == "__main__":
    self_test()
