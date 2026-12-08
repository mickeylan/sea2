"""Static original opening text/font export; no original execution or saves."""
from pathlib import Path
import hashlib
import json
import struct
sha=lambda b:hashlib.sha256(b).hexdigest()
root=Path('F:/test/DHH2')
exe=(root/'OPEN.EXE').read_bytes()
font=(root/'1.PAT').read_bytes()
assert sha(exe)=='5a4da16f21bd1c32f9fb738fd3f1d025629631af81092dfa53061434140b56fc'
assert sha(font)=='c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c'
assert len(font)==173112
base=0xa2b0
assert exe[base+0xbe0:base+0xbe6]==b'1.pat\0'
def string(offset):
    end=exe.index(0,base+offset)
    assert end-base-offset<256
    return exe[base+offset:end]
pages=[]
bank=bytearray(b'S2OPTXT1'+struct.pack('<I',11)+font)
for page in range(11):
    nameptr,=struct.unpack_from('<H',exe,base+0x898+2*page)
    bodyptr,=struct.unpack_from('<H',exe,base+0x8ae+2*page)
    name,body=string(nameptr),string(bodyptr)
    bank+=struct.pack('<HH',len(name),len(body))+name+body
    pages.append(dict(page=page,id='opening.text.%02d'%page,nameOffset=nameptr,bodyOffset=bodyptr,nameHex=name.hex(),bodyHex=body.hex()))
folder=Path('Builds/OriginalUiEvidence');folder.mkdir(exist_ok=True,parents=True)
(folder/'opening-text.bytes').write_bytes(bank)
(folder/'opening-text.json').write_text(json.dumps(dict(sourceSha256=sha(exe),fontSha256=sha(font),bankSha256=sha(bank),bankLength=len(bank),pages=pages,limits='Original encoded traditional glyphs only; no invented Unicode/simplification;not full intro'),indent=2),encoding='utf-8')
print('PASS opening text:11bounded name/body strings/1PAT hash/byteLength=%d/bankSHA=%s'%(len(bank),sha(bank)))
