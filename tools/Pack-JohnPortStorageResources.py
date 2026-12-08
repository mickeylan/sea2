"""Bounded text prerequisites actually referenced by MENU8 storage callbacks.
No TRANSIT, saves, MES, execution, whole-name table or unrelated resource reads.
Original code seals:1FD9:871B/833E/847D/85BF/B1A0.
"""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
ROOT=Path('F:/test/DHH2'); OUT=Path('Assets/StreamingAssets/OriginalCity')
MESSAGES=(0x114,0x115,0x116,0x117,0x118,0x119,0x11a,0x11b,0x11c,0x11d,0x11e,0x11f,0x120,0xc9)
LABELS=(0xb055,0xb05c,0xb06f,0xa60a,0xb316,0xb32f,0xb33e,0xb357,0xb371,0xb38a)
def bounded(f,offset):
    f.seek(offset);raw=bytearray()
    for _ in range(256):
        c=f.read(1)
        if not c:raise ValueError('EOF in referenced string')
        if c==b'\0':return bytes(raw)
        raw+=c
    raise ValueError('Missing NUL within256')
def build():
    records=[]
    with (ROOT/'MESSAGE.DAT').open('rb') as f:
        for ident in MESSAGES:
            f.seek(2*ident);p=f.read(2)
            if len(p)!=2:raise ValueError('MESSAGE pointer bounds')
            at=struct.unpack('>H',p)[0];records.append(dict(kind=0,id=ident,offset=at,raw=bounded(f,at)))
    with (ROOT/'MAIN.EXE').open('rb') as f:
        for ident in LABELS:
            at=0x3d350+ident;records.append(dict(kind=1,id=ident,offset=at,raw=bounded(f,at)))
    with (ROOT/'MENU.DAT').open('rb') as f:
        f.seek(16);p=f.read(4)
        if len(p)!=4:raise ValueError('MENU8 pointer bounds')
        start,end=struct.unpack('>HH',p)
        if not 2<end-start<256:raise ValueError('MENU8 record bounds')
        f.seek(start);raw=f.read(end-start)
        if raw[-1]!=0 or len(raw[2:].split(b'\0'))!=4:raise ValueError('MENU8 three original rows')
        records.append(dict(kind=2,id=8,offset=start,raw=raw))
    data=bytearray(b'S2PSTOR1'+struct.pack('<H',len(records)));codes=set()
    for r in records:
        codes.update(codes_in(r['raw'][2:] if r['kind']==2 else r['raw']))
        data+=struct.pack('<BHH',r['kind'],r['id'],len(r['raw']))+r['raw']
    pat=(ROOT/'1.PAT').read_bytes()
    if hashlib.sha256(pat).hexdigest()!='c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c':raise ValueError('PAT identity')
    data+=struct.pack('<H',len(codes))
    for code in sorted(codes):
        at=font_offset(font_slot(code));g=pat[at:at+28]
        if len(g)!=28:raise ValueError('PAT bounds')
        data+=struct.pack('<H',code)+g
    report=dict(bytes=len(data),sha256=hashlib.sha256(data).hexdigest(),glyphs=len(codes),records=[dict(r,raw=r['raw'].hex()) for r in records])
    (OUT/'john-port-storage.bytes').write_bytes(data)
    (OUT/'john-port-storage.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(json.dumps(report))
if __name__=='__main__':build()
