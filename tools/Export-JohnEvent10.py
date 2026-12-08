"""Static pinned event10 resources; no original execution."""
from pathlib import Path
import importlib.util,struct
s=importlib.util.spec_from_file_location('u',Path(__file__).with_name('Export-JohnSlot7Ui.py'));u=importlib.util.module_from_spec(s);s.loader.exec_module(u)
snr=(u.root/'SNR1.DAT').read_bytes();assert u.sha(snr)=='e9ce10639cbb5baf6638311ac0fe678f60f257d675c6bb86b9f0bca3068ffca9'
assert snr[0x7a:0x82].hex()=='0f01078e014200f7'
body=snr[0x82:0x129];assert body[-14:].hex()=='dc0006003f1d00342c0101fe0262'
comp,size,offset=struct.unpack_from('>III',u.kao,0x1f4);assert(comp,size,offset)==(0x6e2,0x780,0x8990)
face=u.portrait_decoder.indices(u.portrait_decoder.decode(u.kao[offset:offset+comp],size,u.kao[16:272]))
messages=[];codes=set()
for msg in range(1,18):
 at=int.from_bytes(u.mes[msg*4:msg*4+4],'big');raw=u.mes[at:u.mes.index(0,at)];messages.append((msg,raw));codes.update(u.message_codes(raw,u.default_n,u.default_s))
bank=b'S2JEVT10'+struct.pack('<H',len(body))+body+face
for msg,raw in messages:bank+=struct.pack('<HH',msg,len(raw))+raw
bank+=struct.pack('<H',len(codes))
for code in sorted(codes):
 p=u.font_helper.offset(u.glyph_slot(code));bank+=struct.pack('<H',code)+u.font[p:p+28]
Path('Assets/StreamingAssets/OriginalCity/john-event10.bytes').write_bytes(bank)
print('PASS event10 prefix operandF7/17messages/KAO19/tail; SHA='+u.sha(bank))
