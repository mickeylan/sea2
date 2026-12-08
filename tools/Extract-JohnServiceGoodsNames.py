"""One-shot missing names referenced by719F2/6 DS0728 table; reuse retained7.
Only individual missing terminated strings and referenced missing PAT are read.
"""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
base=Path('Builds/PortEntryEvidence');out=base/'ServiceGoodsNames';assert not out.exists()
owner=(base/'ServiceCallbacks/information.bin').read_bytes();assert hashlib.sha256(owner).hexdigest()=='a7c3147b152b6ea10799c34fabd4eb5d83a7322c5d262c9fb76b93b1626c1daf'
w=(base/'init-DS-greeting-strings-window.bin').read_bytes();assert len(w)==480
ptrs=struct.unpack_from('<46H',w,8);names={};glyphs={}
for folder,bankname,magic in [('DrinkResources','drink-resources.bytes',b'S2DRINK1'),('DrinkPurchasedGoods','goods-names.bytes',b'S2DRGDS1')]:
 m=json.loads((base/folder/'manifest.json').read_text());bank=(base/folder/bankname).read_bytes();assert hashlib.sha256(bank).hexdigest()==m['sha256'];assert bank[:8]==magic
 count=struct.unpack_from('<H',bank,8)[0];pos=10
 for _ in range(count):
  if folder=='DrinkResources':
   kind,ident,n=struct.unpack_from('<BHH',bank,pos);pos+=5;raw=bank[pos:pos+n];pos+=n
   if kind==2:
    for i,p in enumerate(ptrs):
     if p==ident:names[i]=raw
  else:
   ident,p,n=struct.unpack_from('<HHH',bank,pos);pos+=6;assert p==ptrs[ident];names[ident]=bank[pos:pos+n];pos+=n
 count=struct.unpack_from('<H',bank,pos)[0];pos+=2
 for _ in range(count):
  code=struct.unpack_from('<H',bank,pos)[0];g=bank[pos+2:pos+30];pos+=30
  if code in glyphs:assert glyphs[code]==g
  glyphs[code]=g
 assert pos==len(bank)
assert set(names)=={0,1,2,11,16,37,42};reused=sorted(names);reads=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for i,p in enumerate(ptrs):
  if i in names:continue
  f.seek(0x3d350+p);raw=bytearray()
  for _ in range(128):
   b=f.read(1);assert b
   if b==b'\0':break
   raw+=b
  else:raise ValueError('bounded goods name')
  assert raw;names[i]=bytes(raw);reads.append(dict(id=i,offset=0x3d350+p,length=len(raw)+1))
# Preserve bounded strings before interpretation; unsupported encoding is evidence,
# not a reason to reread originals or invent a font mapping.
out.mkdir();bank=bytearray(b'S2SVRAW1'+struct.pack('<H',46))
for i in range(46):bank+=struct.pack('<HHH',i,ptrs[i],len(names[i]))+names[i]
(out/'names-raw.bytes').write_bytes(bank)
unsupported=[];codes=set()
for i,raw in sorted(names.items()):
 try:codes.update(codes_in(raw))
 except ValueError as e:unsupported.append(dict(id=i,error=str(e),raw=raw.hex()))
m=dict(bytes=len(bank),sha256=hashlib.sha256(bank).hexdigest(),reusedNameIds=reused,newStringReads=reads,unsupported=unsupported,records=[dict(id=i,pointer=ptrs[i],raw=names[i].hex()) for i in range(46)])
(out/'manifest.json').write_text(json.dumps(m,indent=2)+'\n',encoding='utf-8')
print('PASS bounded raw names retained/reused7/newstrings'+str(len(reads))+' SHA='+m['sha256']+'; NO PAT reads/NO production bank; encoding review required: '+json.dumps(unsupported))
