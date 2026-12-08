"""Bounded required port0 row0 purchased-good name; preserve old extraction.
No execution or save access. Existing records/PAT reused locally.
"""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
old=Path('Builds/PortEntryEvidence/DrinkGoodsNames')
out=Path('Builds/PortEntryEvidence/DrinkPurchasedGoods');assert not out.exists()
m=json.loads((old/'manifest.json').read_text());bank=(old/'goods-names.bytes').read_bytes()
assert hashlib.sha256(bank).hexdigest()==m['sha256']=='0e69b31cfc1a99c71b45bbf3072d75f216aff05657a49700a8b658497ff9ce03'
records=m['records'];pos=10
for r in records:pos+=6+len(bytes.fromhex(r['raw']))
n=struct.unpack_from('<H',bank,pos)[0];pos+=2;glyphs={}
for _ in range(n):
 code=struct.unpack_from('<H',bank,pos)[0];glyphs[code]=bank[pos+2:pos+30];pos+=30
assert pos==len(bank)
t=Path('Builds/PortEntryEvidence/init-DS-template.bin').read_bytes()
assert hashlib.sha256(t).hexdigest()=='2c138dd25cff81c44d2c65cf14b841f0cded670e9b240a6a6a704d12c568d43c'
d=bytearray(65536);d[0xca4:0xca4+len(t)]=t
ident=d[0x78f4+128*d[0x6a80+0x21]+0x6e];assert ident==11
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x3d350+0x728+2*ident);p=f.read(2);assert len(p)==2
 at=int.from_bytes(p,'little');f.seek(0x3d350+at);raw=bytearray()
 for _ in range(256):
  b=f.read(1);assert b
  if b==b'\0':break
  raw+=b
 else:raise ValueError('bounded required goods name')
records=sorted(records+[dict(id=ident,pointer=at,raw=bytes(raw).hex())],key=lambda r:r['id'])
missing=sorted(set(codes_in(bytes(raw)))-set(glyphs));reads=[]
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for code in missing:
  offset=font_offset(font_slot(code));f.seek(offset);b=f.read(28);assert len(b)==28
  glyphs[code]=b;reads.append(dict(code=code,offset=offset,sha256=hashlib.sha256(b).hexdigest()))
b=bytearray(b'S2DRGDS1'+struct.pack('<H',len(records)))
for r in records:
 raw=bytes.fromhex(r['raw']);b+=struct.pack('<HHH',r['id'],r['pointer'],len(raw))+raw
b+=struct.pack('<H',len(glyphs))
for code,g in sorted(glyphs.items()):b+=struct.pack('<H',code)+g
out.mkdir();(out/'goods-names.bytes').write_bytes(b)
report=dict(records=records,glyphs=[dict(code=c,sha256=hashlib.sha256(g).hexdigest()) for c,g in sorted(glyphs.items())],newPatReads=reads,sha256=hashlib.sha256(b).hexdigest(),bytes=len(b))
(out/'manifest.json').write_text(json.dumps(report,indent=2)+'\n')
print('PASS required actual port0 row0 good11; records='+str(len(records))+' glyphs='+str(len(glyphs))+' newPAT='+str(len(reads))+' SHA='+report['sha256'])
