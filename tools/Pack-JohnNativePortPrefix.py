"""Only MAIN1FD9:8993 referenced ordinary MESSAGE records, bounded at256/NUL.
31E..321 from8AF2/8B13/8B21/8B52;199,19A+country0..5,1A0 from8BD0..8BF2.
The country-match gate limits the low nibble to current country0..5.
No portrait/KAO/MES/name blanket export, no original execution.
"""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
ROOT=Path('F:/test/DHH2')
OUT=Path('Assets/StreamingAssets/OriginalCity')
IDS=(0x31e,0x31f,0x320,0x321,0x199,0x19a,0x19b,0x19c,0x19d,0x19e,0x19f,0x1a0)
def build():
    records=[]
    with (ROOT/'MESSAGE.DAT').open('rb') as f:
        for ident in IDS:
            f.seek(2*ident);pointer=f.read(2)
            if len(pointer)!=2:raise ValueError('MESSAGE pointer bounds')
            offset=struct.unpack('>H',pointer)[0];f.seek(offset);raw=bytearray()
            for _ in range(256):
                c=f.read(1)
                if not c:raise ValueError('MESSAGE EOF')
                if c==b'\0':break
                raw+=c
            else:raise ValueError('MESSAGE exceeds bounded256')
            records.append(dict(id=ident,offset=offset,raw=bytes(raw)))
    codes=set();data=bytearray(b'S2NPRFX1'+struct.pack('<H',len(records)))
    for r in records:
        codes.update(codes_in(r['raw']));data+=struct.pack('<HH',r['id'],len(r['raw']))+r['raw']
    pat=(ROOT/'1.PAT').read_bytes()
    if hashlib.sha256(pat).hexdigest()!='c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c':raise ValueError('PAT identity')
    data+=struct.pack('<H',len(codes))
    for code in sorted(codes):
        off=font_offset(font_slot(code));glyph=pat[off:off+28]
        if len(glyph)!=28:raise ValueError('PAT bounds')
        data+=struct.pack('<H',code)+glyph
    report=dict(bytes=len(data),sha256=hashlib.sha256(data).hexdigest(),glyphs=len(codes),records=[dict(r,raw=r['raw'].hex()) for r in records])
    (OUT/'john-native-port-prefix.bytes').write_bytes(data)
    (OUT/'john-native-port-prefix.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(json.dumps(report))
if __name__=='__main__':build()
