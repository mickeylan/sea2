"""Build the complete decoded opening picture bank, NOT a scene or animation.

Reads only hash-pinned OPEN.EXE and OPGRAPH.LZW plus existing extraction manifest.
No original execution, saves, research scripts, frame order or palette guesses.
Diagnostic bank stays under Builds until scene contracts are verified.
"""
import argparse
import importlib.util
import json
from pathlib import Path
import struct

_spec = importlib.util.spec_from_file_location("opening_extract", Path(__file__).with_name("Extract-OriginalOpening.py"))
opening = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(opening)
require, sha = opening.require, opening.sha


def parse(bank):
    require(bank[:8] == b"S2OPB001" and len(bank) >= 12, "picture bank header")
    count = struct.unpack_from("<I", bank, 8)[0]
    require(count == 107 and len(bank) >= 12 + 16 * count, "picture bank count/table")
    end = 12 + 16 * count
    result = {}
    for i in range(count):
        record, picture, width, height, offset, length = struct.unpack_from("<HHHHII", bank, 12 + i * 16)
        require(record < 14 and (record, picture) not in result, "picture identity")
        require(0 < width <= 640 and 0 < height <= 480 and length == width * height,
                "picture dimensions")
        require(offset == end and offset + length <= len(bank), "picture payload bounds")
        pixels = bank[offset:offset + length]
        require(max(pixels) <= 15, "palette index bounds")
        result[record, picture] = (width, height, pixels)
        end += length
    require(end == len(bank), "picture bank trailing bytes")
    return result


def export(root, output):
    source = (root / "OPEN.EXE").read_bytes()
    graph = (root / "OPGRAPH.LZW").read_bytes()
    require(sha(source) == opening.OPEN_SHA and sha(graph) == opening.GRAPH_SHA, "original source identities")
    manifest = json.loads((output / "opening-manifest.json").read_text(encoding="utf-8"))
    require(manifest["sourceSha256"] == opening.OPEN_SHA and manifest["graphSha256"] == opening.GRAPH_SHA,
            "extraction source identities")
    dictionary, entries, _, _ = opening.ls_entries(graph)
    require(len(entries) == len(manifest["records"]) == 14, "record count")
    fields, payloads = [], []
    for record, (compressed, size, offset) in enumerate(entries):
        decoded, _ = opening.decode_ls(graph[offset:offset + compressed], size, dictionary)
        expected = manifest["records"][record]
        require(sha(decoded) == expected["decodedSha256"], "decoded record identity")
        pictures = list(opening.subpictures(decoded))
        require(len(pictures) == len(expected["pictures"]), "record picture count")
        for picture, (position, packet) in enumerate(pictures):
            width, height, pixels, _ = opening.decode_picture(packet)
            fact = expected["pictures"][picture]
            require((position, width, height, sha(packet), sha(pixels)) ==
                    (fact["offset"], fact["width"], fact["height"], fact["packetSha256"], fact["indexSha256"]),
                    "extraction picture identity")
            fields.append({"id": "opening.picture.%02d.%02d" % (record, picture),
                           "record": record, "picture": picture, "width": width, "height": height,
                           "length": len(pixels), "sha256": sha(pixels)})
            payloads.append(pixels)
    require(len(fields) == 107, "complete decoded picture count")
    bank = bytearray(b"S2OPB001" + struct.pack("<I", len(fields)))
    offset = 12 + 16 * len(fields)
    for field in fields:
        field["offset"] = offset
        bank.extend(struct.pack("<HHHHII", field["record"], field["picture"], field["width"],
                                field["height"], offset, field["length"]))
        offset += field["length"]
    bank.extend(b"".join(payloads))
    parsed = parse(bank)
    for field, pixels in zip(fields, payloads):
        require(parsed[field["record"], field["picture"]] == (field["width"], field["height"], pixels),
                "bank roundtrip byte identity")
    rejected = 0
    for bad in (bank[:-1], bank + b"\0", b"BADMAGIC" + bank[8:],
                bank[:12] + bytes(16) + bank[28:]):
        try:
            parse(bad)
        except (AssertionError, ValueError):
            rejected += 1
        else:
            raise AssertionError("mutated picture bank accepted")
    require(rejected == 4, "malformed bank rejected")
    report = {"kind": "complete-decoded-picture-bank-not-animation", "format": "S2OPB001",
              "sourceSha256": opening.OPEN_SHA, "graphSha256": opening.GRAPH_SHA,
              "sha256": sha(bank), "length": len(bank), "fields": fields,
              "limits": ["Stable IDs identify resource record/subpicture, NOT scene order.",
                         "No screen coordinates, masks, palettes, text, transitions or timing inferred.",
                         "107 decoded pictures do not establish a complete opening animation.",
                         "Unclassified graph tail excluded; no production asset promotion."]}
    (output / "opening-picture-bank.bytes").write_bytes(bank)
    (output / "opening-picture-bank.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS opening picture bank:14records/107pictures;all extraction hashes and byte roundtrips;4mutations rejected;bytes=%d;SHA=%s;NOT animation" % (len(bank), sha(bank)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    parser.add_argument("--output", type=Path, default=Path("Builds/OriginalUiEvidence"))
    args = parser.parse_args()
    export(args.root, args.output)
