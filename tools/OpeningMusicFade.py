"""Pure FMDRV11a6 fade-counter arithmetic, not PCM gain or a song ending.

Caller supplies source5d2/5d3/5d4/5d5. Among these fields AH2 nonzero changes
5d2 only, not phase/progress/volume; it ALSO clears5d9 outside this model.
Stop is an explicit boundary requiring833/858 control;
this module does not invent callback results, scene timing, or a WAV tail.
"""
from dataclasses import dataclass, replace
from OpeningMusicPatch import byte, effective_volume


@dataclass(frozen=True)
class FadeState:
    duration: int = 0   #5d2; nonzero AH2 request
    phase: int = 0      #5d3; byte increment then compare4
    progress: int = 0   #5d4
    volume: int = 0     #5d5 attenuation control, not linearPCM gain

    def validate(self):
        for value in (self.duration, self.phase, self.progress, self.volume):
            byte(value)


@dataclass(frozen=True)
class FadeResult:
    state: FadeState
    volume_changed: bool
    stop_requested: bool
    run_modulation: bool


def request(state, duration):
    """AH2/373:5d9=0 outside model, only5d2 among fade fields changes.

    Zero invokes833; reject that control transition here.
    """
    state.validate()
    byte(duration)
    if not duration:
        raise ValueError("AH2 zero invokes833 stop, not a fade request")
    return replace(state, duration=duration)


def step(state):
    """One11a6 secondary service. No zero-fade earlyreturn of modulation.

    Completion reaches833 then858 and skips120c, but still124c globaltick++.
    Returning the PRE-callback state deliberately avoids guessing that control.
    """
    state.validate()
    if not state.duration:
        return FadeResult(state, False, False, True)
    phase = (state.phase + 1) & 255
    if phase < 4:
        return FadeResult(replace(state, phase=phase), False, False, True)
    if state.progress >= state.duration:
        return FadeResult(state, False, True, False)
    progress = state.progress + 1
    # Original byte MUL then16x16->32/DIV: in this guarded branch progress<=D
    # so numerator quotient<=255 and no clamp/overflow is reachable.
    volume = min(255, progress * progress * 255 // (state.duration * state.duration))
    result = replace(state, phase=0, progress=progress, volume=volume)
    return FadeResult(result, volume != state.volume, False, True)


def percussion_volume(volume, offset, global_volume, base_levels, counters):
    """DCC five unconditional level writes, even with a null percussion stream.

    Caller supplies actual5da..5de bases and5df..5e3 counters. Preserve byte
    wrapping of BOTH ADD instructions before clamp63. No KSL bits are kept.
    This is not a rhythm note/trigger or fullpercussion score decoder.
    """
    byte(volume)
    base_levels, counters = tuple(base_levels), tuple(counters)
    if len(base_levels) != 5 or len(counters) != 5:
        raise ValueError("five explicit percussion levels/counters required")
    for value in base_levels + counters:
        byte(value)
    attenuation = effective_volume(volume & 127, offset, global_volume, 0) // 2
    return tuple((address, min(63, (base_levels[i] + counters[i] + attenuation) & 255))
                 for i, address in ((0, 0x53), (2, 0x54), (3, 0x52), (4, 0x55), (1, 0x51)))


def self_test():
    count = 0

    def check(condition):
        nonlocal count
        if not condition:
            raise AssertionError("fade scalar test%d" % count)
        count += 1

    # All byte duration/progress combinations and the four reachable phases.
    # Independent instruction-style byte/word reconstruction, not step reuse.
    for duration in range(256):
        for progress in range(256):
            for phase in range(4):
                state = FadeState(duration, phase, progress, 93)
                result = step(state)
                if not duration:
                    check(result == FadeResult(state, False, False, True))
                elif phase < 3:
                    check(result == FadeResult(replace(state, phase=phase + 1), False, False, True))
                elif progress >= duration:
                    check(result == FadeResult(state, False, True, False))
                else:
                    al = (progress + 1) & 255
                    ax = al * al
                    dx, ax = divmod(ax * 255, 65536)
                    quotient = ((dx << 16) | ax) // (duration * duration)
                    check(result == FadeResult(FadeState(duration, 0, al, quotient), quotient != 93, False, True))
    # Include stale phase255 wrap: not saturation, and not immediate completion.
    for phase in range(256):
        state = FadeState(40, phase, 40, 255)
        result = step(state)
        next_phase = (phase + 1) % 256
        check(result.stop_requested == (next_phase >= 4))
        check(result.run_modulation == (next_phase < 4))
    for phase in (0, 1, 2, 3, 255):
        for progress in (0, 19, 40, 255):
            state = FadeState(20, phase, progress, 117)
            check(request(state, 40) == replace(state, duration=40))
    for duration in range(1, 256):
        state = request(FadeState(), duration)
        volumes = []
        for service in range(1, 4 * (duration + 1) + 1):
            result = step(state)
            if result.stop_requested:
                check(service == 4 * (duration + 1))
                check(state.progress == duration and state.volume == 255)
                break
            if result.state.progress != state.progress:
                volumes.append(result.state.volume)
            state = result.state
        check(volumes == [n * n * 255 // (duration * duration) for n in range(1, duration + 1)])
    for base in range(256):
        for counter in range(256):
            # Explicit0/255/overflows: two byte ADDs wrap before CMP63.
            writes = percussion_volume(126, 0, 0, (base,) * 5, (counter,) * 5)
            expected = min(63, ((base + counter) % 256 + 63) % 256)
            check(writes == tuple((r, expected) for r in (0x53, 0x54, 0x52, 0x55, 0x51)))
    for global_volume in range(256):
        operand, offset = 14, 5
        add = global_volume // 2 if global_volume < 128 else global_volume - 64
        attenuation = min(127, operand + offset + add) // 2
        levels, counters = (1, 2, 3, 4, 5), (5, 4, 3, 2, 1)
        expected = min(63, 6 + attenuation)
        check(percussion_volume(operand, offset, global_volume, levels, counters) ==
              tuple((r, expected) for r in (0x53, 0x54, 0x52, 0x55, 0x51)))
    # These writes are deliberately NOT deduped just because earlier levels equal.
    check(percussion_volume(0, 0, 0, (0,) * 5, (0,) * 5) ==
          ((0x53, 0), (0x54, 0), (0x52, 0), (0x55, 0), (0x51, 0)))
    print("PASS source fade arithmetic:%d assertions;bytephase/quadraticattenuation/request preserveshistory/completion boundary/DCC unconditional bytewrappedwrites;NO guessed scene time or PCM fade" % count)
    return count


if __name__ == "__main__":
    self_test()
