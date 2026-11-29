"""FMDRV F4 installation snapshot, NOT sound/OPL synthesis or full music execution.

Caller supplies authenticated 22B patch and explicit channel state. Transcribes
6ae reset, 73e first11 bytes, 9f8 state masks, 9c7->96a/818/79a immediate volume.
No original reads, hardware access, seconds, subsequent modulation or IRQ model.
Registers are (address, byte) pairs in order, NOT all chip/global initialization.
No callback/reentrant state mutation during this bounded handler is assumed.
"""
from dataclasses import dataclass

# FMDRV channel blocks 048c + 2e*n: offsets26/27 in fixed original COM.
OPERATOR_SLOTS = (0, 1, 2, 8, 9, 10)


def byte(value):
    if type(value) is not int or not 0 <= value <= 255:
        raise ValueError("byte state required")
    return value


def effective_volume(volume, offset, global_volume, channel):
    """96a+818 pre-halving value; install_patch applies96a's final SHR1.

    F0 stored volume is7bit, channeloffset is masked7bit.
    """
    if type(channel) is not int or not 0 <= channel < 6:
        raise ValueError("six melodic channels only")
    if not 0 <= byte(volume) <= 127:
        raise ValueError("stored volume must be7bit")
    byte(offset)
    byte(global_volume)
    result = min(127, volume + (offset & 127))
    if channel < 4:
        result = min(127, result + (global_volume - 64 if global_volume >= 128 else global_volume // 2))
    return result


@dataclass(frozen=True)
class PatchSnapshot:
    writes: tuple
    flags: int
    aux_flags: int
    level_cache: tuple
    base_levels: tuple
    patch_extra: int
    pitch_cache: int = 0
    envelope_counters: tuple = (0, 0)


def install_patch(patch, channel, volume=0, offset=0, global_volume=0, flags=1, aux_flags=0):
    patch = bytes(patch)
    if len(patch) != 22:
        raise ValueError("exact22B installation view required")
    effective = effective_volume(volume, offset, global_volume, channel)
    byte(flags)
    byte(aux_flags)
    slot = OPERATOR_SLOTS[channel]
    # 6ae writes even if the old caches already match; no write dedup here.
    writes = [(0xa0 + channel, 0), (0xb0 + channel, 0),
              (0x80 + slot, 15), (0x83 + slot, 15),
              (0x40 + slot, 63), (0x43 + slot, 63)]
    # 73e consumes exactly11B, not the full22B metadata view.
    registers = (0x20 + slot, 0x23 + slot, 0xc0 + channel,
                 0xe0 + slot, 0xe3 + slot, 0x40 + slot, 0x43 + slot,
                 0x60 + slot, 0x63 + slot, 0x80 + slot, 0x83 + slot)
    writes.extend(zip(registers, patch[:11]))
    # 6ae clearsbits5..7/aux6; 9f8 clearsflag2/aux7, thenpatch21 may enable.
    final_flags = flags & 0x1b
    final_aux = aux_flags & 0x3f
    if patch[21] != 0:
        final_flags |= 4
        if final_flags & 8:
            final_aux |= 128
    # 9c7 zeroes14/15, so79a reduces to the computed base level, retaining KSL.
    levels = []
    caches = []
    connection = patch[2] | 2
    for op in range(2):
        raw = patch[5 + op]
        level = min(63, (raw & 63) + (effective // 2 if connection & (1 << op) else 0))
        cached = (raw & 192) | level
        levels.append(level)
        caches.append(cached)
        if cached != raw:  # 79a omits a matching cache; raw73e write still above.
            writes.append((0x40 + slot + op * 3, cached))
    return PatchSnapshot(tuple(writes), final_flags, final_aux, tuple(caches), tuple(levels), patch[11])


def self_test():
    count = 0

    def check(value):
        nonlocal count
        if not value:
            raise AssertionError("patch self-test %d" % count)
        count += 1

    def rejects(call):
        try:
            call()
        except ValueError:
            check(True)
        else:
            check(False)

    # Allbyte offsets/globals against branch-free independent scalar saturation.
    for channel in range(6):
        for global_value in range(256):
            for vol in (0, 1, 63, 126, 127):
                for offset in (0, 1, 63, 127, 128, 255):
                    added = 0 if channel >= 4 else (global_value >> 1 if global_value < 128 else global_value - 64)
                    check(effective_volume(vol, offset, global_value, channel) ==
                          min(127, min(127, vol + offset % 128) + added))
    # Every storedvolume and byte offset; global0 for both sides of channel<4.
    for vol in range(128):
        for offset in range(256):
            check(effective_volume(vol, offset, 0, 0) == min(127, vol + offset % 128))
            check(effective_volume(vol, offset, 0, 4) == min(127, vol + offset % 128))
    # All flags/aux flag pairs, both patch21branches and flags bit3 combinations.
    for flags in range(256):
        for aux in range(256):
            for enabled in (0, 1):
                patch = bytearray(22)
                patch[21] = enabled
                r = install_patch(patch, 3, flags=flags, aux_flags=aux)
                expected_flags = sum((flags & (1 << bit)) for bit in (0, 1, 3, 4)) + 4 * enabled
                expected_aux = aux % 64 + (128 if enabled and flags & 8 else 0)
                check((r.flags, r.aux_flags) == (expected_flags, expected_aux))
    for channel, slot in enumerate(OPERATOR_SLOTS):
        for raw in range(256):
            for connection in (0, 1, 254, 255):
                patch = bytearray(range(22))
                patch[2], patch[5], patch[6] = connection, raw, raw
                r = install_patch(patch, channel, volume=126)
                check(r.writes[:6] == ((160 + channel, 0), (176 + channel, 0),
                      (128 + slot, 15), (131 + slot, 15), (64 + slot, 63), (67 + slot, 63)))
                check(r.writes[6:17] == tuple(zip((32 + slot, 35 + slot, 192 + channel,
                      224 + slot, 227 + slot, 64 + slot, 67 + slot, 96 + slot, 99 + slot,
                      128 + slot, 131 + slot), patch[:11])))
                expected = (raw if connection % 2 == 0 else raw // 64 * 64 + 63, raw // 64 * 64 + 63)
                check(r.level_cache == expected and r.pitch_cache == 0 and r.envelope_counters == (0, 0))
                check(len(r.writes) == 17 + sum(x != raw for x in expected))
                # Caller mutation cannot alter frozen snapshot.
                saved = r.writes
                patch[:] = bytes(22)
                check(r.writes == saved)
    r = install_patch(bytes(22), 0)
    check(len(r.writes) == 17 and r.base_levels == (0, 0))
    rejects(lambda: install_patch(bytes(21), 0))
    rejects(lambda: install_patch(bytes(23), 0))
    for channel in (-1, 6, 1.5, True):
        rejects(lambda: install_patch(bytes(22), channel))
    for value in (-1, 256, 1.5, True):
        rejects(lambda: install_patch(bytes(22), 0, offset=value))
        rejects(lambda: install_patch(bytes(22), 0, flags=value))
        rejects(lambda: install_patch(bytes(22), 0, aux_flags=value))
        rejects(lambda: install_patch(bytes(22), 0, global_volume=value))
    rejects(lambda: install_patch(bytes(22), 0, volume=128))
    print("PASS patch installation self-test:%d assertions;6slots/volume/cache/flags/17to19orderedwrites;NO audio/fullOPL" % count)


if __name__ == "__main__":
    self_test()
