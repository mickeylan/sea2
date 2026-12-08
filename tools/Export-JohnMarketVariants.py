"""MESSAGE17/18/19 market branches, Chinese PAT only. Never reads saves."""
from pathlib import Path
import struct,hashlib,importlib.util
s=importlib.util.spec_from_file_location('font',Path(__file__).with_name('Extract-OriginalSkills.py'));f=importlib.util.module_from_spec(s);s.loader.exec_module(f)
def sha(b):return hashlib.sha256(b).hexdigest()
r=Path('F:/test/DHH2');m=(r/'MESSAGE.DAT').read_bytes();assert sha(m)=='f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8'
p=(r/'1.PAT').read_bytes();assert sha(p)==f.FONT_SHA
expected={0x17:'988e96fa813195b7a1b895598134',0x18:'a6a3a9e3a1b792a6abb48134',0x19:'9f719ab5a6a3ab8593aa93898134'}
b=b'S2JMKV26'+struct.pack('<H',3);codes=set()
for msg,h in sorted(expected.items()):
 a=struct.unpack_from('>H',m,2*msg)[0];raw=m[a:m.index(0,a)];assert raw.hex()==h
 b+=struct.pack('<HH',msg,len(raw))+raw
 codes.update(int.from_bytes(raw[i:i+2],'big') for i in range(0,len(raw),2))
b+=struct.pack('<H',len(codes))
for code in sorted(codes):
 hi,lo=code>>8,code&255
 if hi==0x81:
  slot=lo-0x30+1 if 0x30<=lo<=0x39 else lo-0x80+63
 else:slot=f.number(code)
 at=f.offset(slot);glyph=p[at:at+28];assert len(glyph)==28;b+=struct.pack('<H',code)+glyph
Path('Assets/StreamingAssets/OriginalCity/john-market-variants.bytes').write_bytes(b)
print('PASS 3MESSAGE exactraw/PAT marketvariants bytes='+str(len(b))+' SHA='+sha(b))
