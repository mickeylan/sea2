"""Static, hash-pinned extraction of the next John slot7 UI resource bank."""
from pathlib import Path
import hashlib
import importlib.util
import struct


def load(name):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(name + ".py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def sha(data):
    return hashlib.sha256(data).hexdigest()


def glyph_slot(code):
    """MAIN 145da..1466b character-to-1.PAT slot mapping."""
    hi, lo = code >> 8, code & 0xff
    if hi == 0x82 and 0xa0 <= lo <= 0xf3:
        return ((lo + 0x60) & 0xff) + 0xeb
    if 0x30 <= lo <= 0x39:
        tail = lo - 0x30 + 1
    elif 0x41 <= lo <= 0x5a:
        tail = lo - 0x41 + 11
    elif 0x61 <= lo <= 0x7a:
        tail = lo - 0x61 + 37
    elif 0x80 <= lo:
        tail = lo - 0x80 + 63
    else:
        raise ValueError("unsupported glyph low byte %04x" % code)
    if hi == 0x81:
        return tail
    if 0x92 <= hi <= 0xaf and code <= 0xaf68:
        return (hi - 0x92) * 188 + 590 + tail
    raise ValueError("unsupported glyph code %04x" % code)


def message_codes(raw, default_n, default_s):
    raw = raw.replace(b"$n", default_n).replace(b"$s", default_s)
    result = []
    position = 0
    while position < len(raw):
        if raw[position] == 10:
            position += 1
            continue
        if raw[position] < 0x80 or position + 1 >= len(raw):
            raise ValueError("unhandled message byte at %d" % position)
        result.append(int.from_bytes(raw[position:position + 2], "big"))
        position += 2
    return result


root = Path("F:/test/DHH2")
out = Path("Assets/StreamingAssets/OriginalCity/john-slot7-ui.bytes")
graph_decoder = load("Extract-OriginalBackground")
portrait_decoder = load("Extract-OriginalPortraits")
font_helper = load("Extract-OriginalSkills")

main = (root / "MAIN.EXE").read_bytes()
graph = (root / "GRAPH.DAT").read_bytes()
kao = (root / "KAO.LZW").read_bytes()
mes = (root / "SNR1.MES").read_bytes()
font = (root / "1.PAT").read_bytes()
assert sha(main) == portrait_decoder.MAIN_SHA
assert sha(graph) == "bbb0762c1452e56d40aebdcc9c03763159b6146b5aecdb904dbeaad9555b720a"
assert sha(kao) == "ffd3fb6660f92fef089861aa42bc7c2a4a50370cb27017f3cd2149361580ef87"
assert sha(mes) == "c6af51a6d4830dee69ce220e1606515bf67d52a8cb9f22578fd0160946233aad"
assert sha(font) == font_helper.FONT_SHA

ds = 0x3d350
template1 = main[ds + 0xb82c:ds + 0xb82c + 24]
template2 = main[ds + 0xb844:ds + 0xb844 + 24]
assert len(template1) == len(template2) == 24

width, height, graph_pixels, stats = graph_decoder.decode_graph(
    graph[0x20174:0x20c7c], encoding="dictionary")
assert (width, height) == (136, 112) and len(graph_pixels) == 136 * 112
assert max(graph_pixels) < 16

assert kao[:16] == b"LS11" + bytes(12)
dictionary = kao[16:272]
portraits = []
for record in (0, 18, 31):
    compressed, decoded_size, offset = struct.unpack_from(">III", kao, 272 + record * 12)
    assert decoded_size == 1920 and 0 < compressed <= decoded_size
    assert offset >= 272 + 256 * 12 + 4 and offset + compressed <= len(kao)
    planes = portrait_decoder.decode(kao[offset:offset + compressed], decoded_size, dictionary)
    pixels = portrait_decoder.indices(planes)
    assert len(pixels) == 64 * 80 and max(pixels) < 8
    portraits.append(pixels)

default_n = bytes.fromhex("99fba994")
default_s = bytes.fromhex("97cda474a580")
codes = set()
for message_id in range(0x16, 0x37):
    offset = struct.unpack_from(">I", mes, message_id * 4)[0]
    raw = mes[offset:mes.index(0, offset)]
    codes.update(message_codes(raw, default_n, default_s))
assert len(codes) <= 0xffff

bank = b"S2JSUI01" + template1 + template2 + graph_pixels + b"".join(portraits)
bank += struct.pack("<H", len(codes))
for code in sorted(codes):
    slot = glyph_slot(code)
    glyph_offset = font_helper.offset(slot)
    glyph = font[glyph_offset:glyph_offset + 28]
    assert len(glyph) == 28
    bank += struct.pack("<H", code) + glyph

out.parent.mkdir(parents=True, exist_ok=True)
out.write_bytes(bank)
print("PASS slot7 UI templates2/GRAPH13 136x112/KAO0,18,31/messages16..36/glyphs=%d; bankSHA=%s" %
      (len(codes), sha(bank)))
