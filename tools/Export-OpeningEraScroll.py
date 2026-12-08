"""Source-authenticated cb1 57ce..58e1 fixture, NOT remaining intro.
Static fixed OPEN/OPGRAPH reads only. No execution, saves or research scripts.
"""
import hashlib
import importlib.util
import json
from pathlib import Path
import struct
import OpeningSceneTiming as timing


def load(name):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(name + '.py'))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def main():
    extract = load('Extract-OriginalOpening')
    source = Path('F:/test/DHH2/OPEN.EXE').read_bytes()
    graph = Path('F:/test/DHH2/OPGRAPH.LZW').read_bytes()
    sha = lambda data: hashlib.sha256(data).hexdigest()
    assert sha(source) == extract.OPEN_SHA and sha(graph) == extract.GRAPH_SHA
    assert source[0x49d:0x49d+10] == bytes.fromhex('d202450349034d038203')
    assert source[0x2d1d:0x2d21] == bytes.fromhex('b703b300')  # ONLY three planes
    assert source[0x2d35:0x2d3b] == bytes.fromhex('fec3fecf75e7')
    assert source[0x2d48:0x2d4f] == bytes.fromhex('3bd67703be0000')
    assert source[0x5895:0x58af] == bytes.fromhex('8bc7b90c01f7e150b8780050b8430050b87c0050b8050050900e')
    assert source[0x58b5:0x58db] == bytes.fromhex('83fe5a73148d1eb601900ee805f58d1eb601900ee8fcf4eb098d1ee601900ee836f60ee832f8')
    dictionary, entries, _, _ = extract.ls_entries(graph)
    compressed, size, offset = entries[0]
    record, _ = extract.decode_ls(graph[offset:offset+compressed], size, dictionary)
    pictures = extract.subpictures(record)
    w, h, background, _ = extract.decode_picture(pictures[4][1])
    sw, sh, strip, _ = extract.decode_picture(pictures[5][1])
    assert (w,h,sw,sh) == (536,128,536,120)
    assert sha(background) == '8d3fc5d73142f739a6b36d5fd5c2119fe164f2bfe6c5664d15edefb3089e3f7d'
    raw = bytearray(640*480)
    for row in range(128):
        raw[(160+row)*640+40:(160+row)*640+576] = background[row*536:(row+1)*536]
    t = timing.Timeline()
    t.A(4); t.W()
    cycle = 0
    events = []
    def add(frame):
        events.append({'irq': t.irq_offset, 'frame': frame, 'palette': t.palette.hex(), 'rawSha256': sha(raw)})
    # Initial palette black at cb1 entry, initial image assembled before A4 drains.
    events.append({'irq': 0, 'frame': -1, 'palette': bytes(48).hex(), 'rawSha256': sha(raw)})
    for frame in range(106):
        t.A(5)
        # Independent planar byte kernel: three VGA write planes with4-byte source stride.
        for row in range(120):
            srcrow = (frame+row) % 120
            for column in range(67):
                for bit in range(8):
                    x = column*8+bit
                    destination = (164+row)*640+40+x
                    pixel = strip[srcrow*536+x]
                    raw[destination] = (raw[destination]&8) | (pixel&7)
        if frame < 90:
            for _ in range(2):
                t.palette,cycle = timing.palette_366_step(t.palette,timing.PALETTES[0x1b6],cycle)
            add(frame)
        else:
            t.palette,_ = timing.palette_step(t.palette,timing.PALETTES[0x1e6])
            add(frame)
            t.T(1)  # 4f0d ALWAYS waits and absorbs pending A5
        t.W()
    binary = bytearray(b'S2ERA001'+struct.pack('<II',len(events),t.irq_offset))
    for event in events:
        binary.extend(struct.pack('<Ii',event['irq'],event['frame']))
        binary.extend(bytes.fromhex(event['palette']))
    out = Path('Builds/OriginalUiEvidence')
    (out/'opening-era-scroll-timeline.bytes').write_bytes(binary)
    report = {'kind':'bounded-cb1-first106frames-threeplane-not-whole-intro',
              'sha256':sha(binary),'length':len(binary),'durationIrqs':t.irq_offset,'events':events,
              'limits':['Cleared-entry raw640x480 span; buffer rows include40, NOT known visible origin.',
                        '2cec writes planes0..2 only; plane3 preserved.',
                        'ZeroCPU/IO noinput conditional timing; ends BEFORE58e1, no invented continuation.']}
    (out/'opening-era-scroll.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
    print('PASS era source anchors/2pinned originals/107events;106threeplane frames;durationIRQ=%d;timelineSHA=%s'%(t.irq_offset,sha(binary)))


if __name__ == '__main__':
    main()
