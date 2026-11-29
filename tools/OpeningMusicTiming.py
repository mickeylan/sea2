"""Conditional ideal IRQ/music-tick/countdown model; NO OPL/audio/CPU emulation.

Zero host/driver execution cost, enabled driver (128!=0), initially nonbusy
(5e5=0) at each service opportunity, no reentrant IRQs/control/callback writes,
no secondary fade (5d2=0), zero pending music ticks at entry. 5d2=0 does NOT
stop secondary modulation:11a6 branches120c. This model omits that register/state
work and explicitly assumes no change to its tempo/duration counters, zero cost.
BIOS chain countdown and music accumulator phase are caller assumptions, NOT proven
track-entry values. Each channel is instrumented to stop at its FIRST FF even
when the original would repeat. Other channels retain their first-pass schedule;
this is valid only for the observed stream grammar checked by the source audit.
"""
from dataclasses import dataclass
import hashlib
import json


def tempo_increment(value):
    if not 0 <= value <= 255:
        raise ValueError("byte tempo")
    # 7fb: AL0 leaves increment AND phase untouched; not tempo stop.
    return None if value == 0 else value * 0x464e // 100


def countdown_step(remaining, gate):
    if not (0 <= remaining <= 255 and 0 <= gate <= 255):
        raise ValueError("byte countdown")
    remaining = (remaining - 1) & 255
    if remaining == 0:
        return remaining, gate, "parse"  # Due branch does NOT decrement old gate.
    if gate:
        gate -= 1
        if gate == 0:
            return remaining, gate, "gate-close"
    return remaining, gate, "wait"


@dataclass
class IrqAccumulator:
    increment: int
    phase: int = 0
    bios_remaining: int = 1
    pending: int = 0
    irq: int = 0
    generated: int = 0

    def __post_init__(self):
        if not (0 <= self.increment <= 65535 and 0 <= self.phase <= 65535 and
                1 <= self.bios_remaining <= 16 and self.pending == 0):
            raise ValueError("bounded IRQ entry state,zero pending")

    def set_tempo(self, value):
        new = tempo_increment(value)
        if new is not None:
            self.increment, self.phase = new, 0

    def next_irq(self):
        self.irq += 1
        total = self.phase + self.increment
        self.phase = total & 65535
        self.pending = (self.pending + (total >> 16)) & 65535
        self.generated += total >> 16
        self.bios_remaining -= 1
        if self.bios_remaining == 0:
            self.bios_remaining = 16
            return 0  # IRQ chains before dispatch; accumulated ticks remain queued.
        due, self.pending = self.pending, 0
        return due


@dataclass
class Channel:
    events: list
    index: int = 0
    remaining: int = 1
    gate_remaining: int = 0
    active: bool = True
    first_fe: object = None
    first_ff: object = None
    note_count: int = 0
    gate_closes: int = 0


def simulate(channel_events, bios_remaining=1, phase=0, irq_budget=500000):
    if not channel_events or irq_budget <= 0:
        raise ValueError("events/budget")
    clock = IrqAccumulator(tempo_increment(120), phase, bios_remaining)
    channels = [Channel(events) for events in channel_events]
    trace, tick = [], 0
    for _ in range(irq_budget):
        due = clock.next_irq()
        for _ in range(due):
            tick += 1
            for channel_index, channel in enumerate(channels):
                if not channel.active:
                    continue
                channel.remaining, channel.gate_remaining, action = countdown_step(channel.remaining, channel.gate_remaining)
                stamp = {"irq": clock.irq, "tick": tick, "channel": channel_index}
                if action == "gate-close":
                    channel.gate_closes += 1
                    trace.append(dict(stamp, kind="gate-close"))
                elif action == "parse":
                    while True:
                        if channel.index >= len(channel.events):
                            raise ValueError("missing first FF")
                        event = channel.events[channel.index]
                        channel.index += 1
                        kind, op = event["kind"], event["opcode"]
                        trace.append(dict(stamp, kind=kind, offset=event["offset"], opcode=op))
                        if kind == "note-token":
                            channel.remaining = event["duration"]
                            channel.gate_remaining = event["gate"]
                            channel.note_count += 1
                            break
                        # No guessing other controls' timing side effects.
                        if op not in (0xf0, 0xf2, 0xf4, 0xf8, 0xfe, 0xff):
                            raise ValueError("control outside authenticated opening timing subset")
                        if op == 0xf2:
                            clock.set_tempo(int(event["operands"], 16))
                        elif op == 0xfe:
                            channel.first_fe = dict(stamp)
                        elif op == 0xff:
                            channel.first_ff = dict(stamp)
                            channel.active = False  # Instrumentation cutoff, NOT original looping behavior.
                            break
            if not any(c.active for c in channels):
                encoded = json.dumps(trace, sort_keys=True, separators=(",", ":")).encode("ascii")
                return {"irqs": clock.irq, "musicTicks": tick, "finalIncrement": clock.increment,
                        "finalPhase": clock.phase, "generatedTicks": clock.generated,
                        "traceSha256": hashlib.sha256(encoded).hexdigest(),
                        "channels": [{"notes": c.note_count, "countdownGateCloses": c.gate_closes,
                                      "firstFE": c.first_fe, "firstFF": c.first_ff} for c in channels],
                        "trace": trace}
    raise ValueError("IRQ budget exhausted")


def self_test():
    checks = 0

    def check(value):
        nonlocal checks
        if not value:
            raise AssertionError("timing self-test%d" % checks)
        checks += 1

    def rejects(f):
        try:
            f()
        except ValueError:
            check(True)
        else:
            check(False)

    for tempo in range(256):
        check(tempo_increment(tempo) == (None if tempo == 0 else (tempo * 18000 - tempo * 2) // 100))
    for remain in range(256):
        for gate in range(256):
            r, g, action = countdown_step(remain, gate)
            # Independent exhaustive truth table, including0 wrap to255.
            if remain == 1:
                check((r, g, action) == (0, gate, "parse"))
            elif gate == 1:
                check(r == (255 if remain == 0 else remain - 1) and g == 0 and action == "gate-close")
            else:
                check((r, g, action) == ((remain + 255) % 256, max(0, gate - 1), "wait"))
    for increment in (0, 1, 53, 16018, 21597, 45894, 65535):
        for phase in (0, 1, 32768, 65535):
            for divider in range(1, 17):
                clock = IrqAccumulator(increment, phase, divider)
                consumed = 0
                for irq in range(1, 100):
                    due = clock.next_irq()
                    consumed += due
                    check(clock.phase == (phase + increment * irq) % 65536)
                    check(clock.generated == (phase + increment * irq) // 65536)
                    check(consumed + clock.pending == clock.generated)
                    check(due == 0 if (irq - divider) % 16 == 0 else clock.pending == 0)
    clock = IrqAccumulator(123, 456, 7)
    clock.set_tempo(0)
    check((clock.increment, clock.phase, clock.bios_remaining) == (123, 456, 7))
    clock.set_tempo(89)
    check((clock.increment, clock.phase) == (16018, 0))
    for duration in (0, 1, 2, 255):
        remaining, gate = duration, 0
        elapsed = 0
        while True:
            elapsed += 1
            remaining, gate, action = countdown_step(remaining, gate)
            if action == "parse":
                break
        check(elapsed == (duration or 256))
    note = {"offset": 1, "opcode": 0x21, "kind": "note-token", "duration": 2, "gate": 1}
    end = {"offset": 4, "opcode": 255, "kind": "control", "operands": ""}
    result = simulate([[note, end]])
    check(result["channels"][0]["firstFF"]["tick"] == 3)
    check(result["channels"][0]["countdownGateCloses"] == 1)
    rejects(lambda: tempo_increment(256))
    rejects(lambda: countdown_step(-1, 0))
    rejects(lambda: IrqAccumulator(1, 0, 0))
    rejects(lambda: simulate([[note, end]], irq_budget=1))
    rejects(lambda: simulate([[note]]))
    print("PASS music timing self-test:%d assertions;allbytecountdowns/tempo/phasecarry/16BIOSoffsets/queuedticks/zero256/priority;NO audio/realtime proof" % checks)


if __name__ == "__main__":
    self_test()
