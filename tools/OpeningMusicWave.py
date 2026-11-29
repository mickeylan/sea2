"""Bounded FMDRV f66..1030 modulation waveform step, NOT OPL/audio/WAV.

Explicit16bit caller state, zero asynchronous mutation. Does NOT schedule1110,
apply1030pitch/10a5volume, initialize delay, advance20tick, or synthesize PCM.
No original/file/hardware access. Zero divisors raise rather than invent output.
"""
from dataclasses import dataclass


def word(value):
    if type(value) is not int or not 0 <= value <= 65535:
        raise ValueError("16bit word required")
    return value


def signed(value):
    return value if word(value) < 32768 else value - 65536


def trunc_div(a, b):
    if b == 0:
        raise ZeroDivisionError("original DIV/IDIV zero divisor")
    return abs(a) // abs(b) * (-1 if (a < 0) != (b < 0) else 1)


@dataclass(frozen=True)
class WaveState:
    speed: int      # field1c
    direction: int = 1  # field22, signedword
    phase: int = 0      # field24, signedword
    tick: int = 0       # field20, NOT advanced by1016
    random_seed: int = 893  # shared5d0, callerexplicit; not perchannel seed

    def validate(self):
        for value in vars(self).values():
            word(value)


@dataclass(frozen=True)
class WaveSnapshot:
    output_word: int  # AXafter1016, maydiffer fromstoredphase
    state: WaveState


def step(mode, state):
    if type(mode) is not int or not 0 <= mode <= 255:
        raise ValueError("byte mode required")
    state.validate()
    mode = mode if mode <= 4 else 0
    speed, direction, phase, tick, seed = (state.speed, state.direction, state.phase, state.tick, state.random_seed)

    def advance(multiplier=1):
        # IMUL lowword; signcross test on oldphase vs candidate, NOT CPU overflowflag.
        delta = ((speed * multiplier & 65535) * direction) & 65535
        candidate = (phase + delta) & 65535
        cross = bool((phase ^ candidate) & 32768)
        return phase if cross else candidate, cross

    if mode == 0:  # table100c->f7f, f66then negates storedphaseONLY afterreturnAX.
        output, crossed = advance()
        phase = (-output & 65535) if crossed else output
    elif mode == 1:  # fc1 square: unsignedtwoDIVs; zero quotient is real fault.
        if speed == 0:
            raise ZeroDivisionError("fc1 speed0")
        interval = 32767 // speed
        if interval == 0:
            raise ZeroDivisionError("fc1 interval0")
        phase = 32768 if (tick // interval) & 1 else 32767
        output = phase
    elif mode == 2:  # f88: doubledstep then sign/direction test and reversal.
        delta = (((speed << 1) & 65535) * direction) & 65535
        candidate = (phase + delta) & 65535
        if ((phase ^ candidate) & 32768) and ((direction ^ candidate) & 32768):
            direction = -direction & 65535
        else:
            phase = candidate
        output = phase
    elif mode == 3:  # fe2: signedtick modulo(32767/speed |1), sharedseed remainder.
        if speed == 0:
            raise ZeroDivisionError("fe2 speed0")
        divisor = (32767 // speed) | 1
        tick_signed = signed(tick)
        remainder = tick_signed - trunc_div(tick_signed, divisor) * divisor
        if remainder == 0:
            product = signed(seed) * 899
            seed = (product - trunc_div(product, 32767) * 32767) & 65535
        output = seed
    else:  # fac: saturating ramp, terminatesat7fff regardlessdirection.
        if phase != 32767:
            phase, crossed = advance()
            if crossed:
                phase = 32767
        output = phase
    # 1016 fixes AX8000 to8001, does NOT rewrite phase/seed to match.
    if output == 32768:
        output = 32769
    return WaveSnapshot(output, WaveState(speed, direction, phase, tick, seed))


def self_test():
    count = 0

    def check(value):
        nonlocal count
        if not value:
            raise AssertionError("wave selftest%d" % count)
        count += 1

    def rejects(call, exception=ValueError):
        try:
            call()
        except exception:
            check(True)
        else:
            check(False)

    # Allphase values x several wordsteps/directions; independent sign via integerhalves.
    for phase in range(65536):
        for speed, direction in ((1, 1), (31, 1), (31, 65535), (32768, 1)):
            state = WaveState(speed, direction, phase)
            candidate = (phase + speed * direction) % 65536
            crosses = (phase < 32768) != (candidate < 32768)
            held = phase if crosses else candidate
            r = step(0, state)
            check(r.state.phase == (-held % 65536 if crosses else held))
            check(r.output_word == (32769 if held == 32768 else held))
            saturated = 32767 if phase == 32767 or crosses else candidate
            r = step(4, state)
            check((r.state.phase, r.output_word) == (saturated, 32769 if saturated == 32768 else saturated))
        # Exactpositive/negative fullrange squareperiod andAX-onlyminimumfix.
        square = step(1, WaveState(1, phase=phase, tick=phase))
        expected = 32768 if phase // 32767 % 2 else 32767
        check(square.state.phase == expected and square.output_word == (32769 if expected == 32768 else expected))
    # Triangle both crossing directions and intermediate arithmeticwrap.
    for speed in (0, 1, 10, 16384, 32767, 32768, 65535):
        for phase in (0, 1, 32760, 32767, 32768, 65530, 65535):
            for direction in (0, 1, 65535, 32768):
                candidate = (phase + 2 * speed * direction) % 65536
                reverse = (phase < 32768) != (candidate < 32768) and (direction < 32768) != (candidate < 32768)
                r = step(2, WaveState(speed, direction, phase))
                expected_phase = phase if reverse else candidate
                check(r.state.phase == expected_phase and r.state.direction == (-direction % 65536 if reverse else direction))
    # Sharedrandom sign-preserving remainder; check everyseed on tick0update.
    for seed in range(65536):
        integer_seed = seed if seed < 32768 else seed - 65536
        product = integer_seed * 899
        rem = abs(product) % 32767 * (-1 if product < 0 else 1)
        r = step(3, WaveState(10, random_seed=seed))
        check(r.state.random_seed == rem % 65536)
        check(r.state.phase == 0 and r.state.tick == 0)
        untouched = step(3, WaveState(10, tick=1, random_seed=seed))
        check(untouched.state.random_seed == seed and untouched.output_word == (32769 if seed == 32768 else seed))
    for mode in range(5, 256):
        check(step(mode, WaveState(31, phase=32760)) == step(0, WaveState(31, phase=32760)))
    # AX returnedbeforestoredphase negate is important: not same-sample sawoutput.
    r = step(0, WaveState(31, phase=32760))
    check(r.output_word == 32760 and r.state.phase == 32776)
    r = step(1, WaveState(1, tick=32767))
    check(r.output_word == 32769 and r.state.phase == 32768)
    rejects(lambda: step(1, WaveState(0)), ZeroDivisionError)
    rejects(lambda: step(1, WaveState(32768)), ZeroDivisionError)
    rejects(lambda: step(3, WaveState(0)), ZeroDivisionError)
    check(step(3, WaveState(65535)).output_word == 16399)  # 802807 - 24*32767, independently calculated.
    for bad in (-1, 256, True, 1.5):
        rejects(lambda: step(bad, WaveState(1)))
    for bad in (-1, 65536, True, 1.5):
        rejects(lambda: step(0, WaveState(bad)))
        rejects(lambda: step(0, WaveState(1, phase=bad)))
    print("PASS modulation waveform self-test:%d assertions;5modes/wordwrap/sharedseed/AXvsphase/faults;NO WAV/audio" % count)


if __name__ == "__main__":
    self_test()
