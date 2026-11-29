"""Bounded melodic STRUCTURE walker, not a music player or OPL emulator.

Transcribes only FMDRV b92 dispatch, operand consumption, 932/afb loop flow,
b0e repeat marker, and b12 conditional end successor. Every other control is
recorded with raw operands, NOT executed (no claimed volume/patch/OPL output).
No imports/reads of originals: caller supplies authenticated data containing both
shared patch metadata and channels. Only stream fetches are bounded by [start,
upper); F4 targets may precede the channel inside data, as the original patches
do. Those targets are metadata only, NOT validated/decoded patch structures.
FF flag0 is reduced to initialized-first-pass state (cleared after first note),
not arbitrary callback-mutated/global driver state.
"""
from dataclasses import dataclass
import hashlib
import json

HANDLERS = (0xb43, 0x932, 0xb42, 0xac9, 0xae1, 0x963, 0x9de, 0x9d8,
            0xb42, 0x9f8, 0xb41, 0xb41, 0xa4d, 0xa96, 0xaab, 0xb43,
            0xb43, 0xb43, 0xafb, 0xb0e, 0xb12)
OPERANDS = (0, 0, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 0, 0, 0, 0, 0, 0, 0, 0)


def slot(opcode):
    if not 0xc0 <= opcode <= 0xff:
        raise ValueError("not a control byte")
    return 0 if opcode < 0xd0 else 1 if opcode <= 0xdf else 2 if opcode <= 0xed else opcode - 0xee + 3


def end_successor(repeat_enabled, flags, repeat_pointer):
    if not 0 <= repeat_enabled <= 255 or not 0 <= flags <= 255 or not 0 <= repeat_pointer <= 65535:
        raise ValueError("state width")
    # b12 calls692 (mask5f preserves bit0); then SI=0, global5d6/bit0 guard.
    return repeat_pointer if repeat_enabled != 0 and flags & 1 == 0 else 0


@dataclass
class WalkResult:
    events: list
    end_offset: int
    repeat_pointer: int
    successor_if_enabled: int
    notes: int
    event_sha256: str


def walk(data, start, upper, instruction_budget=100000):
    if not (0 < start < upper <= len(data) <= 65536) or instruction_budget <= 0:
        raise ValueError("bounded nonzero start/upper/budget required")
    data = bytes(data)
    cursor = repeat = start
    loop_start = loop_count = loop_exit = 0
    duration, gate = 0x30, 0x2d  # 8a3 initialization; no timing conversion here.
    notes = 0
    events = []

    def take(n):
        nonlocal cursor
        if not start <= cursor <= upper or cursor + n > upper:
            raise ValueError("truncated or out-of-span stream at%x" % cursor)
        result = data[cursor:cursor + n]
        cursor += n
        return result

    for _ in range(instruction_budget):
        at = cursor
        op = take(1)[0]
        event = {"offset": at, "opcode": op}
        if op <= 0xbf:
            if op <= 0x5f:
                duration, gate = take(2)
                pitch = op
            else:
                pitch = op - 0x60
            # bd2 selects gate==0 key-off, NOT pitch==0. Do not assign MIDI pitch/rest.
            event.update(kind="note-token", raw_pitch=pitch, duration=duration, gate=gate,
                         gate_zero_path=(gate == 0))
            notes += 1
        else:
            index = slot(op)
            operand = take(OPERANDS[index])
            event.update(kind="control", handler=HANDLERS[index], operands=operand.hex())
            if index == 1:  # 932 non-nested counted loop with optional FD final-iteration skip.
                count = op & 15
                if count == 0:
                    if loop_start == 0:
                        loop_start = cursor
                elif loop_start:
                    if loop_count == 0:
                        loop_count, loop_exit = count + 1, cursor
                    loop_count -= 1
                    if loop_count:
                        cursor = loop_start
                    else:
                        loop_start = 0
            elif op == 0xfd and loop_count == 1:
                loop_count = loop_start = 0
                cursor = loop_exit
            elif op == 0xfe:
                repeat = cursor
            elif op == 0xf4:
                # 9f8 LODSW + postoperand SI -3 = opcode address + unsigned16 relative word.
                pointer = (at + int.from_bytes(operand, "little")) & 0xffff
                if not 0 <= pointer < len(data):
                    raise ValueError("patch pointer outside supplied data")
                event["relative_target"] = pointer
            if op == 0xff:
                # First-pass only. Flag0 initially1, cleared by b8d after first parse;
                # FF reached after a note therefore has bit0 clear. No infinite replay.
                flags = 0 if notes else 1
                event.update(repeat_pointer=repeat,
                             successor_if_enabled=end_successor(1, flags, repeat),
                             successor_if_disabled=end_successor(0, flags, repeat))
                events.append(event)
                encoded = json.dumps(events, sort_keys=True, separators=(",", ":")).encode("ascii")
                return WalkResult(events, cursor, repeat, event["successor_if_enabled"], notes,
                                  hashlib.sha256(encoded).hexdigest())
        event["next_offset"] = cursor
        events.append(event)
    raise ValueError("instruction budget exhausted; unclosed flow")


def self_test():
    checks = 0

    def check(condition):
        nonlocal checks
        if not condition:
            raise AssertionError("structure self-test %d" % checks)
        checks += 1

    def rejects(f):
        try:
            f()
        except ValueError:
            check(True)
        else:
            check(False)

    for op in range(256):
        if op < 0xc0:
            rejects(lambda: slot(op))
        else:
            expected = (0 if op >> 4 == 12 else 1 if op >> 4 == 13 else
                        2 if op <= 237 else op - 235)
            check(slot(op) == expected)
    for enabled in range(256):
        for flags in range(256):
            check(end_successor(enabled, flags, 0xabcd) == (0 if not enabled or flags % 2 else 0xabcd))
    # Explicit zero-pitch/nonzero-gate vs nonzero-pitch/zero-gate and duration reuse.
    result = walk(b"\0\0\x09\x08\x62\x23\x0a\0\xff", 1, 9)
    check([(e["raw_pitch"], e["duration"], e["gate_zero_path"]) for e in result.events[:3]] ==
          [(0, 9, False), (2, 9, False), (35, 10, True)])
    check(result.successor_if_enabled == 1)
    check(walk(b"\0\xff", 1, 2).successor_if_enabled == 0)
    # FE changes repeat pointer to the following opcode, not whole-tune start.
    check(walk(b"\0\x21\x01\x01\xfe\x22\x01\x01\xff", 1, 9).successor_if_enabled == 5)
    for n in range(1, 16):
        data = bytes([0, 0xd0, 0x21, 2, 1, 0xd0 + n, 0xff])
        r = walk(data, 1, len(data))
        check(r.notes == n + 1)
        # FD skips the final alternate-tail only when remaining count equals1.
        data = bytes([0, 0xd0, 0x21, 2, 1, 0xfd, 0x22, 3, 2, 0xd0 + n, 0xff])
        r = walk(data, 1, len(data))
        check(r.notes == (n + 1) + n)
    for op in range(0xc0, 0xff):
        if op in (0xf4,):
            continue
        size = OPERANDS[slot(op)]
        data = bytes([0, op] + [0] * size + [0xff])
        check(walk(data, 1, len(data)).events[0]["next_offset"] == size + 2)
        for end in range(2, size + 2):
            rejects(lambda: walk(data, 1, end))
    # Relative signed-negative encoded as uint16 wraps exactly in16bit offset space.
    data = b"\0\0\0\0\0\xf4\xfc\xff\xff"
    check(walk(data, 5, len(data)).events[0]["relative_target"] == 1)
    rejects(lambda: walk(b"\0\xf4\xff\x7f\xff", 1, 5))
    for data in (b"\0\x22", b"\0\xf4\x01", b"\0\x22\x01\x01"):
        rejects(lambda: walk(data, 1, len(data)))
    rejects(lambda: walk(b"\0\xc0\xc0\xff", 1, 4, 1))
    rejects(lambda: walk(b"\0\xff", 0, 2))
    rejects(lambda: end_successor(256, 0, 1))
    print("PASS melodic structure self-test:%d assertions;dispatch/operand/truncation/count-loop/FD/FE/FF/guard/relativewrap;NO OPL,timing,audio" % checks)


if __name__ == "__main__":
    self_test()
