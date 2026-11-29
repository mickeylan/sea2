"""FMDRV1030/10a5 ->7ca/79a single modulation-value mapping, NOT audio/WAV.

Explicit base/cache/levels and patch inputs; includes1110 channel delay/state
step but NOT IRQ/multi-channel/global scheduling. No original/hardware/files.
Retains16bit DIV faults, no external/callback/reentrant mutation assumed.
"""
from dataclasses import dataclass
from OpeningMusicWave import word, signed, trunc_div, WaveState, step as wave_step
from OpeningMusicPatch import byte, OPERATOR_SLOTS

DEPTHS = (76, 114, 190, 266, 381, 766, 1948, 4013, 8517, 10972, 16328,
          19247, 22340, 32767, 40792, 59912)


def divide(numerator, denominator, is_signed=False):
    q = trunc_div(numerator, denominator)
    if (is_signed and not -32768 <= q <= 32767) or (not is_signed and not 0 <= q <= 65535):
        raise OverflowError("original16bit DIV/IDIV quotient overflow")
    return q


def channel_slot(channel):
    if type(channel) is not int or not 0 <= channel < 6:
        raise ValueError("six melodic channels only")
    return OPERATOR_SLOTS[channel]


def pitch_word(wave, patch_depth, table_depth, base):
    """1030 finalAXbefore7ca; base10 unchanged, explicit table1e depth word."""
    word(wave)
    byte(patch_depth)
    word(table_depth)
    word(base)
    depth = patch_depth if patch_depth < 128 else patch_depth - 256
    scaled = divide(signed(wave) * depth, 127, True)
    return scaled_pitch_word(scaled & 65535, table_depth, base)


def scaled_pitch_word(scaled_word, table_depth, base):
    """103d direct entry: AXalready scaled; aux40glide bypasses1030 multiplication."""
    scaled = signed(scaled_word)
    word(table_depth)
    word(base)
    fnum, block = base & 1023, base & 0x1c00
    if scaled >= 0:
        increase = divide(fnum * scaled, 32767)
        increase = divide(increase * table_depth, 32767)
        candidate = (increase + fnum) & 65535
        while candidate > 1023:
            if block >= 0x1c00:
                block, candidate = 0x1c00, 1023
                break
            block += 0x400
            candidate >>= 1
    else:
        factor = divide((-scaled & 65535) * table_depth, 32767)
        numerator = fnum * 32767
        denominator = factor + 32767
        if denominator > 65535:  # ADDCX carry ->RCRCX;SHRDX/RCRAX divides32bitnumerator2.
            denominator >>= 1
            numerator >>= 1
        candidate = divide(numerator, denominator)
    return candidate | block


def pitch_requests(wave, patch_depth, table_depth, base, cache, channel):
    """7ca ignores incomingkeybit, preserves old cachedkeybit; returns request/cache."""
    return candidate_requests(pitch_word(wave, patch_depth, table_depth, base), cache, channel)


def candidate_requests(candidate, cache, channel):
    """7ca sharedtail; returnhardwarecache, callerkeepsoriginalAXifneeded."""
    channel_slot(channel)
    word(cache)
    requested = word(candidate) & 0xdfff
    if requested == cache & 0xdfff:
        return (), cache
    new_cache = requested | (cache & 0x2000)
    return ((0xa0 + channel, requested & 255), (0xb0 + channel, new_cache >> 8)), new_cache


@dataclass(frozen=True)
class VolumeSnapshot:
    counters: tuple  # fields14/15
    level_cache: tuple  #28/29
    writes: tuple


def volume_requests(wave, mode, patch_depth, weights, base_levels, cache, channel):
    """10a5/79a; 12/13 baselevels and28/29 caches supplied, NOT recomputedF0."""
    word(wave)
    byte(mode)
    byte(patch_depth)
    slot = channel_slot(channel)
    weights, base_levels, cache = tuple(weights), tuple(base_levels), tuple(cache)
    if any(len(x) != 2 for x in (weights, base_levels, cache)):
        raise ValueError("two operators required")
    for x in weights + base_levels + cache:
        byte(x)
    shaped = wave
    if mode == 1:
        shaped = 65535 if signed(wave) < 0 else 0
    elif mode == 2:
        shaped = (abs(signed(wave)) << 1) & 65535
    elif mode == 4:
        shaped = wave << 1 & 65535
    depth = patch_depth if patch_depth < 128 else patch_depth - 256
    magnitude = abs(depth) & 127  # -128 maps0, not128
    shaped ^= 65535 if depth < 0 else 0
    strength = divide(shaped * magnitude, 65534)
    counters, levels, writes = [], [], []
    for i in range(2):
        counter = divide(strength * (weights[i] & 15), 15)
        inverse = ~base_levels[i] & 63
        scaled = divide(inverse * counter, 127)
        remaining = max(0, inverse - scaled)
        level = (~remaining & 63) | (cache[i] & 192)
        counters.append(counter)
        levels.append(level)
        if level != cache[i]:
            writes.append((0x40 + slot + i * 3, level))
    return VolumeSnapshot(tuple(counters), tuple(levels), tuple(writes))


@dataclass(frozen=True)
class EnvelopeSnapshot:
    wave: WaveState
    aux_flags: int
    table_depth: int
    pitch_cache: int
    volume: VolumeSnapshot
    writes: tuple
    wave_output: object  # None on skipped/delayed step; integerAXotherwise


def envelope_step(patch, flags, aux, wave, table_depth, base, pitch_cache,
                  base_levels, level_cache, counters, channel, global_tick):
    """1110 caller supplies validpatchpointer. aux40 glide is dispatcher-external.

    Returns onechannel1110 call only; sourceincrements global5ce outside sixcalls.
    Flags/base remain unchanged; speed/depth reload only enabled+flagsc0 path.
    """
    patch = bytes(patch)
    if len(patch) != 22:
        raise ValueError("exact22B patch required")
    byte(flags)
    byte(aux)
    channel_slot(channel)
    wave.validate()
    for x in (table_depth, base, pitch_cache, global_tick):
        word(x)
    base_levels, level_cache, counters = tuple(base_levels), tuple(level_cache), tuple(counters)
    if any(len(x) != 2 for x in (base_levels, level_cache, counters)):
        raise ValueError("two operators required")
    for x in base_levels + level_cache + counters:
        byte(x)
    if aux & 64:
        raise ValueError("aux40 dispatcherglide mustnotcall1110")
    tick, phase, direction, speed, seed = wave.tick, wave.phase, wave.direction, wave.speed, wave.random_seed
    active = False
    increment_tick = True
    if aux & 128:
        if flags & 192:
            table_depth = DEPTHS[patch[16] & 15]
            speed = int.from_bytes(patch[12:14], "little")
        if not flags & 192 or speed == 0:
            aux |= 3
        elif aux & 3:
            stage = aux & 3
            reset = False
            if stage == 3:
                aux = (aux & 252) | 1
                delay = patch[20]
                if delay >= 2:
                    tick = (delay - 1) * 4
                elif delay == 1 or patch[14] == 4:
                    reset = True
                else:
                    tick = global_tick
                    active = True
            elif stage == 1:
                tick = (tick - 1) & 65535
                if tick:
                    increment_tick = False  # 1180 JNZ11a5, bypass11a2 INC
                else:
                    reset = True
            else:
                active = True
            if reset:
                tick = phase = 0
                direction = 1
                active = True
            if active:
                aux = (aux & 252) | 2
    volume = VolumeSnapshot(counters, level_cache, ())
    writes = ()
    output = None
    if active:
        result = wave_step(patch[14], WaveState(speed, direction, phase, tick, seed))
        phase, direction, seed = result.state.phase, result.state.direction, result.state.random_seed
        output = result.output_word
        writes, pitch_cache = pitch_requests(output, patch[15], table_depth, base, pitch_cache, channel)
        volume = volume_requests(output, patch[14], patch[17], patch[18:20], base_levels, level_cache, channel)
        writes += volume.writes  # source1030 before10a5, preserve order
    if increment_tick:
        tick = (tick + 1) & 65535
    return EnvelopeSnapshot(WaveState(speed, direction, phase, tick, seed), aux, table_depth,
                            pitch_cache, volume, writes, output)


def self_test():
    count = 0

    def check(value):
        nonlocal count
        if not value:
            raise AssertionError("modulation selftest%d" % count)
        count += 1

    def rejects(call, exception=ValueError):
        try:
            call()
        except exception:
            check(True)
        else:
            check(False)

    # FullAXrange for zero depthidentity andbothsigns with tabledepth32767.
    for wave in range(65536):
        check(pitch_word(wave, 0, 59912, 0x1560) == 0x1560)
        scalar = signed(wave)
        if scalar >= 0:
            n = 514 + 514 * scalar // 32767
            block = 0x1000
            while n > 1023:
                n //= 2
                block += 1024
        else:
            denom = 32767 - scalar
            n = 514 * 32767 // denom
            block = 0x1000
        check(pitch_word(wave, 127, 32767, 0x1202) == n | block)
        # Allmode2 output values, fullnegative depthandKSL retained.
        r = volume_requests(wave, 2, 127, (15, 0), (0, 20), (128, 212), 3)
        shaped = (abs(scalar) * 2) % 65536
        strength = shaped * 127 // 65534
        level = 63 - (63 - 63 * strength // 127)
        check(r.counters == (strength, 0) and r.level_cache == (128 | level, 212))
    for channel in range(6):
        for cache in (0, 0x2157, 0x3157, 0xffff):
            r, updated = pitch_requests(0, 0, 0, 343, cache, channel)
            expected = 343 | (cache & 8192)
            check(updated == expected)
            check(r == (() if cache & 0xdfff == 343 else ((160 + channel, 87), (176 + channel, expected >> 8))))
    # Allsigneddepths at extrema; preserve -128abs mask, modefallbackshape.
    for depth in range(256):
        for mode in (0, 1, 2, 3, 4, 5, 255):
            for wave in (0, 1, 32767, 32768, 32769, 65535):
                r = volume_requests(wave, mode, depth, (255, 255), (0, 63), (192, 63), 0)
                check(all(0 <= n <= 127 for n in r.counters))
                check(r.level_cache[0] & 192 == 192 and r.level_cache[1] == 63)
                if depth in (0, 128):
                    check(r.counters == (0, 0) and r.level_cache == (192, 63))
    check(pitch_word(32767, 127, 65535, 0x1fff) == 0x1fff)
    check(pitch_word(32769, 127, 65535, 0x3ff) < 1023)  # negative denominatorcarry path.
    rejects(lambda: pitch_word(32768, 128, 0, 343), OverflowError)
    rejects(lambda: pitch_word(32768, 127, 65535, 343), OverflowError)
    for bad in (-1, 65536, True, 1.5):
        rejects(lambda: pitch_word(bad, 0, 0, 343))
    for bad in (-1, 256, True, 1.5):
        rejects(lambda: pitch_word(0, bad, 0, 343))
    rejects(lambda: volume_requests(0, 0, 0, (0,), (0, 0), (0, 0), 0))
    rejects(lambda: pitch_requests(0, 0, 0, 343, 0, 6))
    # Allinitialdelaybytes for everyauxphase; zero-depthpatch keeps registercase simple.
    for delay in range(256):
        for stage in range(4):
            patch = bytearray(22)
            patch[12:14] = (10).to_bytes(2, "little")
            patch[14], patch[20] = 2, delay
            start = WaveState(99, phase=123, tick=5)
            r = envelope_step(patch, 192, 128 | stage, start, 999, 343, 0x2157,
                              (0, 0), (0, 0), (0, 0), 0, 77)
            check(r.table_depth == 76 and r.wave.speed == 10)
            if stage == 0:
                check(r.wave_output is None and r.wave.tick == 6)
            elif stage == 1:
                check(r.wave_output is None and r.wave.tick == 4)
            elif stage == 3 and delay >= 2:
                check(r.wave_output is None and r.wave.tick == (delay - 1) * 4 + 1 and r.aux_flags & 3 == 1)
            else:
                check(r.wave_output is not None and r.aux_flags & 3 == 2)
                if stage == 3:
                    check(r.wave.tick == (78 if delay == 0 else 1))
    # Everyuint16 delaycounter boundary, decrement0wrap and expired1reset.
    patch = bytearray(22)
    patch[12] = 1
    for tick in range(65536):
        r = envelope_step(patch, 128, 129, WaveState(1, tick=tick), 0, 343, 0x2157,
                          (0, 0), (0, 0), (0, 0), 0, 0)
        check(r.wave.tick == (1 if tick == 1 else (tick - 1) % 65536))
        check((r.wave_output is not None) == (tick == 1))
    # Disabled and inactivecalls stillinc tick; no speed/depthreload ifnotactiveflags.
    r = envelope_step(patch, 0, 128, WaveState(99, tick=65535), 999, 343, 0,
                      (0, 0), (0, 0), (0, 0), 0, 0)
    check(r.wave.tick == 0 and r.wave.speed == 99 and r.table_depth == 999 and r.aux_flags == 131)
    rejects(lambda: envelope_step(patch, 128, 192, WaveState(1), 0, 343, 0,
                                 (0, 0), (0, 0), (0, 0), 0, 0))
    print("PASS modulation mappings+1110step:%d assertions;pitch/volume/DIV/cache/delaystate;NO WAV/audio" % count)


if __name__ == "__main__":
    self_test()
