"""Only MENU1/MENU4 referenced by MAIN 1FD9:D40F/8F84 and their PAT glyphs."""
from pathlib import Path
import hashlib, struct, json
from Facility1Resources import font_slot, font_offset, codes_in
root=Path('F:/test/DHH2'); out=Path('Assets/StreamingAssets/OriginalCity')
menu=(root/'MENU.DAT').read_bytes(); pat=(root/'1.PAT').read_bytes()
assert hashlib.sha256(menu).hexdigest()=='dcf2391a8724ed8edb237952bf6723b412f48567fd2adca611408c16e4217001'
assert hashlib.sha256(pat).hexdigest()=='c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c'
b=bytearray(b'S2F4MNU1'+struct.pack('<H',2)); codes=set(); records=[]
for ident,rows in ((1,2),(4,3)):
 start,end=struct.unpack_from('>HH',menu,2*ident); raw=menu[start:end]
 assert 0<start<end<=len(menu) and len(raw)<256 and raw[-1]==0
 assert len(raw[2:].split(b'\0'))-1==rows
 codes.update(codes_in(raw[2:])); b+=struct.pack('<HH',ident,len(raw))+raw
 records.append(dict(id=ident,start=start,end=end,raw=raw.hex()))
b+=struct.pack('<H',len(codes))
for c in sorted(codes):
 off=font_offset(font_slot(c)); glyph=pat[off:off+28]; assert len(glyph)==28
 b+=struct.pack('<H',c)+glyph
path=out/'john-ordinary-menus.bytes'; path.write_bytes(b)
report=dict(sha256=hashlib.sha256(b).hexdigest(),bytes=len(b),glyphs=len(codes),records=records)
(out/'john-ordinary-menus.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(json.dumps(report))
