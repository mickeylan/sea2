"""Fixed source exchange record6 and MENU6. Does not assume story gates pass."""
from pathlib import Path
import importlib.util,hashlib,struct

def load(name):
 s=importlib.util.spec_from_file_location(name,Path(__file__).with_name(name+'.py'))
 m=importlib.util.module_from_spec(s);s.loader.exec_module(m);return m
city=load('Render-JohnStartingCity');bg=load('Extract-OriginalBackground');fontcode=load('Extract-OriginalSkills')
root=Path('F:/test/DHH2');out=Path('Assets/StreamingAssets/OriginalCity')
def sha(b):return hashlib.sha256(b).hexdigest()
g=(root/'GRAPH.DAT').read_bytes();assert sha(g)==city.identities['GRAPH.DAT']
a,b=struct.unpack_from('>II',g,24);assert (a,b)==(0x17fce,0x1933a)
w,h,pixels,stats=bg.decode_graph(g[a:b],encoding='dictionary');assert (w,h)==(136,112) and max(pixels)<16
menu=(root/'MENU.DAT').read_bytes();assert sha(menu)=='dcf2391a8724ed8edb237952bf6723b412f48567fd2adca611408c16e4217001'
a,b=struct.unpack_from('>HH',menu,12);assert (a,b)==(269,307)
raw=menu[a:b];assert raw.hex()=='0804a1b820202020a1cf00a8472020202093990095cc20202020a3f00097eb20202020a6a300'
rows=raw[2:-1].split(b'\0');assert len(rows)==4 and all(len(r)==8 for r in rows)
font=(root/'1.PAT').read_bytes();assert sha(font)==fontcode.FONT_SHA
codes=set()
for row in rows:
 assert row[2:6]==b'    '
 codes.update([int.from_bytes(row[:2],'big'),int.from_bytes(row[6:],'big')])
bank=b'S2TRADE1'+pixels+raw+struct.pack('<H',len(codes))
for code in sorted(codes):
 at=fontcode.offset(fontcode.number(code));bank+=struct.pack('<H',code)+font[at:at+28]
(out/'john-trade-screen.bytes').write_bytes(bank)
print('PASS original exchange GRAPH6 136x112 dictionary decode/full stream consumed/MENU6 raw38B/spaces preserved/8glyphs; bankSHA='+sha(bank))
