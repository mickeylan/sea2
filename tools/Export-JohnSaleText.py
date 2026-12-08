"""Image24CEA title/format only; fixed MAIN + 1.PAT read-only, no execution."""
from pathlib import Path
import hashlib
import importlib.util
import struct
s = importlib.util.spec_from_file_location('facility', Path(__file__).with_name('Facility1Resources.py'))
f = importlib.util.module_from_spec(s)
s.loader.exec_module(f)
root = Path('F:/test/DHH2')
main = (root / 'MAIN.EXE').read_bytes()
assert hashlib.sha256(main).hexdigest() == '16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806'
font = (root / '1.PAT').read_bytes()
assert hashlib.sha256(font).hexdigest() == 'c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c'
ds = main[0x3d350:]
def nul(at):
    return ds[at:ds.index(0, at)]
header, fmt = nul(0xae79), nul(0xae96)
assert header.hex() == '1b43369d4e98c1947420202020a974a434a1d72020a6a39ba91b4330'
assert fmt == b'%10s   %5d %5d'
codes = f.codes_in(header)
bank = b'S2JSALE1' + struct.pack('<HH', len(header), len(fmt)) + header + fmt + struct.pack('<H', len(codes))
for code in sorted(codes):
    at = f.font_offset(f.font_slot(code))
    glyph = font[at:at+28]
    assert len(glyph) == 28
    bank += struct.pack('<H', code) + glyph
# Independent round-trip bounds and exact payload count before writing.
assert len(bank) == 14 + len(header) + len(fmt) + 30 * len(codes)
assert bank[:8] == b'S2JSALE1'
Path('Assets/StreamingAssets/OriginalCity/john-sale-text.bytes').write_bytes(bank)
print(f'PASS fixed MAIN title+format/1.PAT {len(codes)} glyphs/{len(bank)}bytes SHA256={hashlib.sha256(bank).hexdigest()}; no gameplay or source execution')
