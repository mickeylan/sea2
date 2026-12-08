"""MESSAGE9 original quantity question, static bytes/PAT only."""
from pathlib import Path
import struct,hashlib,importlib.util
s=importlib.util.spec_from_file_location('f',Path(__file__).with_name('Extract-OriginalSkills.py'));f=importlib.util.module_from_spec(s);s.loader.exec_module(f)
r=Path('F:/test/DHH2');m=(r/'MESSAGE.DAT').read_bytes();assert hashlib.sha256(m).hexdigest()=='f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8'
a=struct.unpack_from('>H',m,18)[0];raw=m[a:m.index(0,a)];assert raw.hex()=='9dbfa1b8948a934d8138'
p=(r/'1.PAT').read_bytes();assert hashlib.sha256(p).hexdigest()==f.FONT_SHA
codes=sorted(set(int.from_bytes(raw[i:i+2],'big') for i in range(0,len(raw),2)))
b=b'S2JQPR27'+struct.pack('<H',len(raw))+raw+struct.pack('<H',len(codes))
for code in codes:
 slot=(code&255)-0x30+1 if code>>8==0x81 else f.number(code)
 at=f.offset(slot);b+=struct.pack('<H',code)+p[at:at+28]
Path('Assets/StreamingAssets/OriginalCity/john-quantity-prompt.bytes').write_bytes(b)
print('PASS exactMESSAGE9/5PATglyphs bytes='+str(len(b))+' SHA='+hashlib.sha256(b).hexdigest())
