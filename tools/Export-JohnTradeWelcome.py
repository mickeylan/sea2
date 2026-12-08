"""Read-only fixed original MESSAGE0000 and five original bitmap glyphs."""
from pathlib import Path
import importlib.util, hashlib, struct
s=importlib.util.spec_from_file_location('font',Path(__file__).with_name('Extract-OriginalSkills.py'))
f=importlib.util.module_from_spec(s);s.loader.exec_module(f)
root=Path('F:/test/DHH2')
msg=(root/'MESSAGE.DAT').read_bytes()
assert hashlib.sha256(msg).hexdigest()=='f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8'
a=int.from_bytes(msg[:2],'big');assert a==0x7fc
raw=msg[a:msg.index(0,a)];assert raw.hex()=='ae84986e9452ab368139'
font=(root/'1.PAT').read_bytes();assert hashlib.sha256(font).hexdigest()==f.FONT_SHA
codes=sorted({int.from_bytes(raw[i:i+2],'big') for i in range(0,len(raw),2)})
bank=b'S2JWLC01'+struct.pack('<H',len(raw))+raw+struct.pack('<H',len(codes))
for code in codes:
 # MAIN145da mapping: punctuation8139 is slot10, not a CJK page.
 slot=10 if code==0x8139 else f.number(code)
 at=f.offset(slot);glyph=font[at:at+28];assert len(glyph)==28
 bank+=struct.pack('<H',code)+glyph
out=Path('Assets/StreamingAssets/OriginalCity/john-trade-welcome.bytes');out.write_bytes(bank)
assert len(bank)==172 and len(codes)==5
print('PASS MESSAGE0000 exact original raw10B + 5 glyphs; bank172B SHA='+hashlib.sha256(bank).hexdigest())
