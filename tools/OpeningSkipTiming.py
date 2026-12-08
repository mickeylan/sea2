"""Pure conditional OPEN accepted-helper cleanup timing, NEVER runtime skip.

Entry is an already-observed normalized AL at a real helper poll, not an OS key
arrival. Only local opening-code.bin is read by the audit. No original program,
save, player, PCM, OPL renderer or AudioSource is opened/executed/modified.
"""
from dataclasses import asdict, dataclass
import argparse
import hashlib
import json
from pathlib import Path
import struct

from OpeningSceneTiming import Countdown, Timeline
from OpeningMusicFade import FadeState, request

PROJECT = Path(__file__).resolve().parent.parent
CODE = PROJECT / "Logs/ui-static/opening-code.bin"
CODE_SHA = "13eed0d7e529181b64f848c0ff8cfe9f50d4808afae1c062980dd60aee2cd747"
ENTER_SPACE_HELPERS = (0x510d, 0x5131, 0x516d)
ESCAPE_HELPERS = (0x51b8, 0x51d5, 0x520a)
CONDITIONS = (
    "Entry is immediately after 5082 returns normalized AL at a helper poll; "
    "input acquisition/release/debounce and time to reach that poll are excluded.",
    "Explicit DS:0e82 palette and shared F1 word/phase snapshots; successful "
    "helpers, zero CPU/I/O cost, IRQs only during countdown waits.",
    "8982 is source-authenticated CB (far-return only), no body side effects. "
    "Other opaque teardown calls are assumed to return with zero time and no "
    "intervening timer/palette/control writes; that part is not proof.",
    "End is the conditional foreground 8980 return horizon, NOT driver stop, "
    "OPL release, process/launcher lifetime, or runtime skip completion.",
)
REMAINING = (
    "Arbitrary-time music/OPL cleanup is NOT rendered or closed. Two AH2(20) "
    "requests are control events, not silence; driver services and inherited "
    "phase/progress/volume between them must be supplied by a separate composition.",
    "No PCM gain/fade, AudioSource fade/stop, fabricated silence or Player changes.",
    "Not an any-key shortcut: Enter/Space at Escape-only helpers do not trigger "
    "this path. 516d polls only after a changed palette step and its extra request.",
)
ANCHORS = {
    0x5118: "3c0d74043c2075040ee8c0ff",
    0x5154: "3c0d74043c2075040ee884ff",
    0x5193: "3c0d74043c2075040ee845ff",
    0x51c0: "3c1b75040ee81cff",
    0x51f5: "3c1b75040ee8e7fe",
    0x522d: "3c1b75040ee8affe",
    0x50e4: "b014900ee820fb",
    0x50ed: "b80400900ee868f9",
    0x4fab: "b80100900ee8aafa",
    0x4fe2: "8d1e06030ee8d2ffcb",
    0x896b: "b014900ee899c2",
    0x8982: "cb",
    0x1a56: "061eb800008ec01f07cb",
    0x1a66: "b801f1cd665dcb",
    0x1a6d: "b800f1cd6693cb",
}
BODIES = (
    (0x50e4, 0x51b8, "e728bb6f01a79bf543d7a19220a40316de70a1d253cd8b04373f4020df21afde"),
    (0x4f0d, 0x4fbc, "87b65c94bacdd5dc87855d80912c0ffa2228986522eee0d08395b1a4303d4fca"),
    (0x51b8, 0x524e, "dd3d6cc2f372fb34713cecdfee9ad264098b5d09ef6118645931be6d6865247b"),
)
CALLS = (
    (0x50e8, 0x4c0b), (0x50f2, 0x4a5d), (0x50fb, 0x4f0d),
    (0x5104, 0x8982), (0x5109, 0x8947), (0x5121, 0x50e4),
    (0x515d, 0x50e4), (0x519c, 0x50e4), (0x51c5, 0x50e4),
    (0x51fa, 0x50e4), (0x5232, 0x50e4), (0x8949, 0x4fe2),
    (0x894e, 0x0a10), (0x8956, 0x3edd), (0x895f, 0x452c),
    (0x8963, 0x893c), (0x8968, 0x88dd), (0x896f, 0x4c0b),
    (0x8974, 0x1a56), (0x897c, 0x30db),
)


def require(condition, message):
    if not condition:
        raise ValueError(message)


def word(value, maximum, name):
    require(type(value) is int and 0 <= value <= maximum, name)


def accepts_enter_space(helper, al):
    """Compatibility query for the Enter/Space helpers only."""
    require(helper in ENTER_SPACE_HELPERS + ESCAPE_HELPERS, "known poll helper")
    word(al, 255, "normalized AL byte")
    return helper in ENTER_SPACE_HELPERS and al in (13, 32)


def accepts_cleanup(helper, al):
    enter_space=accepts_enter_space(helper, al)
    return enter_space or helper in ESCAPE_HELPERS and al==27


@dataclass(frozen=True)
class PollSnapshot:
    helper: int
    al: int
    irq: int
    countdown: int
    phase: int
    palette: bytes

    def validate(self):
        accepts_enter_space(self.helper, self.al)
        require(type(self.irq) is int and self.irq >= 0, "nonnegative IRQ origin")
        word(self.countdown, 65535, "F1 word")
        word(self.phase, 255, "F1 fractional phase")
        require(isinstance(self.palette, bytes) and len(self.palette) == 48 and
                all(x <= 15 for x in self.palette), "48 explicit palette nibbles")


def cleanup(snapshot):
    """50e4 -> black -> 8982 -> 8947, under CONDITIONS only.

    Nonmatching polls leave the snapshot untouched and have no cleanup events;
    this is not simulation of the rest of the input helper. No music snapshot
    is silently reset here: two AH2 requests are emitted, never a stop event.
    """
    snapshot.validate()
    if not accepts_cleanup(snapshot.helper, snapshot.al):
        return {"accepted": False, "events": [], "endIRQ": None,
                "runtimeSkipComplete": False, "oplCleanupClosed": False}
    t = Timeline(Countdown(snapshot.countdown, snapshot.phase), snapshot.palette,
                 snapshot.irq)
    events = []

    def emit(site, operation, value=None):
        events.append({"irq": t.irq_offset, "site": site,
                       "operation": operation, "value": value})

    emit(0x50e8, "AH2", 20)
    t.P(bytes(48), 4)  # changed step T1 then T4; final unchanged step still T1
    emit(0x5104, "far-return-stub-call", 0x8982)
    emit(0x5109, "enter-common-cleanup", 0x8947)
    t.P(bytes(48), 1)  # 8949/4fe2 final unchanged step, NOT a zero-time test
    for site, target in CALLS:
        if 0x894e <= site < 0x896f:
            emit(site, "opaque-call", target)
    emit(0x896f, "AH2", 20)
    emit(0x8974, "segment-restore-call", 0x1a56)
    emit(0x897c, "opaque-call", 0x30db)
    emit(0x8980, "conditional-foreground-return")
    return {"accepted": True, "events": events, "endIRQ": t.irq_offset,
            "finalPalette": list(t.palette), "finalCountdown": t.timer.value,
            "finalPhase": t.timer.phase,
            "runtimeSkipComplete": False, "oplCleanupClosed": False}


def validate_code(code, identity=True):
    """Addresses are original file offsets; local snapshot excludes MZ 0x200."""
    if identity:
        require(hashlib.sha256(code).hexdigest() == CODE_SHA, "local code SHA256")
    for address, text in ANCHORS.items():
        expected = bytes.fromhex(text)
        require(code[address - 0x200:address - 0x200 + len(expected)] == expected,
                "local anchor %x" % address)
    for start, end, digest in BODIES:
        require(hashlib.sha256(code[start - 0x200:end - 0x200]).hexdigest() == digest,
                "local body %x" % start)
    for site, target in CALLS:
        i = site - 0x200
        require(0 <= i <= len(code) - 3 and code[i] == 0xe8, "near call bounds")
        actual = 0x200 + ((site - 0x200 + 3 + struct.unpack_from("<h", code, i + 1)[0]) & 65535)
        require(actual == target, "local call %x" % site)
    require(code[0x8980 - 0x200] == 0xcb, "common cleanup far return")


def self_test():
    checks = 0

    def check(condition):
        nonlocal checks
        require(condition, "skip timing assertion %d" % checks)
        checks += 1

    # Every normalized byte, including Escape and irrelevant keys, at all helpers.
    for helper in ENTER_SPACE_HELPERS + ESCAPE_HELPERS:
        for al in range(256):
            expected = (helper in ENTER_SPACE_HELPERS and al in (13, 32)) or (helper in ESCAPE_HELPERS and al==27)
            result = cleanup(PollSnapshot(helper, al, 0, 0, 0, bytes(48)))
            check(result["accepted"] == expected)
            check(not result["runtimeSkipComplete"] and not result["oplCleanupClosed"])
            if not expected:
                check(result["events"] == [] and result["endIRQ"] is None)

    # Independent IRQ-by-IRQ oracle, not Timeline/P/Countdown reuse or a copied
    # ceiling formula. Vary all phase bytes, palette maxima and inherited pending.
    for maximum in range(16):
        palette = bytes((i % (maximum + 1)) for i in range(47)) + bytes([maximum])
        for pending in (0, 60, 65535):
            for phase in range(256):
                irq, value, fraction = 37, pending, phase
                requests = [1] + [n for _ in range(maximum) for n in (4, 1)] + [1]
                for n in requests:
                    value = (value + n) % 65536
                    fraction = 0
                    while value:
                        irq += 1
                        fraction += 53
                        if fraction >= 256:
                            fraction -= 256
                            value -= 1
                result = cleanup(PollSnapshot(0x510d, 13, 37, pending, phase, palette))
                check((result["endIRQ"], result["finalCountdown"], result["finalPhase"]) ==
                      (irq, value, fraction))
                check(result["finalPalette"] == [0] * 48)
                ah2 = [e for e in result["events"] if e["operation"] == "AH2"]
                check([(e["site"], e["value"]) for e in ah2] == [(0x50e8, 20), (0x896f, 20)])
                check(ah2[0]["irq"] == 37 and ah2[1]["irq"] == irq)

    # Enter/Space and all three eligible poll helpers share exactly the same path.
    reference = cleanup(PollSnapshot(0x510d, 13, 100, 60, 117, bytes([15]) * 48))
    check(reference["endIRQ"] == 775)  # pending61 needs295;15*(5+20)+final5
    for helper in ENTER_SPACE_HELPERS:
        for al in (13, 32):
            check(cleanup(PollSnapshot(helper, al, 100, 60, 117, bytes([15]) * 48)) == reference)
    for helper in ESCAPE_HELPERS:
        check(cleanup(PollSnapshot(helper, 27, 100, 60, 117, bytes([15]) * 48)) == reference)
        check(not accepts_enter_space(helper,27))
    check(cleanup(PollSnapshot(0x510d, 13, 0, 0, 0, bytes(48)))["endIRQ"] == 10)
    check(cleanup(PollSnapshot(0x510d, 13, 0, 65535, 255, bytes(48)))["endIRQ"] == 5)

    # Both requests retain inherited driver history; never assume a fresh fade.
    for phase in (0, 1, 3, 255):
        for progress in (0, 19, 20, 40, 255):
            state = FadeState(40, phase, progress, 93)
            check(request(state, 20) == FadeState(20, phase, progress, 93))
            check(request(request(state, 20), 20) == FadeState(20, phase, progress, 93))
    for snapshot in (
        PollSnapshot(0x9999, 13, 0, 0, 0, bytes(48)),
        PollSnapshot(0x510d, 256, 0, 0, 0, bytes(48)),
        PollSnapshot(0x510d, 13, -1, 0, 0, bytes(48)),
        PollSnapshot(0x510d, 13, 0, 65536, 0, bytes(48)),
        PollSnapshot(0x510d, 13, 0, 0, 256, bytes(48)),
        PollSnapshot(0x510d, 13, 0, 0, 0, bytes(47)),
        PollSnapshot(0x510d, 13, 0, 0, 0, bytes([16]) * 48),
    ):
        try:
            cleanup(snapshot)
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid snapshot accepted")
    print("PASS conditional skip timing: %d assertions; NO runtime skip/OPL closure" % checks)
    return checks


def audit():
    code = CODE.read_bytes()
    validate_code(code)
    negatives = 0
    for site in tuple(ANCHORS) + tuple(site for site, _ in CALLS):
        changed = bytearray(code)
        changed[site - 0x200] ^= 1
        try:
            validate_code(changed, identity=False)
        except ValueError:
            negatives += 1
        else:
            raise AssertionError("local source mutation accepted: %x" % site)
    checks = self_test()
    cases = []
    for maximum, pending in ((0, 0), (15, 0), (15, 60), (0, 65535)):
        snapshot = PollSnapshot(0x510d, 13, 0, pending, 117, bytes([maximum]) * 48)
        entry = asdict(snapshot)
        entry["palette"] = list(snapshot.palette)
        cases.append({"entry": entry, "result": cleanup(snapshot)})
    report = {
        "kind": "local-source-conditional-foreground-skip-model-NOT-runtime",
        "source": {"path": CODE.relative_to(PROJECT).as_posix(), "sha256": CODE_SHA,
                   "bytes": len(code), "fileAddressMinusSnapshotIndex": 0x200},
        "anchors": ANCHORS, "bodies": BODIES, "calls": CALLS,
        "sourceMutationNegatives": negatives, "assertions": checks,
        "conditions": CONDITIONS, "remaining": REMAINING, "cases": cases,
        "modelSha256": hashlib.sha256(Path(__file__).read_bytes()).hexdigest(),
        "runtimeSkipComplete": False, "oplCleanupClosed": False,
    }
    output = PROJECT / "Builds/OriginalUiEvidence/opening-skip-timing-manifest.json"
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS local skip audit: %d anchors/%d bodies/%d calls/%d mutations; %s" %
          (len(ANCHORS), len(BODIES), len(CALLS), negatives, output.relative_to(PROJECT)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true", help="pure fixtures only; no binary reads or report writes")
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        audit()
