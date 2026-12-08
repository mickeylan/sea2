"""Fixed source20 port0 slot3 current2B story resources; never execute originals."""
from pathlib import Path
import importlib.util,struct
s=importlib.util.spec_from_file_location('u',Path(__file__).with_name('Export-JohnSlot7Ui.py'));u=importlib.util.module_from_spec(s);s.loader.exec_module(u)
snr=(u.root/'SNR1.DAT').read_bytes();assert u.sha(snr)=='e9ce10639cbb5baf6638311ac0fe678f60f257d675c6bb86b9f0bca3068ffca9'
assert snr[0x46:0x4a].hex()=='000305a4'
assert snr[0x602:0x615].hex()=='c000c80088c7ac0705e3c002cc0000c80089c7'
main=(u.root/'MAIN.EXE').read_bytes()[0x5200:]
assert main[0x1b772:0x1b77a].hex()=='b803009ac44d0000'
assert int.from_bytes(main[0x1b702:0x1b704],'little')==0xb8c0
start,end=struct.unpack_from('>II',u.graph,9*4)
w,h,picture,stats=u.graph_decoder.decode_graph(u.graph[start:end],encoding='dictionary');assert(w,h)==(136,112)
messages=[];codes=set()
for id,expected in [(0x88,'246e945593ec8131a1889549a07793859df393de95c59dbf96d08134'),(0x89,'a8c6813194b392eea69c9688a2598138')]:
 at=int.from_bytes(u.mes[id*4:id*4+4],'big');raw=u.mes[at:u.mes.index(0,at)];assert raw.hex()==expected
 messages.append((id,raw));codes.update(u.message_codes(raw,u.default_n,u.default_s))
bank=b'S2JPBL20'+picture
for id,raw in messages:bank+=struct.pack('<HH',id,len(raw))+raw
bank+=struct.pack('<H',len(codes))
for code in sorted(codes):
 p=u.font_helper.offset(u.glyph_slot(code));bank+=struct.pack('<H',code)+u.font[p:p+28]
Path('Assets/StreamingAssets/OriginalCity/john-port-block.bytes').write_bytes(bank)
print('PASS port slot3 rawscript/table/entry draw, GRAPH9, SNR0088+0089/KAO0 existing bank; SHA='+u.sha(bank))
