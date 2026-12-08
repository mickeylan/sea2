"""Original MESSAGE6/PAT prompt for the bounded direct offer input path."""
from pathlib import Path
import hashlib,struct,importlib.util
s=importlib.util.spec_from_file_location('f',Path(__file__).with_name('Extract-OriginalSkills.py'));f=importlib.util.module_from_spec(s);s.loader.exec_module(f)
r=Path('F:/test/DHH2');m=(r/'MESSAGE.DAT').read_bytes()
assert hashlib.sha256(m).hexdigest()=='f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8'
a=struct.unpack_from('>H',m,12)[0];raw=m[a:m.index(0,a)]
assert raw.hex()=='9677a69c81319532a1e3a6a3948a934d8138'
p=(r/'1.PAT').read_bytes();assert hashlib.sha256(p).hexdigest()==f.FONT_SHA
codes=sorted(set(int.from_bytes(raw[i:i+2],'big') for i in range(0,len(raw),2)))
b=b'S2JHPR31'+struct.pack('<H',len(raw))+raw+struct.pack('<H',len(codes))
for code in codes:
 slot=(code&255)-0x30+1 if code>>8==0x81 else f.number(code)
 at=f.offset(slot);g=p[at:at+28];assert len(g)==28;b+=struct.pack('<H',code)+g
out=Path('Assets/StreamingAssets/OriginalCity/john-haggling-prompt.bytes');out.write_bytes(b)
assert out.read_bytes()==b
print('PASS MESSAGE6 exact18bytes/9PATglyphs/roundtrip bank '+str(len(b))+'B SHA '+hashlib.sha256(b).hexdigest())
