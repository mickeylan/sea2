"""Only live694 player0/rank0 title082A, GRAPH21 (descriptor5892/type5),
and PAT for that title plus already-authenticated default John/captain name.
Never whole originals/hashes, KAO/MES/TRANSIT/saves/cache or original execution.
"""
import ast
from collections import Counter
import hashlib
import json
from pathlib import Path
import struct
from Facility1Resources import codes_in, font_slot, font_offset


def need(ok, message):
    if not ok:
        raise ValueError(message)


def sha(b):
    return hashlib.sha256(b).hexdigest()


def decoder(path, name, scope):
    tree = ast.parse(Path(path).read_text(encoding='utf8'))
    node = next(n for n in tree.body if isinstance(n, ast.FunctionDef) and n.name == name)
    exec(compile(ast.fix_missing_locations(ast.Module(body=[node], type_ignores=[])), path, 'exec'), scope)
    return scope[name]


def main():
    # Exact references established by source5800-5860/595B-59BC and actual694.
    log = Path('Builds/FacilityEntranceValidation/player.log').read_text(encoding='utf8')
    need('JOHN_CREW_LIVE_REFERENCES player=0 rank=0 descriptor=5892 pictureType=5 captain=0 capacity=30' in log, 'Live source reference domain not measured')
    need('FACILITY_ENTRANCE_RESULT pass=True steps=869 frames=120' in log, 'Live reference run incomplete')
    root = Path('F:/test/DHH2')
    with (root/'MAIN.EXE').open('rb') as f:
        f.seek(0x3d350+0x082a)
        title = bytearray()
        for _ in range(9):
            b = f.read(1)
            need(len(b) == 1, 'Rank title extent')
            if b == b'\0':
                break
            title += b
        else:
            raise ValueError('Rank0 title lacks NUL within9B stride')
    # Rank0 is legitimately an empty NUL string at082A. Preserve it;
    # inventing a rank label would change source MSG21 arguments.
    with (root/'GRAPH.DAT').open('rb') as f:
        f.seek(0x21*4)
        pointers = f.read(8)
        need(len(pointers) == 8, 'GRAPH21 pointer extent')
        start, end = struct.unpack('>II', pointers)
        need(0 < start < end and end-start <= 65536, 'GRAPH21 bounded span')
        f.seek(start)
        raw = f.read(end-start)
        need(len(raw) == end-start, 'GRAPH21 truncated span')
    a = decoder('tools/Pack-JohnFacilityEntrances.py', 'graph_decode', dict(struct=struct, require=need))
    b = decoder('tools/Extract-OriginalBackground.py', 'decode_graph', dict(struct=struct, require=need, Counter=Counter))
    w, h, pixels = a(raw)
    iw, ih, independent, stats = b(raw, 'dictionary')
    need((w, h, pixels) == (iw, ih, independent), 'Independent GRAPH21 decoders differ')
    need(w <= 352 and h <= 232 and max(pixels) < 16, '595B picture physical128,200 bounded source domain')
    # Existing authenticated default $n in Pack-JohnFacilityEntrances.py; no new actor extraction.
    name = bytes.fromhex('99fba994')
    codes = sorted(codes_in(bytes(title)) | codes_in(name))
    glyphs = []
    with (root/'1.PAT').open('rb') as f:
        for code in codes:
            at = font_offset(font_slot(code))
            f.seek(at)
            glyph = f.read(28)
            need(len(glyph) == 28, 'Referenced title/name PAT extent')
            glyphs.append((code, at, glyph))
    bank = b'S2CRHPR1'+struct.pack('<HHHH', 0, 0x21, w, h)
    bank += struct.pack('<H', len(title))+title+struct.pack('<H', len(name))+name+pixels
    bank += struct.pack('<H', len(glyphs))+b''.join(struct.pack('<H', c)+g for c, _, g in glyphs)
    prefix = Path('Assets/StreamingAssets/OriginalCity/john-crew-hire-projection')
    need(not prefix.with_suffix('.bytes').exists() and not prefix.with_suffix('.json').exists(), 'Refuse overwrite existing projection')
    prefix.with_suffix('.bytes').write_bytes(bank)
    report = dict(bytes=len(bank), sha256=sha(bank), rankTitle=dict(player=0, rank=0, ds=0x082a, fileOffset=0x3d350+0x082a, bytesThroughNul=len(title)+1, raw=title.hex()), defaultName=name.hex(), graph=dict(id=0x21, pointerOffset=0x21*4, pointers=pointers.hex(), start=start, end=end, rawSha256=sha(raw), width=w, height=h, pixelsSha256=sha(pixels), independentPixels=len(pixels), independentStats=stats), glyphs=[dict(code=c, offset=at, bytes=28, sha256=sha(g)) for c, at, g in glyphs], limits=['Only measured player0/rank0/type5/captain0 and authenticated default John name', 'No live eligibility or DS/RNG mutation', 'Indexed prerequisite NOT595B UI or actual hire certification'])
    prefix.with_suffix('.json').write_text(json.dumps(report, indent=2)+'\n', encoding='utf8')
    print('PASS bounded hire projection '+json.dumps(report))


if __name__ == '__main__':
    main()
