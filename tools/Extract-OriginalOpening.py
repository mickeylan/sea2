"""Static OPEN/OPGRAPH extraction, not execution, emulation or an intro player.

Only two hash-pinned original files are read. No saves, directory scans or
research scripts. Atlas padding/grayscale are diagnostic, not screen geometry.
OPEN uses resource-width history, unlike MAIN's fixed160-group VGA history.
"""
import argparse
from collections import Counter
from importlib.util import module_from_spec, spec_from_file_location
import json
from pathlib import Path
import struct

_spec = spec_from_file_location("opening_palette", Path(__file__).with_name("Extract-OriginalPalette.py"))
palette = module_from_spec(_spec)
_spec.loader.exec_module(palette)
require, sha = palette.require, palette.sha
OPEN_SHA = "5a4da16f21bd1c32f9fb738fd3f1d025629631af81092dfa53061434140b56fc"
GRAPH_SHA = "cfc68c0208eb962b110154d781c8c1672c2151170e5dbee9ade1b36b77ea6ef4"
DS = 0xa2b0  # MZ header0x200 + relocated loader DI0xa0b *16.
CALLBACKS = (0x5548, 0x57ce, 0x607a, 0x634e, 0x67af, 0x6c58,
             0x700c, 0x7440, 0x7881, 0x7c7e, 0x7eb0, 0x8404)
BODIES = (
    (0x13da, 0x1713, "1682c75b6cf3188f4cc4605878a2d20dab377d8d3750f125288ea9a6fc5b0078"),
    (0x524e, 0x52a2, "e9c0192c2514a8394bc3f6aff8df614fa33e09b33e75204bf457defb2150103e"),
    (0x8de3, 0x8e23, "66fb936d0d0511ff9dd90583eb2ec18a81cb61ff8d5bb91c5fea2e6b86b32ff1"),
    (0x4f0d, 0x4fbc, "87b65c94bacdd5dc87855d80912c0ffa2228986522eee0d08395b1a4303d4fca"),
    (0x51d5, 0x520a, "10c67a482938475ce5668815a5622ed4ce256181287766a7780941e9fae03238"),
    (0x5548, 0x57ce, "6bae9f8affe26e3b41ed63d771f5954763ee9311a9ac1421aa81d89cbb99a4a4"),
    (0x8759, 0x8765, "87c6754ba5ad9cc43b9360452c6277cd4905e3c8b51406665c06c2077a991253"),
    (0x4a36, 0x4a5d, "c2b8d3d573cb9b2b629a7e682420d1e71e1d53e3f934ed9c58874dfbf77fb257"),
    (0x32e, 0x3dd, "1d5c891453ccb0e03bd1aa039b9d87170d3f211bc5f88a35ce00c41ccd306865"),
    (0x8681, 0x86e0, "bf7f192b0a0349fe59b4668021a8f5848353ef5095032ab6bd99a70a3f358b66"),
    (0x51b8, 0x524e, "dd3d6cc2f372fb34713cecdfee9ad264098b5d09ef6118645931be6d6865247b"),
    (0x50e4, 0x51b8, "e728bb6f01a79bf543d7a19220a40316de70a1d253cd8b04373f4020df21afde"),
    (0x1a60, 0x1a74, "67993dbe4a945cb3c31b5f6a92b2ae79cc7fdb1828f8561699d951cd8799968a"),
    (0x13c4, 0x13da, "5d1fcd937bb28ac2beed35039e9f1a1f773eb1cc0c0d564e445f5c6cbb085a81"),
)
# Statically inspected direct decoder calls only, not complete display order.
LOADS = (((0, 0x556c), (13, 0x558b)), ((1, 0x5cbf), (2, 0x5cde)),
         ((3, 0x62d6),), ((4, 0x66d5),), ((5, 0x6b79),), ((6, 0x6f2d),),
         ((7, 0x7361),), ((8, 0x77a2),), ((9, 0x7b56),), ((10, 0x7ea3),),
         ((3, 0x7f5e), (11, 0x82c9), (12, 0x82e8)), ())
ANCHORS = {
    0x86ad: "2bf68bded1e3d1e38b879a0b8b979c0b8956fe8946fcff5efc4683fe0c7ce3",
    0x4a49: "50900ee81ed00346fe50900ee808d0",
    0x1a66: "b801f1cd665dcb",
    0x1a6d: "b800f1cd6693cb",
    0x51c0: "3c1b75040ee81cff",
    0x51f5: "3c1b75040ee8e7fe",
    0x522d: "3c1b75040ee8affe",
    0x5118: "3c0d74043c2075040ee8c0ff",
    0x5154: "3c0d74043c2075040ee884ff",
    0x5193: "3c0d74043c2075040ee845ff",
    0x3153: "8b4606b44ccd21",
}
WAITS = ((0x5647, 120), (0x56af, 120), (0x57b5, 120), (0x57c5, 60))


def near_target(data, site):
    require(0 <= site <= len(data) - 3 and data[site] == 0xe8, "near CALL bounds/opcode")
    displacement = struct.unpack_from("<h", data, site + 1)[0]
    return 0x200 + ((site - 0x200 + 3 + displacement) & 0xffff)


def decode_ls(source, size, dictionary):
    """LS10's bounded literal/distance codec, not a CPU interpreter."""
    require(0 < size <= 65536 and len(dictionary) == 256 and
            len(set(dictionary)) == 256, "LS bounds/dictionary")
    if len(source) == size:
        return bytes(source), len(source) * 8
    bit_offset = 0

    def bit():
        nonlocal bit_offset
        require(bit_offset < len(source) * 8, "truncated LS bitstream")
        value = (source[bit_offset // 8] >> (7 - bit_offset % 8)) & 1
        bit_offset += 1
        return value

    def code():
        prefix = count = 0
        while True:
            value = bit()
            prefix = prefix * 2 + value
            count += 1
            require(count <= 24, "overlong LS code")
            if not value:
                break
        suffix = 0
        for _ in range(count):
            suffix = suffix * 2 + bit()
        return prefix + suffix

    output = bytearray()
    while len(output) < size:
        value = code()
        if value < 256:
            output.append(dictionary[value])
        else:
            distance, length = value - 256, code() + 3
            require(0 < distance <= len(output), "unwritten LS backreference")
            require(len(output) + length <= size, "LS output overrun")
            for _ in range(length):
                output.append(output[-distance])
    consumed = bit_offset
    require(len(source) * 8 - consumed < 8, "excess LS tail")
    while bit_offset < len(source) * 8:
        require(bit() == 0, "nonzero LS padding")
    return bytes(output), consumed


def ls_entries(data):
    require(data[:16] == b"LS10" + bytes(12) and len(data) >= 288, "LS10 header")
    dictionary = data[16:272]
    require(len(set(dictionary)) == 256, "LS dictionary permutation")
    offset, entries = 272, []
    while True:
        require(offset + 4 <= len(data), "unterminated FAT")
        compressed = struct.unpack_from(">I", data, offset)[0]
        if not compressed:
            offset += 4
            break
        require(offset + 12 <= len(data) and len(entries) < 64, "FAT bounds")
        entries.append(struct.unpack_from(">III", data, offset))
        offset += 12
    end = offset
    for compressed, size, position in entries:
        require(position == end and compressed > 0 and 0 < size <= 65536 and
                position + compressed <= len(data), "FAT stream bounds/contiguity")
        end += compressed
    require(bool(entries), "empty FAT")
    return dictionary, entries, offset, end


def subpictures(data):
    require(len(data) >= 4, "subpicture table missing")
    first = struct.unpack_from(">I", data)[0]
    require(4 <= first <= len(data) and first % 4 == 0 and first // 4 <= 256,
            "subpicture table boundary")
    offsets = struct.unpack_from(">%dI" % (first // 4), data)
    require(all(a < b for a, b in zip(offsets, offsets[1:])) and
            offsets[-1] < len(data), "subpicture table order/bounds")
    return [(a, data[a:b]) for a, b in zip(offsets, (*offsets[1:], len(data)))]


def decode_picture(data):
    """OPEN13da..1713: dictionary literals, compact resource-width row history.

    Restricted to the observed four-pixel-aligned resources. No uninitialized
    destination reads, row overruns, partial/trailing streams or fill repairs.
    """
    require(len(data) >= 20, "picture header/dictionary")
    width, height = struct.unpack_from("<HH", data)
    require(0 < width <= 640 and width % 4 == 0 and 0 < height <= 400,
            "picture dimensions outside bounded model")
    dictionary = struct.unpack_from("<8H", data, 4)
    position, stride, groups, stats = 20, width // 4, [], Counter()

    def byte():
        nonlocal position
        require(position < len(data), "truncated picture command")
        value = data[position]
        position += 1
        return value

    for _ in range(height):
        column = 0
        while column < stride:
            command = byte()
            if command & 128:
                length = (command & 15) + 1
                rows_or_groups = ((command >> 4) & 3) + 1
                distance = rows_or_groups * (stride if command & 64 else 1)
                pattern = None
                stats["vertical" if command & 64 else "horizontal"] += 1
            else:
                length, kind = (command & 7) + 1, command & 0x78
                stats["literal_%02x" % kind] += 1
                if not kind:
                    pattern = 0
                elif kind >= 0x40:
                    pattern = dictionary[(kind >> 3) & 7]
                elif kind == 0x38:
                    pattern = (byte() << 8) | byte()
                else:
                    value = byte()
                    low, high = value & 15, value >> 4
                    pattern = {8: value, 16: low | (high << 8), 24: low | (high << 12),
                               32: value << 4, 40: (low << 4) | (high << 12),
                               48: value << 8}[kind]
            require(column + length <= stride, "picture row overrun")
            for _ in range(length):
                if pattern is None:
                    require(distance <= len(groups), "unwritten picture history")
                    value = groups[-distance]
                else:
                    value = pattern
                groups.append(value)
            column += length
    require(position == len(data), "unconsumed picture bytes")
    pixels = bytes(sum((1 << p) if word & (1 << (4 * p + 3 - x)) else 0
                       for p in range(4)) for word in groups for x in range(4))
    return width, height, pixels, dict(stats)


def self_test():
    checks = 0
    dictionary = (15, 240, 3840, 61440, 65535, 0x8421, 0x1248, 0xaaaa)
    def image(w, h, commands):
        return struct.pack("<HH8H", w, h, *dictionary) + commands
    def vector(word):
        return bytes(sum(1 << p for p in range(4) if word & (1 << (4 * p + 3 - x)))
                     for x in range(4))
    for index, word in enumerate(dictionary):
        require(decode_picture(image(4, 1, bytes([0x40 + 8 * index])))[2] == vector(word),
                "dictionary selection")
        checks += 1
    for kind, (low_plane, high_plane) in zip(range(8, 56, 8),
            ((0, 1), (0, 2), (0, 3), (1, 2), (1, 3), (2, 3))):
        for value in range(256):
            expected = bytes(((1 << low_plane) if value & (8 >> x) else 0) |
                             ((1 << high_plane) if value & (128 >> x) else 0) for x in range(4))
            require(decode_picture(image(4, 1, bytes([kind, value])))[2] == expected,
                    "literal plane-pair")
            checks += 1
    require(decode_picture(image(4, 1, bytes.fromhex("38 84 21")))[2] == vector(0x8421),
            "full word endian")
    checks += 1
    for distance in range(1, 5):
        require(decode_picture(image(32, 1, bytes([0x44, 0x82 + 16 * (distance - 1)])))[2]
                == bytes([1] * 32), "horizontal overlap")
        for width in (4, 8, 16, 640):
            row = bytes([0x40]) * (width // 4)
            # One-group copies deliberately expose a wrong fixed160 stride.
            commands = row * distance + bytes([0xc0 + 16 * (distance - 1)]) * (width // 4)
            require(decode_picture(image(width, distance + 1, commands))[2] ==
                    bytes([1] * width * (distance + 1)), "resource-width vertical stride")
            checks += 1
        checks += 1
    require(decode_picture(image(16, 1, bytes([0x40, 0x48, 0x91])))[2] ==
            bytes([1] * 4 + [2] * 4 + [1] * 4 + [2] * 4), "nonconstant history")
    checks += 1
    ls_dictionary = bytes(range(256))
    for source, size, expected in ((b"\0", 2, b"\0\0"), (b"\x12\x34", 2, b"\x12\x34"),
                                   (bytes.fromhex("7f80c0"), 4, bytes([1] * 4))):
        require(decode_ls(source, size, ls_dictionary)[0] == expected, "LS literal/raw/overlap")
        checks += 1
    valid = struct.pack(">II", 8, 29) + image(4, 1, b"\0") + image(4, 1, b"\0")
    require(len(subpictures(valid)) == 2, "big endian subpicture offsets")
    checks += 1
    fat_header = b"LS10" + bytes(12) + ls_dictionary
    fat = fat_header + struct.pack(">IIII", 2, 2, 288, 0) + b"ab" + b"unclassified"
    require(ls_entries(fat)[1:] == ([(2, 2, 288)], 288, 290), "valid FAT/tail preserved")
    require(decode_ls(b"\0", 2, ls_dictionary[::-1])[0] == b"\xff\xff", "LS dictionary permutation")
    call = bytearray(0x10201)
    call[0x101fe:] = bytes.fromhex("e8ffff")
    require(near_target(call, 0x101fe) == 0x200, "CS-relative16bit call wrap")
    checks += 3
    bad_actions = [lambda b=b: decode_picture(b) for b in
        (b"", image(3, 1, b"\0"), image(4, 1, b""), image(4, 1, b"\x80"),
         image(4, 1, b"\xc0"), image(4, 1, b"\x01"), image(4, 1, b"\x38\0"),
         image(4, 1, b"\0\0"))]
    bad_actions += [lambda: decode_ls(b"\x01", 2, ls_dictionary),
                    lambda: decode_ls(b"\0\0", 3, ls_dictionary),
                    lambda: decode_ls(b"\xff", 2, ls_dictionary),
                    lambda: decode_ls(bytes.fromhex("fe02"), 3, ls_dictionary),
                    lambda: subpictures(struct.pack(">III", 8, 8, 0)),
                    lambda: subpictures(struct.pack(">I", 7)),
                    lambda: ls_entries(b"LS10" + bytes(284)),
                    lambda: ls_entries(fat_header + struct.pack(">IIII", 2, 2, 287, 0) + b"ab"),
                    lambda: ls_entries(fat_header + struct.pack(">IIII", 2, 2, 289, 0) + b"abc"),
                    lambda: ls_entries(fat_header + struct.pack(">IIII", 3, 2, 288, 0) + b"ab"),
                    lambda: decode_ls(b"\0", 2, bytes(256)),
                    lambda: near_target(b"\xe8\0", 0),
                    lambda: near_target(b"\x90\0\0", 0)]
    for action in bad_actions:
        try:
            action()
        except ValueError:
            checks += 1
        else:
            raise AssertionError("invalid opening stream accepted")
    print("PASS opening self-test: %d assertions" % checks)


def extract(root, output):
    source = (root / "OPEN.EXE").read_bytes()
    graph = (root / "OPGRAPH.LZW").read_bytes()
    require(sha(source) == OPEN_SHA and sha(graph) == GRAPH_SHA, "original identity mismatch")
    require(source[:2] == b"MZ" and struct.unpack_from("<H", source, 8)[0] * 16 == 0x200,
            "OPEN MZ header")
    reloc_count, reloc_start = struct.unpack_from("<H", source, 6)[0], struct.unpack_from("<H", source, 24)[0]
    relocations = {0x200 + s * 16 + o for o, s in
                   struct.iter_unpack("<HH", source[reloc_start:reloc_start + 4 * reloc_count])}
    require(0x2f2c in relocations and source[0x2f2b:0x2f2e] == bytes.fromhex("bf0b0a"),
            "relocated loader data segment")
    require(source[DS + 0x5e:DS + 0x5e + 14] == b"C:OPGRAPH.LZW\0", "OPGRAPH DS reference")
    for start, end, digest in BODIES:
        require(sha(source[start:end]) == digest, "OPEN body mismatch: %x" % start)
    for address, text in ANCHORS.items():
        expected = bytes.fromhex(text)
        require(source[address:address + len(expected)] == expected, "control anchor: %x" % address)
    for address, count in WAITS:
        require(source[address:address + 4] == b"\xb8" + struct.pack("<H", count) + b"\x0e" and
                near_target(source, address + 4) == 0x51d5, "explicit wait argument")
    for site, target in ((0x5104, 0x8982), (0x5109, 0x8947), (0x897c, 0x30db)):
        require(near_target(source, site) == target, "skip process-exit path")
    callbacks = []
    for i, expected in enumerate(CALLBACKS):
        address = DS + 0xb9a + 4 * i
        offset, segment = struct.unpack_from("<HH", source, address)
        require(address + 2 in relocations and 0x200 + segment * 16 + offset == expected,
                "relocated opening callback table")
        loads = []
        for record, site in LOADS[i]:
            require(near_target(source, site) == 0x8de3, "direct decoder target")
            if record == 0:
                require(source[0x5553:0x555b] == bytes.fromhex("2bc05050b9680351"),
                        "zero record argument")
            else:
                require(source[site - 25:site - 21] == b"\xb9" + struct.pack("<H", record) + b"\x51",
                        "explicit FAT record argument")
            loads.append({"record": record, "callFileOffset": site})
        callbacks.append({"index": i, "fileOffset": expected, "tableFileOffset": address,
                          "directLoads": loads})
    dictionary, entries, fat_end, compressed_end = ls_entries(graph)
    require(len(entries) == 14 and fat_end == 444 and compressed_end == 442985, "pinned LS10 FAT")
    # Validate/decode everything before replacing any evidence artifact.
    artifacts = {}
    records, total = [], 0
    diagnostic_dac = [(i * 4,) * 3 for i in range(16)]
    for record, (compressed, size, offset) in enumerate(entries):
        decoded, consumed = decode_ls(graph[offset:offset + compressed], size, dictionary)
        pictures, sheet_rows, first_pixels = [], [], None
        for index, (position, packet) in enumerate(subpictures(decoded)):
            width, height, pixels, stats = decode_picture(packet)
            pictures.append({"index": index, "offset": position, "bytes": len(packet),
                             "width": width, "height": height, "indexSha256": sha(pixels),
                             "packetSha256": sha(packet), "commands": stats})
            # Artificial16-row gap and640-wide pad; never a reconstructed screen.
            sheet_rows.extend([bytes(640)] * 16)
            sheet_rows.extend(pixels[y * width:(y + 1) * width] + bytes(640 - width)
                              for y in range(height))
            if first_pixels is None:
                first_pixels = width, height, pixels
            total += 1
        atlas = palette.indexed_png(640, len(sheet_rows), b"".join(sheet_rows), diagnostic_dac,
                                    "OPENING ARTIFICIAL GRAYSCALE ATLAS")
        name = "opening-%02d-GRAYSCALE-ATLAS.png" % record
        artifacts[name] = atlas
        if record == 0:
            w, h, pixels = first_pixels
            conditional = palette.indexed_png(w, h, pixels,
                palette.table_to_dac(source[DS + 0x2a6:DS + 0x2d6]), "OPEN DS2a6 NORMAL TARGET ONLY")
            artifacts["opening-logo-STATIC-NORMAL.png"] = conditional
        records.append({"index": record, "offset": offset, "compressedBytes": compressed,
                        "decodedBytes": size, "decodedSha256": sha(decoded),
                        "consumedBits": consumed, "paddingBits": compressed * 8 - consumed,
                        "atlas": name, "atlasSha256": sha(atlas), "pictures": pictures})
    require(total == 107, "pinned subpicture count")
    tail = graph[compressed_end:]
    report = {"kind": "static-source-extraction-not-player", "sourceSha256": OPEN_SHA,
              "graphSha256": GRAPH_SHA, "dataSegmentFileBase": DS,
              "bodyChecks": [{"start": a, "end": b, "sha256": c} for a, b, c in BODIES],
              "controlAnchors": [{"fileOffset": a, "hex": h} for a, h in ANCHORS.items()],
              "callbacks": callbacks, "callbackDispatchFileOffset": 0x86c3,
              "logoSha256": sha(artifacts["opening-logo-STATIC-NORMAL.png"]),
              "fatEnd": fat_end, "records": records,
              "pictures": total, "tailBytes": len(tail), "tailSha256": sha(tail),
              "historyStride": "OPEN (width+3)//4; bounded aligned widths; NOT MAIN160",
              "paletteScope": "Atlas grayscale is artificial. Logo uses conditional DS2a6 NORMAL fade target only.",
              "timingScope": "4a46 reads INT66 F100, adds requested count, writes F101. This two-source extraction does not audit the driver; see Trace-OriginalOpeningLogo.py for pinned FMDRV ratios, not absolute runtime seconds.",
              "skipScope": "51d5/51b8/520a compare Escape;510d/5131/516d compare Enter/Space;shared50e4 cleanup exits OPEN,not only one callback. Not any-key.",
              "firstCallbackWaitExamples": {"helper": "51d5", "requests": [120, 120, 120, 60],
                                            "scope": "Explicit waits only,not full duration."},
              "limits": ["Callback index is not a FAT index; callbacks can load multiple records.",
                         "No assembled opening animation, sprite masks, screen placement or interpolation implemented.",
                         "No music scene binding/audio playback or original-runtime verification.",
                         "Unlisted tail is hashed but unclassified, not decoded or attached as a scene."]}
    output.mkdir(parents=True, exist_ok=True)
    for name, content in artifacts.items():
        (output / name).write_bytes(content)
    (output / "opening-manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS opening static extraction: 2 sources, %d bodies, 11 control anchors, 12 relocated callbacks, 15 direct loads, 14 records, %d pictures; tail=%d unclassified" %
          (len(BODIES), total, len(tail)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    if args.self_test:
        self_test()
    else:
        extract(args.root, args.output)
