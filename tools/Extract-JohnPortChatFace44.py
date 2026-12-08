"""User-approved bounded KAO44 extraction only; no whole bank read/hash/export.
Actor96 generated face components need separate source reconciliation first.
Never executes originals, touches saves, or changes anything in the source root.
"""
from pathlib import Path
import hashlib
import importlib.util
import json
import struct

ROOT = Path('F:/test/DHH2')
OUT = Path('Builds/PortEntryEvidence/ChatFace44')


def digest(b):
    return hashlib.sha256(b).hexdigest()


def extract():
    spec = importlib.util.spec_from_file_location('portrait_codec', Path(__file__).with_name('Extract-OriginalPortraits.py'))
    codec = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(codec)  # Functions only: do NOT call broad extract().
    codec.self_test()
    reads = []
    with (ROOT / 'KAO.LZW').open('rb') as f:
        def read_at(offset, length, purpose):
            assert offset >= 0 and 0 < length <= 1920
            f.seek(offset)
            raw = f.read(length)
            assert len(raw) == length
            reads.append(dict(offset=offset, length=length, purpose=purpose, sha256=digest(raw)))
            return raw
        header = read_at(0, 16, 'LS11 signature')
        assert header == b'LS11' + bytes(12)
        dictionary = read_at(16, 256, 'required LS11 dictionary')
        entry = read_at(272 + 44 * 12, 12, 'only portrait44 index')
        compressed, size, offset = struct.unpack('>III', entry)
        assert size == 1920 and 0 < compressed <= size and offset >= 272 + 256 * 12 + 4
        payload = read_at(offset, compressed, 'only portrait44 compressed payload')
    planes = codec.decode(payload, size, dictionary)
    pixels = codec.indices(planes)
    assert len(planes) == 1920 and len(pixels) == 5120 and max(pixels) <= 7
    # Independent bitplane raster, rather than just trusting codec.indices().
    expected = bytes(sum(((planes[3 * (y * 8 + x // 8) + p] >> (7 - x % 8)) & 1) << p
                         for p in range(3)) for y in range(80) for x in range(64))
    assert pixels == expected
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / 'portrait44.planes').write_bytes(planes)
    (OUT / 'portrait44.indices').write_bytes(pixels)
    manifest = dict(scope='user-approved portrait44 only; no bank identity claim', reads=reads,
                    planesSha256=digest(planes), indicesSha256=digest(pixels), pixels=5120,
                    limitations='resource prerequisite only, not conversation or generated-face acceptance')
    (OUT / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n', encoding='utf-8')
    assert (OUT / 'portrait44.planes').read_bytes() == planes
    assert (OUT / 'portrait44.indices').read_bytes() == expected
    assert len(reads) == 4 and sum(r['length'] for r in reads) == 284 + compressed
    print('PASS bounded KAO44: 4 reads/%d total bytes/5120 independent pixels/planeSHA=%s/indexSHA=%s; no other portraits or original execution' %
          (284 + compressed, digest(planes), digest(pixels)))


if __name__ == '__main__':
    extract()
