"""Conditional FMDRV120c six-channel secondary dispatch, NOT full IRQ/audio/WAV.

Caller explicitly supplies5d2=0, global5ce/shared5d0 and six channel snapshots.
No fade/callback/reentry/primarynote/globalinitialization inferred. Aux40glide
uses FAC directly (NO1016AX8000fix) then103d (NO1030patchdepthmultiply).
No files/hardware/originalexecution. Stored perchannel seed is not authoritative:
shared_seed is threaded through channels in fixed0..5 order and returned once.
1110's returned wave.seed is an observation of global5d0 afterthatcall, not a
physicalchannel field; glide/null leave that unusedtransport slot unchanged.
"""
from dataclasses import dataclass, replace
from OpeningMusicWave import WaveState, word
from OpeningMusicPatch import byte
from OpeningMusicModulation import envelope_step, scaled_pitch_word, candidate_requests, channel_slot

GLIDE_DEPTHS = (0, 1948, 4013, 6200, 8517, 10972, 13573, 16328, 19247,
                22340, 25617, 29089, 32767)


@dataclass(frozen=True)
class SecondaryChannel:
    patch: object = None  # None means BOTH16offset and18segment0; nonzero resolvedexact22Botherwise
    flags: int = 0
    aux: int = 0
    wave: WaveState = WaveState(0)
    depth: int = 0
    base_pitch: int = 0
    pitch_cache: int = 0
    base_levels: tuple = (0, 0)
    level_cache: tuple = (0, 0)
    counters: tuple = (0, 0)

    def validate(self):
        byte(self.flags)
        byte(self.aux)
        self.wave.validate()
        for x in (self.depth, self.base_pitch, self.pitch_cache):
            word(x)
        if self.patch is not None and (not isinstance(self.patch, bytes) or len(self.patch) != 22):
            raise ValueError("nonzero patchpointer requiresresolved22B;Noneonlynullpointer")
        for xs in (self.base_levels, self.level_cache, self.counters):
            if type(xs) is not tuple or len(xs) != 2:
                raise ValueError("twooperator tuple required")
            for x in xs:
                byte(x)


@dataclass(frozen=True)
class SecondarySnapshot:
    channels: tuple
    global_tick: int
    shared_seed: int
    writes: tuple  # (channel,address,value) fixed0..5 order
    paths: tuple   # null/1110/glide independently observable


def enable_f8(state):
    """A96F8 consumes0operands. Alreadyaux80set leavesflags/aux unchanged."""
    state.validate()
    flags, aux = state.flags, state.aux
    if not aux & 128:
        flags |= 8
        if flags & 4:
            aux |= 131
    return replace(state, flags=flags, aux=aux)


def glide_step(state, channel, shared_seed):
    """122aFAC output/1235direct103d, returnsstate/writes; NO20tick++onthispath."""
    state.validate()
    channel_slot(channel)
    word(shared_seed)
    if not state.aux & 64:
        raise ValueError("aux40requiredforglide")
    w = state.wave
    phase = w.phase
    if phase != 32767:
        candidate = (phase + ((w.speed * w.direction) & 65535)) & 65535
        phase = 32767 if (candidate ^ phase) & 32768 else candidate
    ax = (-phase & 65535) if state.aux & 4 else phase
    requested = scaled_pitch_word(ax, state.depth, state.base_pitch)
    writes, cache = candidate_requests(requested, state.pitch_cache, channel)
    #7caPUSH/POPAX =>1240storesoriginalrequestnotcachedkeybit;evenifwritewasdeduped.
    done = phase == 32767
    return replace(state, wave=replace(w, phase=phase),
                   base_pitch=requested if done else state.base_pitch,
                   pitch_cache=cache, aux=state.aux & 191 if done else state.aux), writes


def secondary_step(channels, global_tick, shared_seed, fade=0):
    """5d2=0 branch120c, six orderedchannels, 5ce++AFTERallcalls inclnullslots.

    Nonzerofade explicitly rejected, not silentlyskipped. CPUcost/IRQservice notmodeled.
    """
    byte(fade)
    if fade:
        raise ValueError("nonzero5d2fade/controlcallback notmodeled")
    word(global_tick)
    word(shared_seed)
    channels = tuple(channels)
    if len(channels) != 6 or any(not isinstance(c, SecondaryChannel) for c in channels):
        raise ValueError("six explicitchannel snapshots required")
    for c in channels:
        c.validate()
    updated, writes, paths = [], [], []
    for index, channel in enumerate(channels):
        if channel.aux & 64:
            result, local_writes = glide_step(channel, index, shared_seed)
            path = "glide"
        elif channel.patch is None:
            result, local_writes, path = channel, (), "null"
        else:
            e = envelope_step(channel.patch, channel.flags, channel.aux,
                              replace(channel.wave, random_seed=shared_seed), channel.depth,
                              channel.base_pitch, channel.pitch_cache, channel.base_levels,
                              channel.level_cache, channel.counters, index, global_tick)
            result = replace(channel, wave=e.wave, aux=e.aux_flags, depth=e.table_depth,
                             pitch_cache=e.pitch_cache, counters=e.volume.counters,
                             level_cache=e.volume.level_cache)
            shared_seed = e.wave.random_seed
            local_writes, path = e.writes, "1110"
        updated.append(result)
        writes.extend((index, address, value) for address, value in local_writes)
        paths.append(path)
    return SecondarySnapshot(tuple(updated), (global_tick + 1) & 65535, shared_seed, tuple(writes), tuple(paths))


def self_test():
    count = 0

    def check(condition):
        nonlocal count
        if not condition:
            raise AssertionError("secondarytest%d" % count)
        count += 1

    def rejects(call):
        try:
            call()
        except ValueError:
            check(True)
        else:
            check(False)

    #Entire65536phase range, positive &negativeglide; rawFAC8000mustnotfix8001.
    for phase in range(65536):
        for reverse in (False, True):
            c = SecondaryChannel(aux=64 | (4 if reverse else 0), wave=WaveState(0, phase=phase, tick=123),
                                 base_pitch=0x1202, pitch_cache=0x3202, depth=0)
            r, writes = glide_step(c, 3, 893)
            check(r.wave.phase == phase and r.wave.tick == 123 and r.wave.random_seed == 893)
            check(r.base_pitch == 0x1202 and not writes)
            check(bool(r.aux & 64) == (phase != 32767))
    #Glide mustnot overwrite unusedseedtransport with caller sharedglobalvalue.
    c = SecondaryChannel(aux=64, wave=WaveState(0, random_seed=901))
    r, _ = glide_step(c, 0, 893)
    check(r.wave.random_seed == 901)
    #Rampfullrange starts0speed128 ->ceil32767/128 crossing thenpersistentdone.
    for direction in (1, 65535):
        c = SecondaryChannel(aux=64, wave=WaveState(128, direction=direction), depth=32767,
                             base_pitch=0x1202, pitch_cache=0x3202)
        n = 0
        while c.aux & 64:
            c, _ = glide_step(c, 0, 893)
            n += 1
            check(n <= 256)
        check(n == (256 if direction == 1 else 1))
        check(c.wave.phase == 32767 and c.base_pitch != 0x1202 and c.wave.tick == 0)
    for flags in range(256):
        for aux in range(256):
            c = SecondaryChannel(flags=flags, aux=aux)
            f = enable_f8(c)
            check(f.flags == (flags if aux & 128 else flags | 8))
            check(f.aux == (aux if aux & 128 or not flags & 4 else aux | 131))
    #Sixseedupdates dependentonfixedchannelorder, not six independent893seeds.
    patch = bytearray(22)
    patch[12:14], patch[14], patch[17] = (32767).to_bytes(2, "little"), 3, 127
    patch[18:20] = bytes((15, 15))
    channels = tuple(SecondaryChannel(patch=bytes(patch), flags=192, aux=130,
                                     wave=WaveState(0), base_levels=(0, 0), level_cache=(0, 0)) for _ in range(6))
    r = secondary_step(channels, 65535, 893)
    seed = 893
    for i in range(6):
        product = (seed - 65536 if seed >= 32768 else seed) * 899
        remainder = abs(product) % 32767 * (-1 if product < 0 else 1)
        seed = remainder % 65536
        check(r.channels[i].wave.random_seed == seed)
        check(r.channels[i].wave.tick == 1)
    check(r.shared_seed == seed and r.global_tick == 0)
    check(tuple(sorted(r.writes, key=lambda x: x[0])) == r.writes and len(r.writes) > 0)
    empty = (SecondaryChannel(),) * 6
    r = secondary_step(empty, 65535, 32768)
    check(r.paths == ("null",) * 6 and not r.writes and r.channels == empty and r.shared_seed == 32768 and r.global_tick == 0)
    #Non-nullbutaux80clear incrementschannel20, nullpointerdoesnot.
    c = SecondaryChannel(patch=bytes(22), wave=WaveState(0, tick=65535))
    r = secondary_step((c,) + empty[1:], 1, 893)
    check(r.channels[0].wave.tick == 0 and r.global_tick == 2 and r.paths[0] == "1110")
    rejects(lambda: secondary_step(empty, 0, 893, 1))
    rejects(lambda: secondary_step(empty[:5], 0, 893))
    rejects(lambda: secondary_step(empty, -1, 893))
    rejects(lambda: secondary_step((SecondaryChannel(patch=b"x"),) + empty[1:], 0, 893))
    rejects(lambda: glide_step(SecondaryChannel(), 0, 893))
    print("PASS sixchannel secondary:%d assertions;rawFAC/103d/glide/keycache/F8/orderedseed/null/fadeguard;NO WAV" % count)


if __name__ == "__main__":
    self_test()
