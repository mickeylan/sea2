"""Only native slot3 MENU9 / 80A1 supply callback referenced strings and PAT.
Read-only originals; no saves, MES, KAO, execution or descriptor-name blanket export.
"""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
ROOT=Path('F:/test/DHH2')
OUT=Path('Assets/StreamingAssets/OriginalCity')
MESSAGES=(0x38,0x3e,0x3f,0x40,0x41)
LABELS=(0xafa4,0xaff6,0xb008,0xb00f,0xb024,0xb02d,0xb036)
def bounded(f,offset):
    f.seek(offset)
    result=bytearray()
    for _ in range(256):
        c=f.read(1)
        if not c: raise ValueError('EOF in bounded referenced string')
        if c==b'\0': return bytes(result)
        result+=c
    raise ValueError('Referenced string exceeds256 bytes')
def build():
    records=[]
    with (ROOT/'MESSAGE.DAT').open('rb') as f:
        for ident in MESSAGES:
            f.seek(2*ident); pointer=f.read(2)
            if len(pointer)!=2: raise ValueError('MESSAGE pointer bounds')
            offset=struct.unpack('>H',pointer)[0]
            records.append(dict(kind=0,id=ident,offset=offset,raw=bounded(f,offset)))
    with (ROOT/'MAIN.EXE').open('rb') as f:
        for ident in LABELS:
            records.append(dict(kind=1,id=ident,offset=0x3d350+ident,raw=bounded(f,0x3d350+ident)))
    with (ROOT/'MENU.DAT').open('rb') as f:
        f.seek(18);pointer=f.read(4)
        if len(pointer)!=4: raise ValueError('MENU9 pointer bounds')
        start,end=struct.unpack('>HH',pointer)
        if not 0<end-start<256: raise ValueError('MENU9 bounds')
        f.seek(start);raw=f.read(end-start)
        if raw!=bytes.fromhex('0603939920209c8d00a3cf2020a155009ef22020a27800'): raise ValueError('MENU9 source seal')
        records.append(dict(kind=2,id=9,offset=start,raw=raw))
    codes=set()
    data=bytearray(b'S2NPORT1'+struct.pack('<H',len(records)))
    for r in records:
        codes.update(codes_in(r['raw'][2:] if r['kind']==2 else r['raw']))
        data+=struct.pack('<BHH',r['kind'],r['id'],len(r['raw']))+r['raw']
    pat=(ROOT/'1.PAT').read_bytes()
    if hashlib.sha256(pat).hexdigest()!='c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c': raise ValueError('PAT identity')
    data+=struct.pack('<H',len(codes))
    for code in sorted(codes):
        off=font_offset(font_slot(code)); glyph=pat[off:off+28]
        if len(glyph)!=28: raise ValueError('PAT bounds')
        data+=struct.pack('<H',code)+glyph
    report=dict(bytes=len(data),sha256=hashlib.sha256(data).hexdigest(),glyphs=len(codes),records=[dict(r,raw=r['raw'].hex()) for r in records])
    (OUT/'john-native-port.bytes').write_bytes(data)
    (OUT/'john-native-port.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(json.dumps(report))
if __name__=='__main__':build()
