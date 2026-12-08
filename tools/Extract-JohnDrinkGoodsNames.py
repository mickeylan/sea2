"""Read only three actual nearby-port referenced0728 pointers/strings/PAT.
MENU0A score-category glyphs derive from the existing local facility bank.
"""
from pathlib import Path
import struct,json,hashlib
from Facility1Resources import codes_in,font_slot,font_offset,inspect_bank
out=Path('Builds/PortEntryEvidence/DrinkGoodsNames');assert not out.exists()
template=Path('Builds/PortEntryEvidence/init-DS-template.bin').read_bytes();assert hashlib.sha256(template).hexdigest()=='2c138dd25cff81c44d2c65cf14b841f0cded670e9b240a6a6a704d12c568d43c'
ids=sorted({template[0x6a80+37*p+26-0xca4] for p in range(5)}-{255});assert ids==[16,37,42]
records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
    for ident in ids:
        f.seek(0x3d350+0x728+2*ident);ptr=f.read(2);assert len(ptr)==2
        at=int.from_bytes(ptr,'little');f.seek(0x3d350+at);raw=bytearray()
        for _ in range(256):
            b=f.read(1);assert b
            if b==b'\0':break
            raw+=b
        else:raise ValueError('bounded string')
        records.append(dict(id=ident,pointer=at,raw=bytes(raw).hex()))
codes=set()
for r in records:codes.update(codes_in(bytes.fromhex(r['raw'])))
facility=inspect_bank(Path('Assets/StreamingAssets/Facility1Resources/facility1-resources.bytes').read_bytes())
menu=next(r for r in facility['records'] if r['source']=='MENU.DAT' and r['id']=='000a')
for row in bytes.fromhex(menu['rawHex'])[2:].split(b'\0')[:-1]:codes.update(codes_in(row))
bank=bytearray(b'S2DRGDS1'+struct.pack('<H',len(records)))
for r in records:
    raw=bytes.fromhex(r['raw']);bank+=struct.pack('<HHH',r['id'],r['pointer'],len(raw))+raw
bank+=struct.pack('<H',len(codes));glyphs=[]
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
    for code in sorted(codes):
        offset=font_offset(font_slot(code));f.seek(offset);raw=f.read(28);assert len(raw)==28
        bank+=struct.pack('<H',code)+raw;glyphs.append(dict(code=code,offset=offset,sha256=hashlib.sha256(raw).hexdigest()))
out.mkdir();(out/'goods-names.bytes').write_bytes(bank)
report=dict(records=records,glyphs=glyphs,sha256=hashlib.sha256(bank).hexdigest(),bytes=len(bank),limit='Only actual port0 nearby0..4 referencedgoods16/37/42 and MENU0A scores; not arbitrary categories')
(out/'manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
print('PASS drink referencedgoods16/37/42 exactpointers+boundedstrings/'+str(len(glyphs))+'PAT/bankSHA='+report['sha256']+'; no originalexecution/saves/fullbank')
