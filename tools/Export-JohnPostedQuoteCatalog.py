"""MESSAGE96 and ten current port0 goods, verified static original bytes only."""
from pathlib import Path
import struct, hashlib, importlib.util
def sha(b): return hashlib.sha256(b).hexdigest()
s=importlib.util.spec_from_file_location('f',Path(__file__).with_name('Extract-OriginalSkills.py'));f=importlib.util.module_from_spec(s);s.loader.exec_module(f)
r=Path('F:/test/DHH2');m=(r/'MESSAGE.DAT').read_bytes();assert sha(m)=='f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8'
a=struct.unpack_from('>H',m,0x96*2)[0];raw=m[a:m.index(0,a)];assert raw.hex()=='257397faa6a3a9e3996e256497b69876a4db81340a9941a69ca74b8138'
main=(r/'MAIN.EXE').read_bytes();assert sha(main)==f.MAIN_SHA;ds=main[0x5200+0x38150:]
font=(r/'1.PAT').read_bytes();assert sha(font)==f.FONT_SHA
names=[]
for good in (11,12,14,15,21,24,25,41,44,16):
 at=int.from_bytes(ds[0x728+2*good:0x72a+2*good],'little');name=ds[at:ds.index(0,at)];assert len(name)%2==0
 names.append((good,name))
assert names[0][1].hex()=='9687a5fa98c1'
codes=set()
for data in [raw]+[name for _,name in names]:
 i=0
 while i<len(data):
  if data[i]<128:i+=1
  else:codes.add(int.from_bytes(data[i:i+2],'big'));i+=2
bank=b'S2JQTC24'+struct.pack('<H',len(raw))+raw+struct.pack('<H',len(names))
for good,name in names:bank+=struct.pack('<HH',good,len(name))+name
bank+=struct.pack('<H',len(codes))
for code in sorted(codes):
 hi,lo=code>>8,code&255
 if hi==0x81:
  if 0x30<=lo<=0x39:slot=lo-0x30+1
  elif 0x41<=lo<=0x5a:slot=lo-0x41+11
  elif 0x61<=lo<=0x7a:slot=lo-0x61+37
  elif lo>=0x80:slot=lo-0x80+63
  else:raise ValueError(hex(code))
 elif hi==0x82 and 0xa0<=lo<=0xf3:slot=((lo+0x60)&255)+0xeb
 else:slot=f.number(code)
 at=f.offset(slot);g=font[at:at+28];assert len(g)==28;bank+=struct.pack('<H',code)+g
Path('Assets/StreamingAssets/OriginalCity/john-posted-quote-catalog.bytes').write_bytes(bank)
print('PASS MESSAGE96/tenMAINnames/PAT glyphs only; bytes='+str(len(bank))+' SHA='+sha(bank))
