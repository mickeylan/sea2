"""Bounded event11 fixed source extraction only."""
from pathlib import Path
import importlib.util,struct
s=importlib.util.spec_from_file_location('u',Path(__file__).with_name('Export-JohnSlot7Ui.py'));u=importlib.util.module_from_spec(s);s.loader.exec_module(u)
snr=(u.root/'SNR1.DAT').read_bytes();assert u.sha(snr)=='e9ce10639cbb5baf6638311ac0fe678f60f257d675c6bb86b9f0bca3068ffca9'
assert snr[0x5cd:0x5d6].hex()=='fa0500842c0301f8f2'
assert snr[0x42:0x46].hex()=='0002055f'
g=u.load('Extract-OriginalBackground');w,h,picture,stats=g.decode_graph(u.graph[0x1a4e3:0x1b98a],encoding='dictionary');assert(w,h)==(136,112)
ids=[0x13,0x14,0x15,0x80,0x81,0x82,0x83,0x84];messages=[];codes=set()
for id in ids:
 at=int.from_bytes(u.mes[id*4:id*4+4],'big');raw=u.mes[at:u.mes.index(0,at)];messages.append((id,raw));codes.update(u.message_codes(raw,u.default_n,u.default_s))
assert messages[-1][1].hex()=='9bbfa9699e52993782a29381'
bank=b'S2JEVT11'+picture
for id,raw in messages:bank+=struct.pack('<HH',id,len(raw))+raw
bank+=struct.pack('<H',len(codes))
for code in sorted(codes):
 p=u.font_helper.offset(u.glyph_slot(code));bank+=struct.pack('<H',code)+u.font[p:p+28]
Path('Assets/StreamingAssets/OriginalCity/john-event11.bytes').write_bytes(bank)
print('PASS slot2GRAPH8/slot7threeprompts/fourC7/MES84shipname/FA tail SHA='+u.sha(bank))
