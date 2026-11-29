"""FMDRV melodic note-handler snapshot for later offline WAV rendering.

NO synth/audio/output files/hardware/original reads. Only bd2/be5/c17/c60 and
670/692/7ca, assuming explicit supplied state and no asynchronous modification.
Subsequent pitch/volume modulation and actual per-tick state are NOT modeled.
"""
from dataclasses import dataclass

FNUMS = (343, 363, 385, 408, 432, 458, 485, 514, 544, 577, 611, 647)


def uint(value, bits):
    if type(value) is not int or not 0 <= value < 1 << bits:
        raise ValueError("unsigned%d state required" % bits)
    return value


def signed_byte(value):
    return value if uint(value, 8) < 128 else value - 256


def map_pitch(raw, patch_transpose=0, channel_transpose=0):
    """be5 IDIV truncates toward0; lower/upper octave clamp preserves remainder.

    Returns (pitch identity byte06, unkeyed frequency/block word). Does not map
    raw tokens to named/MIDI notes or impose an equal-tempered frequency formula.
    """
    if not 0 <= uint(raw, 8) < 96:
        raise ValueError("raw melodic pitch0..95 required")
    total = raw + signed_byte(patch_transpose) + signed_byte(channel_transpose)
    quotient = abs(total) // 12 * (-1 if total < 0 else 1)
    remainder = total - quotient * 12
    if total < 0:
        octave = 0
        semitone = remainder + 12 if remainder < 0 else 0
        identity = semitone
    else:
        octave = min(7, quotient)
        semitone = remainder
        identity = total if quotient <= 7 else 84 + remainder
    return identity, FNUMS[semitone] | (octave << 10)


@dataclass(frozen=True)
class NoteState:
    channel: int = 0
    flags: int = 1
    aux_flags: int = 0
    pitch_identity: int = 255  # field06
    opl_cache: int = 0        # word2a, including current hardware keybit cache
    base_pitch: int = 0       # field10 (unmodulated request), not same as2a
    channel_offset: int = 0   # field2c bit7 suppresses670keyon

    def validate(self):
        if not 0 <= uint(self.channel, 8) < 6:
            raise ValueError("six melodic channels only")
        for value in (self.flags, self.aux_flags, self.pitch_identity, self.channel_offset):
            uint(value, 8)
        uint(self.opl_cache, 16)
        uint(self.base_pitch, 16)


@dataclass(frozen=True)
class NoteSnapshot:
    state: NoteState
    writes: tuple
    duration_remaining: int
    gate_remaining: int


def apply_note(raw, duration, gate, state=NoteState(), patch_transpose=0, channel_transpose=0):
    """Single parsed token boundary only; countdowns are installed, NOT advanced."""
    state.validate()
    uint(duration, 8)
    uint(gate, 8)
    if not 0 <= uint(raw, 8) < 96:
        raise ValueError("raw melodic pitch0..95 required")
    signed_byte(patch_transpose)
    signed_byte(channel_transpose)
    flags, aux = state.flags, state.aux_flags
    identity, cache, base = state.pitch_identity, state.opl_cache, state.base_pitch
    writes = []

    def off():
        nonlocal flags, aux, cache
        cache &= 0xdfff
        writes.append((0xb0 + state.channel, cache >> 8))
        flags &= 0x5f
        aux &= 0xbf

    if gate == 0:  # bd2 tests AH gate, not raw pitch0.
        identity = 255
        if flags & 128:
            off()
    else:
        new_identity, candidate = map_pitch(raw, patch_transpose, channel_transpose)
        skip_pitch = bool(flags & 32 and new_identity == identity)
        if not skip_pitch:
            if not flags & 32 and flags & 128:
                off()
            identity = new_identity
            # 7ca compares withoutkeybit, then preserves prior cachedkeybit.
            candidate &= 0xdfff
            if candidate != cache & 0xdfff:
                writes.append((0xa0 + state.channel, candidate & 255))
                cache = candidate | (cache & 0x2000)
                writes.append((0xb0 + state.channel, cache >> 8))
            base = candidate
            if not flags & 32 and not state.channel_offset & 128:
                cache |= 0x2000
                writes.append((0xb0 + state.channel, cache >> 8))
                flags |= 0xc0
                aux |= 3
            aux &= 0xbf
        if flags & 2:
            aux |= 64
    # c60 installs both originalbytes and derives nexttoken's legato flag.
    flags &= 0xdd
    if gate > duration:
        flags |= 32
    return NoteSnapshot(NoteState(state.channel, flags, aux, identity, cache, base, state.channel_offset),
                        tuple(writes), duration, gate)


def self_test():
    count = 0

    def check(value):
        nonlocal count
        if not value:
            raise AssertionError("pitch self-test%d" % count)
        count += 1

    def rejects(call):
        try:
            call()
        except ValueError:
            check(True)
        else:
            check(False)

    # Independent total normalization uses floor modulo, no truncatingIDIV.
    for a in range(256):
        for b in range(256):
            for raw in (0, 95):
                total = raw + (a if a < 128 else a - 256) + (b if b < 128 else b - 256)
                identity, word = map_pitch(raw, a, b)
                degree = total % 12
                octv = max(0, min(7, total // 12))
                expected_identity = degree if total < 0 else min(total, 84 + degree)
                check((identity, word) == (expected_identity, FNUMS[degree] | octv * 1024))
    # Allraw/flag combinations, zero-gate path and suppression vs unconditionalkeyoff.
    for raw in range(96):
        for flags in range(256):
            r = apply_note(raw, 48, 0, NoteState(flags=flags, opl_cache=0x2d7f, aux_flags=255))
            check(r.state.pitch_identity == 255 and r.state.base_pitch == 0)
            check(r.writes == (((176, 13),) if flags & 128 else ()))
            check(r.state.flags == ((flags & 0x5f if flags & 128 else flags) & 0xdd))
    for channel in range(6):
        for flags in range(256):
            for muted in (0, 128):
                identity, word = map_pitch(49)
                old = NoteState(channel, flags, 255, identity, word | 0x2000, 0x1234, muted)
                r = apply_note(49, 48, 49, old)
                check(r.duration_remaining == 48 and r.gate_remaining == 49 and r.state.flags & 32)
                if flags & 32:
                    check(r.writes == () and r.state.base_pitch == 0x1234)
                else:
                    offcount = int(bool(flags & 128))
                    oncount = int(not muted)
                    check(len(r.writes) == offcount + oncount)
                    check(r.state.base_pitch == word)
                check(old.opl_cache == word | 0x2000)  # immutablecallerstate
    # Newpitch with heldkey: A0/B0 preservekey, no newkeyon/off on legato path.
    old = NoteState(flags=0xa2, aux_flags=0, pitch_identity=1, opl_cache=0x2157)
    r = apply_note(2, 4, 3, old)
    check(r.writes == ((160, 129), (176, 33)))
    check(r.state.aux_flags == 64 and r.state.flags == 128)
    # Gate0 vs raw0 distinction and gate/durationbyte installation includingzero.
    check(len(apply_note(0, 0, 1).writes) == 3)
    check(apply_note(95, 0, 0).writes == ())
    for bad in (-1, 96, 256, True, 1.5):
        rejects(lambda: map_pitch(bad))
    for bad in (-1, 256, True, 1.5):
        rejects(lambda: apply_note(0, bad, 1))
        rejects(lambda: apply_note(0, 1, bad))
        rejects(lambda: map_pitch(0, bad))
        rejects(lambda: apply_note(0, 1, 1, NoteState(flags=bad)))
    rejects(lambda: apply_note(0, 1, 1, NoteState(channel=6)))
    print("PASS pitch/key snapshot self-test:%d assertions;signedtranspose/clamp/fnum/cache/gate0/legato/suppression;NO WAV/audio" % count)


if __name__ == "__main__":
    self_test()
