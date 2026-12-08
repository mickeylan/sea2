"""event08 static extraction; no original execution or saves."""
from pathlib import Path
import importlib.util,struct,hashlib
s=importlib.util.spec_from_file_location('ui',Path(__file__).with_name('Export-JohnSlot7Ui.py'));u=importlib.util.module_from_spec(s);s.loader.exec_module(u)
snr=(u.root/'SNR1.DAT').read_bytes();assert u.sha(snr)=='e9ce10639cbb5baf6638311ac0fe678f60f257d675c6bb86b9f0bca3068ffca9'
assert snr[0x5e:0x72].hex()=='ad00012aac050040c001cc0006c80000c7fe0262'
assert snr[0x294:0x296]==bytes.fromhex('f8f2')
at=int.from_bytes(u.mes[:4],'big');raw=u.mes[at:u.mes.index(0,at)]
assert at==0x1260 and len(raw)==51
assert raw.hex()=='8162a5a69b349fa6954281630a246e813198fda4d692e19cc3813192fbaab994b39390813192e19f589dbfa1cf9b3498788134'
comp,size,offset=struct.unpack_from('>III',u.kao,272+6*12);assert (comp,size,offset)==(0x613,0x780,0x35a0)
face=u.portrait_decoder.indices(u.portrait_decoder.decode(u.kao[offset:offset+comp],size,u.kao[16:272]))
codes=sorted(set(u.message_codes(raw,u.default_n,u.default_s)))
bank=b'S2JREV08'+struct.pack('<H',len(raw))+raw+face+struct.pack('<H',len(codes))
for code in codes:
 p=u.font_helper.offset(u.glyph_slot(code));bank+=struct.pack('<H',code)+u.font[p:p+28]
Path('Assets/StreamingAssets/OriginalCity/john-slot7-revisit.bytes').write_bytes(bank)
print('PASS event08 nine literal instructions/51Bmessage/KAO6/glyphs='+str(len(codes))+' SHA='+u.sha(bank))
