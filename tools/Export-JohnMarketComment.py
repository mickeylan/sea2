"""Bounded current firstgood market52 MESSAGE19/KAO31; static assets only."""
from pathlib import Path
import struct,hashlib,importlib.util
def sha(b):return hashlib.sha256(b).hexdigest()
s=importlib.util.spec_from_file_location('f',Path(__file__).with_name('Extract-OriginalSkills.py'));f=importlib.util.module_from_spec(s);s.loader.exec_module(f)
root=Path('F:/test/DHH2');m=(root/'MESSAGE.DAT').read_bytes();assert sha(m)=='f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8'
a=struct.unpack_from('>H',m,0x19*2)[0];raw=m[a:m.index(0,a)];assert raw.hex()=='9f719ab5a6a3ab8593aa93898134'
ui=Path('Assets/StreamingAssets/OriginalCity/john-slot7-ui.bytes').read_bytes();assert sha(ui)=='f2f9daee7c6865a4eceb78080db4a77482d7b2fb30c20c011043ba492da16bd9'
portrait=ui[8+48+15232+2*5120:8+48+15232+3*5120];assert len(portrait)==5120
font=(root/'1.PAT').read_bytes();assert sha(font)==f.FONT_SHA
codes=sorted(set(int.from_bytes(raw[i:i+2],'big') for i in range(0,len(raw),2)))
bank=b'S2JMKT22'+struct.pack('<H',len(raw))+raw+portrait+struct.pack('<H',len(codes))
for code in codes:
 slot=(code&255)-0x30+1 if code>>8==0x81 else f.number(code)
 at=f.offset(slot);bank+=struct.pack('<H',code)+font[at:at+28]
Path('Assets/StreamingAssets/OriginalCity/john-market-comment.bytes').write_bytes(bank)
print('PASS MESSAGE19 exactraw/KAO31 verifiedportable/7PATglyphs; bankBytes='+str(len(bank))+' SHA='+sha(bank))
