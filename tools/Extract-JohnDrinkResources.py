"""Bounded source-referenced drink messages, DS strings and PAT only.
No whole originals, original execution or saves. Outputs local evidence first.
"""
from pathlib import Path
import struct, hashlib, json
from Facility1Resources import codes_in,font_slot,font_offset
ROOT=Path('F:/test/DHH2');OUT=Path('Builds/PortEntryEvidence/DrinkResources')
IDS=tuple(sorted({0x13,0x24,0x25,0x28,0x82,0x83,0x84,0x85,0x2e6,0x34e,0x34f,0x199,0x1a0,*range(0x7e,0x82),*range(0x181,0x189),*range(0x19a,0x1aa),*range(0x257,0x25c)}))
def bounded(f,at):
    f.seek(at);raw=bytearray()
    for _ in range(256):
        b=f.read(1)
        if b==b'\0':return bytes(raw)
        if not b:raise ValueError('EOF')
        raw+=b
    raise ValueError('Missing boundedNUL')
def extract():
    if OUT.exists():raise FileExistsError('Verify existing outputs without rereading original')
    records=[]
    with (ROOT/'MESSAGE.DAT').open('rb') as f:
        for ident in IDS:
            f.seek(2*ident);pointer=f.read(2);assert len(pointer)==2
            at=int.from_bytes(pointer,'big');records.append(dict(kind=0,id=ident,offset=at,raw=bounded(f,at)))
    template=Path('Builds/PortEntryEvidence/init-DS-template.bin').read_bytes()
    assert hashlib.sha256(template).hexdigest()=='2c138dd25cff81c44d2c65cf14b841f0cded670e9b240a6a6a704d12c568d43c'
    region=template[0x6a80+0x24-0xca4]
    with (ROOT/'MAIN.EXE').open('rb') as f:
        # Actual current port0 regional drink entry, not invented country mapping.
        tables=[(0x7a2+2*region,2),(0x7be+region,1)]
        for at,n in tables:
            f.seek(0x3d350+at);raw=f.read(n);assert len(raw)==n
            records.append(dict(kind=3,id=at,offset=0x3d350+at,raw=raw))
        drink=int.from_bytes(records[-2]['raw'],'little')
        ptrs=[drink]
        for base,count in [(0x728,3),(0x8de,7)]:
            f.seek(0x3d350+base);raw=f.read(count*2);assert len(raw)==count*2
            records.append(dict(kind=3,id=base,offset=0x3d350+base,raw=raw))
            ptrs.extend(struct.unpack('<'+'H'*count,raw))
        for at in sorted(set(ptrs)):
            records.append(dict(kind=2,id=at,offset=0x3d350+at,raw=bounded(f,0x3d350+at)))
    glyphs=set()
    for r in records:
        if r['kind']!=3:glyphs.update(codes_in(r['raw']))
    bank=bytearray(b'S2DRINK1'+struct.pack('<H',len(records)))
    for r in records:bank+=struct.pack('<BHH',r['kind'],r['id'],len(r['raw']))+r['raw']
    with (ROOT/'1.PAT').open('rb') as f:
        bank+=struct.pack('<H',len(glyphs))
        for code in sorted(glyphs):
            at=font_offset(font_slot(code));f.seek(at);raw=f.read(28);assert len(raw)==28
            bank+=struct.pack('<H',code)+raw
    OUT.mkdir(parents=True,exist_ok=False)
    (OUT/'drink-resources.bytes').write_bytes(bank)
    report=dict(region=region,messages=len(IDS),records=[dict(r,raw=r['raw'].hex()) for r in records],glyphs=len(glyphs),bytes=len(bank),sha256=hashlib.sha256(bank).hexdigest(),limitations='Raw source resources only; not full renderer/business/Player')
    (OUT/'manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
    print('PASS bounded drink messages='+str(len(IDS))+'/records='+str(len(records))+'/PAT='+str(len(glyphs))+'/bytes='+str(len(bank))+'/SHA='+report['sha256']+'; no originals executed/wholebank reads/saves')
if __name__=='__main__':extract()
