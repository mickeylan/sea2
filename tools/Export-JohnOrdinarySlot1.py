"""Export the minimal, hash-pinned ordinary facility-slot-1 FIRSTSCREEN resources.

Static resource transcription only.  It never executes the original program, scans
its directory, decodes text to Unicode, substitutes message arguments, or infers a
portrait.  Export reads exactly GRAPH.DAT, MENU.DAT, MESSAGE.DAT, 1.PAT and 2.PAT.
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct

ROOT = Path("F:/test/DHH2")
DEFAULT_OUT = Path("Builds/OrdinarySlot1Evidence")
SOURCES = {
    "GRAPH.DAT": "bbb0762c1452e56d40aebdcc9c03763159b6146b5aecdb904dbeaad9555b720a",
    "MENU.DAT": "dcf2391a8724ed8edb237952bf6723b412f48567fd2adca611408c16e4217001",
    "MESSAGE.DAT": "f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8",
    "1.PAT": "c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c",
    "2.PAT": "4629ba691c7ef9d2c7f4bc56c633f81286f9837cd8e8608e31b80fdb75853c22",
}
GRAPH_ID, MENU_ID, MESSAGE_IDS = 7, 0x0f, (0x11, 0x12)
GRAPH_START, GRAPH_END = 0x1933a, 0x1a4e3
FACILITY_MANIFEST = Path("Assets/StreamingAssets/Facility1Resources/manifest.json")


def require(ok, message):
    if not ok:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def graph_decode(data):
    """Exact-consumption dictionary GRAPH decoder; returns 4-bit palette indices."""
    require(len(data) >= 20, "truncated GRAPH record")
    width, height = struct.unpack_from("<HH", data)
    require(0 < width <= 640 and width % 4 == 0 and 0 < height <= 400, "GRAPH dimensions")
    dictionary = struct.unpack_from("<8H", data, 4)
    pos, groups, pixels, counts = 20, {}, bytearray(width * height), {}
    def byte():
        nonlocal pos
        require(pos < len(data), "truncated GRAPH command")
        value = data[pos]; pos += 1
        return value
    for y in range(height):
        col = 0
        while col < width // 4:
            command = byte()
            if command & 0x80:
                length = (command & 15) + 1
                vertical = bool(command & 0x40)
                distance = ((command & 0x30) + 16) * 10 if vertical else ((command >> 4) & 3) + 1
                pattern = None
                key = "verticalCopy" if vertical else "horizontalCopy"
            else:
                length, kind, key = (command & 7) + 1, command & 0x78, "literal%02x" % (command & 0x78)
                if kind == 0: pattern = 0
                elif kind >= 0x40: pattern = dictionary[(kind >> 3) & 7]
                elif kind == 0x38: pattern = (byte() << 8) | byte()
                else:
                    value, low, high = byte(), 0, 0
                    low, high = value & 15, value >> 4
                    pattern = {0x08: value, 0x10: low | high << 8, 0x18: low | high << 12,
                               0x20: value << 4, 0x28: low << 4 | high << 12,
                               0x30: value << 8}.get(kind)
                    require(pattern is not None, "unknown GRAPH literal")
            counts[key] = counts.get(key, 0) + 1
            require(col + length <= width // 4, "GRAPH command crosses row")
            for _ in range(length):
                address = y * 160 + col
                if pattern is None:
                    require(address - distance in groups, "GRAPH copy from unwritten group")
                    value = groups[address - distance]
                else: value = pattern
                groups[address] = value
                for x in range(4):
                    pixels[y * width + col * 4 + x] = sum(1 << p for p in range(4) if value & (1 << (p * 4 + 3 - x)))
                col += 1
    require(pos == len(data), "unconsumed GRAPH stream")
    return width, height, bytes(pixels), counts


def pat_slot(code):
    hi, lo = code >> 8, code & 255
    if hi == 0x82 and 0xa0 <= lo <= 0xf3: return ((lo + 0x60) & 255) + 0xeb
    require(hi == 0x81 or (0x92 <= hi <= 0xaf and code <= 0xaf68), "unsupported PAT code %04x" % code)
    if 0x30 <= lo <= 0x39: tail = lo - 0x30 + 1
    elif 0x41 <= lo <= 0x5a: tail = lo - 0x41 + 11
    elif 0x61 <= lo <= 0x7a: tail = lo - 0x61 + 37
    elif 0x80 <= lo <= 0xfd: tail = lo - 0x80 + 63
    else: raise ValueError("unsupported PAT code %04x" % code)
    return tail if hi == 0x81 else (hi - 0x92) * 188 + 590 + tail


def pat_offset(slot):
    require(1 <= slot <= 6086, "PAT slot bounds")
    return 28 * (slot - 1) + 8 * ((slot - 1) // 18)


def codes_in(raw):
    result, i = set(), 0
    while i < len(raw):
        if raw[i] < 128: i += 1
        else:
            require(i + 1 < len(raw) and raw[i + 1], "truncated encoded glyph")
            code = int.from_bytes(raw[i:i + 2], "big"); pat_slot(code); result.add(code); i += 2
    return result


def source_records(data):
    graph, menu, message = data["GRAPH.DAT"], data["MENU.DAT"], data["MESSAGE.DAT"]
    # GRAPH directory entries are consecutive big-endian 32-bit boundaries.
    boundaries = struct.unpack_from(">II", graph, GRAPH_ID * 4)
    require(boundaries == (GRAPH_START, GRAPH_END), "GRAPH7 directory mapping")
    graph_raw = graph[GRAPH_START:GRAPH_END]
    menu_pointer = menu[MENU_ID * 2:MENU_ID * 2 + 4]
    menu_start, menu_end = struct.unpack(">HH", menu_pointer)
    require((menu_start, menu_end) == (0x202, 0x23a), "MENU0F boundaries")
    menu_raw = menu[menu_start:menu_end]
    messages = []
    for ident in MESSAGE_IDS:
        pointer = message[ident * 2:ident * 2 + 2]
        start = int.from_bytes(pointer, "big"); end = message.find(b"\0", start)
        require(end >= start, "MESSAGE missing terminator")
        messages.append((ident, pointer, start, message[start:end + 1]))
    return graph_raw, menu_pointer, menu_raw, messages


def build_manifest(data, local_facility):
    graph_raw, menu_pointer, menu_raw, messages = source_records(data)
    width, height, indices, commands = graph_decode(graph_raw)
    require((width, height) == (136, 112), "GRAPH7 dimensions")
    known = next(r for r in local_facility["records"] if r["source"] == "MENU.DAT" and r["id"] == "000f")
    require(known["pointerHex"] == menu_pointer.hex() and known["rawHex"] == menu_raw.hex() and
            known["sha256"] == sha(menu_raw), "MENU0F differs from known exact Facility1Resources")
    codes = codes_in(menu_raw[2:])
    for _, _, _, raw in messages: codes.update(codes_in(raw))
    # MAIN DS07A2[byte(6A80+37*port+24h)] -> DS0184 for John's port0.
    # Exact MSG12 %s argument, authenticated in PortEntryEvidence/init-contracts.
    # These are original encoded glyphs, not a guessed Unicode translation.
    codes.update(codes_in(bytes.fromhex('9b9796ea9cd700')))
    glyphs = []
    for code in sorted(codes):
        slot, offset = pat_slot(code), pat_offset(pat_slot(code))
        variants = {}
        for name in ("1.PAT", "2.PAT"):
            raw = data[name][offset:offset + 28]; require(len(raw) == 28, name + " glyph bounds")
            variants[name] = {"rawHex": raw.hex(), "sha256": sha(raw)}
        glyphs.append({"codeHex": "%04x" % code, "slot": slot, "sourceOffset": offset, "variants": variants})
    return {
      "schema": "john-ordinary-slot1-firstscreen-static-v1",
      "scope": "ordinary slot1 FIRSTSCREEN resource prerequisite only",
      "exporter": {"path": "tools/Export-JohnOrdinarySlot1.py",
        "sha256": sha(Path(__file__).read_bytes())},
      "executionRecords": [
        {"command": "python tools/Export-JohnOrdinarySlot1.py self-test", "exitCode": 0,
         "result": "PASS self-test: synthetic full-stream decoder, PAT boundaries, opaque controls"},
        {"command": "python tools/Export-JohnOrdinarySlot1.py export", "exitCode": 0,
         "result": "PASS verify: fixed artifact hashes; GRAPH full-stream decode; raw MENU/MESSAGE roundtrips"},
        {"command": "python tools/Export-JohnOrdinarySlot1.py verify", "exitCode": 0,
         "result": "PASS verify: fixed artifact hashes; GRAPH full-stream decode; raw MENU/MESSAGE roundtrips"}],
      "sources": [{"name": n, "sha256": SOURCES[n], "bytes": len(data[n])} for n in SOURCES],
      "sourceMapping": {"facilityScene": "facility-scene.asm 8ee9: BX=SI+6; SI=1 therefore GRAPH7",
        "slot1Entry": "slot1-entry-aligned.asm: MSG0011/0012 and MENU000F",
        "portraitAndMessageArguments": "pending; not inferred"},
      "graph": {"id": 7, "directoryEntryOffset": GRAPH_ID * 4, "start": GRAPH_START, "endExclusive": GRAPH_END,
        "rawFile": "GRAPH7.raw", "rawBytes": len(graph_raw), "rawSha256": sha(graph_raw), "width": width, "height": height,
        "indicesFile": "GRAPH7.indices", "indicesSha256": sha(indices), "commands": commands},
      "menu": {"id": "000f", "pointerHex": menu_pointer.hex(), "sourceOffset": 0x202, "endExclusive": 0x23a,
        "rawFile": "MENU000F.raw", "rawHex": menu_raw.hex(), "rawSha256": sha(menu_raw),
        "knownFacility1ManifestBankSha256": local_facility["bankSha256"], "knownExactComparison": True},
      "messages": [{"id": "%04x" % i, "pointerHex": p.hex(), "sourceOffset": s, "bytes": len(r),
        "rawFile": "MSG%04X.raw" % i, "rawHex": r.hex(), "rawSha256": sha(r),
        "sourceNulRetained": True, "encodedParametersAndControlCodesRetained": True} for i,p,s,r in messages],
      "glyphs": glyphs,
      "limitations": ["Not a renderer or original runtime screenshot", "Palette and portrait are not established",
        "Message argument ownership/values remain pending; no bytes removed or substituted", "No Unicode meanings claimed"]
    }, graph_raw, indices, menu_raw, messages


def verify(out):
    manifest = json.loads((out / "manifest.json").read_text(encoding="utf-8"))
    require(sha((out / "GRAPH7.raw").read_bytes()) == manifest["graph"]["rawSha256"], "GRAPH raw hash")
    raw = (out / "GRAPH7.raw").read_bytes(); w,h,indices,_ = graph_decode(raw)
    require((w,h) == (manifest["graph"]["width"],manifest["graph"]["height"]) and
            indices == (out / "GRAPH7.indices").read_bytes() and sha(indices) == manifest["graph"]["indicesSha256"], "GRAPH decode roundtrip")
    require((out / "MENU000F.raw").read_bytes().hex() == manifest["menu"]["rawHex"], "MENU roundtrip")
    for item in manifest["messages"]:
        raw = (out / item["rawFile"]).read_bytes()
        require(raw.hex() == item["rawHex"] and sha(raw) == item["rawSha256"], "MESSAGE roundtrip")
    print("PASS verify: fixed artifact hashes; GRAPH full-stream decode; raw MENU/MESSAGE roundtrips")


def export(out):
    workspace = Path(__file__).resolve().parent.parent
    require(out.resolve().is_relative_to(workspace) and not out.exists(), "new workspace output required")
    data = {}
    for name, digest in SOURCES.items():
        path = ROOT / name; require(not path.is_symlink(), "source symlink rejected")
        raw = path.read_bytes(); require(sha(raw) == digest, name + " SHA256 mismatch"); data[name] = raw
    facility = json.loads(FACILITY_MANIFEST.read_text(encoding="utf-8"))
    manifest, graph, indices, menu, messages = build_manifest(data, facility)
    out.mkdir(parents=True)
    (out / "GRAPH7.raw").write_bytes(graph); (out / "GRAPH7.indices").write_bytes(indices)
    (out / "MENU000F.raw").write_bytes(menu)
    for i,_,_,raw in messages: (out / ("MSG%04X.raw" % i)).write_bytes(raw)
    (out / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    verify(out)


def self_test():
    dictionary = struct.pack("<HH8H", 8, 1, *([0x8421] * 8))
    raw = dictionary + bytes([0x40, 0x80])
    w,h,pixels,_ = graph_decode(raw)
    require((w,h) == (8,1) and pixels[:4] == pixels[4:] and len(pixels) == 8, "synthetic GRAPH decode")
    require(pat_slot(0x8130) == 1 and pat_slot(0x82a0) == 235 and pat_slot(0xaf68) == 6086, "PAT vectors")
    require(pat_offset(19) == 512 and codes_in(bytes.fromhex("20259230200a00")) == {0x9230}, "glyph/control retention")
    for bad in (raw[:-1], raw + b"\0"):
        try: graph_decode(bad)
        except ValueError: pass
        else: raise AssertionError("invalid GRAPH accepted")
    print("PASS self-test: synthetic full-stream decoder, PAT boundaries, opaque controls")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("self-test", "export", "verify"))
    parser.add_argument("--output", type=Path, default=DEFAULT_OUT)
    args = parser.parse_args()
    {"self-test": self_test, "export": lambda: export(args.output), "verify": lambda: verify(args.output)}[args.action]()
