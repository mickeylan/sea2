"""Source MENU2F item4/title and SNR1MES84/current John shipname; no original execution."""
from pathlib import Path
import importlib.util,hashlib,struct
s=importlib.util.spec_from_file_location('f',Path(__file__).with_name('Extract-OriginalSkills.py'));f=importlib.util.module_from_spec(s);s.loader.exec_module(f)
root=Path('F:/test/DHH2');menu=(root/'MENU.DAT').read_bytes();assert hashlib.sha256(menu).hexdigest()=='dcf2391a8724ed8edb237952bf6723b412f48567fd2adca611408c16e4217001'
a,b=struct.unpack_from('>HH',menu,2*0x2f);assert a==0x69c
raw=menu[a:b];assert raw[:2].hex()=='1715';title=raw[2:].split(b'\0')[4];assert title.hex()=='adaf20209ef22020947420202093aa9c85a1d7'
mes=(root/'SNR1.MES').read_bytes();assert hashlib.sha256(mes).hexdigest()=='c6af51a6d4830dee69ce220e1606515bf67d52a8cb9f22578fd0160946233aad'
at=int.from_bytes(mes[0x84*4:0x85*4],'big');name=mes[at:mes.index(0,at)];assert name.hex()=='9bbfa9699e52993782a29381'
font=(root/'1.PAT').read_bytes();assert hashlib.sha256(font).hexdigest()==f.FONT_SHA
codes=set()
for raw in (title,name):
 i=0
 while i<len(raw):
  if raw[i]<128:i+=1
  else:codes.add(int.from_bytes(raw[i:i+2],'big'));i+=2
bank=b'S2JSHT21'+struct.pack('<HH',len(title),len(name))+title+name+struct.pack('<H',len(codes))
for code in sorted(codes):
 hi,lo=code>>8,code&255
 slot=((lo+0x60)&255)+0xeb if hi==0x82 else f.number(code)
 at=f.offset(slot);bank+=struct.pack('<H',code)+font[at:at+28]
Path('Assets/StreamingAssets/OriginalCity/john-shiptable-text.bytes').write_bytes(bank)
print('PASS MENU2F variableNUL item4/original12B MES84shipname/'+str(len(codes))+'PATglyphs/'+str(len(bank))+'bytes SHA='+hashlib.sha256(bank).hexdigest())
