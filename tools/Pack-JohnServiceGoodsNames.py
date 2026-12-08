"""Pack retained719F goods names; only referenced missing PAT read once.
Name3 C94C unsupported mapping explicitly excluded, retained raw unchanged.
"""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in,font_slot,font_offset
base=Path('Builds/PortEntryEvidence');out=base/'ServiceGoodsNames';dest=out/'goods-names.bytes';assert not dest.exists()
raw=(out/'names-raw.bytes').read_bytes();assert hashlib.sha256(raw).hexdigest()=='39f2dccf3e0ab27f416db71efbc80f7897c80848e8f9a3f5ee1229238f6f6420'
m=json.loads((out/'manifest.json').read_text());records=m['records'];assert len(records)==46 and m['unsupported']==[dict(id=3,error='unsupported PAT page: c94c',raw='94d79664c94c')]
glyphs={}
for folder,name in [('DrinkResources','drink-resources.bytes'),('DrinkPurchasedGoods','goods-names.bytes')]:
 manifest=json.loads((base/folder/'manifest.json').read_text());b=(base/folder/name).read_bytes();assert hashlib.sha256(b).hexdigest()==manifest['sha256'];pos=10
 for _ in range(struct.unpack_from('<H',b,8)[0]):
  if folder=='DrinkResources':_,_,n=struct.unpack_from('<BHH',b,pos);pos+=5+n
  else:_,_,n=struct.unpack_from('<HHH',b,pos);pos+=6+n
 count=struct.unpack_from('<H',b,pos)[0];pos+=2
 for _ in range(count):c=struct.unpack_from('<H',b,pos)[0];glyphs[c]=b[pos+2:pos+30];pos+=30
 assert pos==len(b)
records=[r for r in records if r['id']!=3];codes=sorted({c for r in records for c in codes_in(bytes.fromhex(r['raw']))});reads=[]
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for c in codes:
  if c in glyphs:continue
  offset=font_offset(font_slot(c));f.seek(offset);g=f.read(28);assert len(g)==28;glyphs[c]=g;reads.append(dict(code=c,offset=offset,sha256=hashlib.sha256(g).hexdigest()))
b=bytearray(b'S2SVGDN1'+struct.pack('<H',len(records)))
for r in records:
 raw=bytes.fromhex(r['raw']);b+=struct.pack('<HHH',r['id'],r['pointer'],len(raw))+raw
b+=struct.pack('<H',len(codes))
for c in codes:b+=struct.pack('<H',c)+glyphs[c]
dest.write_bytes(b);report=dict(bytes=len(b),sha256=hashlib.sha256(b).hexdigest(),recordCount=len(records),glyphCount=len(codes),newPatReads=reads,records=records)
(out/'bank-manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print('PASS45 retainedgoodsnames excluding3-C94C/'+str(len(codes))+'PAT/'+str(len(reads))+'newPAT/'+str(len(b))+'B SHA='+report['sha256']+'; no MAIN read/execution/saves')
