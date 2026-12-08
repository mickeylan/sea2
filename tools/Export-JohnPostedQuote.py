"""Fixed MESSAGE96 and current firstgood name, source bytes/PAT only."""
from pathlib import Path
import struct,hashlib,importlib.util
def sha(b):return hashlib.sha256(b).hexdigest()
s=importlib.util.spec_from_file_location('f',Path(__file__).with_name('Extract-OriginalSkills.py'));f=importlib.util.module_from_spec(s);s.loader.exec_module(f)
r=Path('F:/test/DHH2');m=(r/'MESSAGE.DAT').read_bytes();assert sha(m)=='f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8'
a=struct.unpack_from('>H',m,0x96*2)[0];raw=m[a:m.index(0,a)];assert raw.hex()=='257397faa6a3a9e3996e256497b69876a4db81340a9941a69ca74b8138'
name=bytes.fromhex('9687a5fa98c1');font=(r/'1.PAT').read_bytes();assert sha(font)==f.FONT_SHA
codes=set();i=0
while i<len(raw):
 if raw[i]<128:i+=1
 else:codes.add(int.from_bytes(raw[i:i+2],'big'));i+=2
codes.update(int.from_bytes(name[i:i+2],'big') for i in range(0,len(name),2))
bank=b'S2JQTE23'+struct.pack('<HH',len(raw),len(name))+raw+name+struct.pack('<H',len(codes))
for code in sorted(codes):
 slot=(code&255)-0x30+1 if code>>8==0x81 else f.number(code)
 at=f.offset(slot);bank+=struct.pack('<H',code)+font[at:at+28]
Path('Assets/StreamingAssets/OriginalCity/john-posted-quote.bytes').write_bytes(bank)
print('PASS sourceMESSAGE96/raw%sgood%dprice/firstgoodname/PAT; bytes='+str(len(bank))+' SHA='+sha(bank))
