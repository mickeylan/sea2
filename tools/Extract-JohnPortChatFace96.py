"""Bounded, user-approved actor96 generated-face components, never whole KAO.
Exact original7C95/7BB5/7B79/7B0A copy/OR path; resource prerequisite only.
"""
from pathlib import Path
import argparse
import hashlib
import importlib.util
import json

E = Path('Builds/PortEntryEvidence')
R = Path('F:/test/DHH2')
O = E / 'ChatFace96Corrected'


def sha(b):
    return hashlib.sha256(b).hexdigest()


def extract(authorized=False):
    if not authorized:
        raise PermissionError('Explicit --authorized-five-components-3384 required; no original reads performed')
    if O.exists():
        raise FileExistsError('Corrected evidence already exists; verify local outputs instead of rereading KAO')
    prior = E / 'ChatFace96'
    preserved = {name: (prior / name).read_bytes()
                 for name in ('actor96.planes', 'actor96.indices', 'manifest.json')}
    assert sha(preserved['actor96.indices']) == '76acb5f7aa4cfc9412264a5efcbb450860e725bc624bbcf01ff6b3c3a3c1214a'
    bank = Path('Assets/StreamingAssets/OriginalCity/john-port-chat-portraits.bytes').read_bytes()
    assert sha(bank) == '6124adfb1b301d7cf4b35fb03050ae792b227413b12363ebfea79818bcef5cec'
    parts = (E / 'chat-face-source7b0a.bin').read_bytes()
    owner = (E / 'chat-generated-face7bb5.bin').read_bytes()
    assert sha(parts) == '088d812fb1ba6030fc91a0e549a563ce378b53af538a0c7bb9f28db060a720da'
    assert sha(owner) == '1ed79b354526d9c5711be16dd03ee3b9c14c9ef97a32e76766c2918c415acccb'
    # Reuse hash-sealed local code windows; this correction reads only KAO.
    # Reconcile real entry, not the failed exploratory test's invented prologue.
    assert owner[0xe0:0x104] == bytes.fromhex('558bec5052ff771a8a4731250f00b9c060f7e105a27683d2048b5efe0ee800ff8be55dcb')
    template = (E / 'init-DS-template.bin').read_bytes()
    assert len(template) == 32117 and sha(template) == '2c138dd25cff81c44d2c65cf14b841f0cded670e9b240a6a6a704d12c568d43c'
    # Retained template begins at DS0CA4, NOT at DS0000.
    at = 0x12b6 + 50 * 96 - 0x0ca4
    face = int.from_bytes(template[at + 0x1a:at + 0x1c], 'little')
    style = template[at + 0x31] & 15
    assert face == 0xdd04 and style == 1
    base = 0x476a2 + 0x60c0 * style
    # Original7BB5 uses two direct copies then three OR overlays. Source
    #7B79/7B0A seek(base+index*length) via3DA, not LS11 record decoding.
    entries = [
        (base + (face & 7) * 0x318, 0x318, 0, 'copy'),
        (base + 0x18c0 + ((face >> 3) & 7) * 0x468, 0x468, 0x318, 'copy'),
        (base + 0x3c00 + ((face >> 8) & 7) * 0x1b0, 0x1b0, 0x1f8, 'or'),
        (base + 0x4980 + ((face >> 6) & 3) * 0x240, 0x240, 0x2b8, 'or'),
        (base + 0x5280 + ((face >> 11) & 7) * 0x1c8, 0x1c8, 0x438, 'or'),
    ]
    # 7BE0 pushes destination0318 THEN length0468; 7B79 BP+6 is
    # length/stride, BP+8 destination. Historical output used them reversed.
    # Current explicit grant: these five components ONLY, total3384B.
    assert entries == [(320450, 792, 0, 'copy'), (323618, 1128, 792, 'copy'),
                       (334802, 432, 504, 'or'), (336098, 576, 696, 'or'),
                       (339770, 456, 1080, 'or')]
    assert sum(size for _, size, _, _ in entries) == 3384
    planes = bytearray(1920)
    records = []
    components = []
    with (R / 'KAO.LZW').open('rb') as f:
        for offset, size, dest, mode in entries:
            assert 0 < size <= 0x468 and 0 <= dest <= 1920 - size
            f.seek(offset)
            raw = f.read(size)
            assert len(raw) == size
            for i, value in enumerate(raw):
                planes[dest + i] = value if mode == 'copy' else planes[dest + i] | value
            records.append(dict(offset=offset, length=size, destination=dest, mode=mode, sha256=sha(raw)))
            components.append(raw)
    pixels = bytes(sum(((planes[3 * (y * 8 + x // 8) + p] >> (7 - x % 8)) & 1) << p
                       for p in range(3)) for y in range(80) for x in range(64))
    spec = importlib.util.spec_from_file_location('portrait_codec', Path(__file__).with_name('Extract-OriginalPortraits.py'))
    codec = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(codec)
    assert codec.indices(planes) == pixels and len(pixels) == 5120 and max(pixels) <= 7
    O.mkdir(parents=True, exist_ok=False)
    for i, raw in enumerate(components):
        (O / ('component%d.bin' % i)).write_bytes(raw)
    (O / 'prior-port-chat-portraits.bytes').write_bytes(bank)
    (O / 'actor96.planes').write_bytes(planes)
    (O / 'actor96.indices').write_bytes(pixels)
    (O / 'manifest.json').write_text(json.dumps(dict(actor=96, source='initial template, not runtime injection', faceWord=face,
        style=style, reads=records, totalReadBytes=3384,
        preservedSha256={name: sha(raw) for name, raw in preserved.items()},
        priorBankSha256=sha(bank), planesSha256=sha(planes), indicesSha256=sha(pixels),
        limitations='bounded resources only; no conversation or runtime acceptance'), indent=2) + '\n', encoding='utf-8')
    assert (O / 'actor96.indices').read_bytes() == pixels
    assert all((prior / name).read_bytes() == raw for name, raw in preserved.items())
    print('PASS actor96 generated face: sealed local code/5 bounded KAO reads/%d bytes/5120 codec-crosschecked pixels/preserved old outputs/planeSHA=%s/indexSHA=%s; independent component oracle required before packing; no whole bank read or original execution' %
          (sum(r['length'] for r in records), sha(planes), sha(pixels)))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--authorized-five-components-3384', action='store_true',
                        help='Use current explicit actor96-only grant; preserve historical outputs')
    args = parser.parse_args()
    extract(args.authorized_five_components_3384)
