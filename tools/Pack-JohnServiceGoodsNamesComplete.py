"""Local-only combine retained46 names and authentic2.PAT C94C; no originals."""
from pathlib import Path
import hashlib,json,struct
base=Path('Builds/PortEntryEvidence');out=base/'ServiceGoodsNames';dest=out/'goods-names-complete-v2.bytes';assert not dest.exists()
b=(out/'goods-names.bytes').read_bytes();assert hashlib.sha256(b).hexdigest()=='760ea0945d864cc2109828fab6a4f15466467fa464ba4b66c0786f76726c13f8'
raw=(out/'names-raw.bytes').read_bytes();assert hashlib.sha256(raw).hexdigest()=='39f2dccf3e0ab27f416db71efbc80f7897c80848e8f9a3f5ee1229238f6f6420'
pos=10
for _ in range(45):_,_,n=struct.unpack_from('<HHH',b,pos);pos+=6+n
n=struct.unpack_from('<H',b,pos)[0];assert n==82;pos+=2;glyphs={}
for _ in range(n):c=struct.unpack_from('<H',b,pos)[0];glyphs[c]=b[pos+2:pos+30];pos+=30
assert pos==len(b)
g=(base/'ServiceGoodsName3/c94c.bin').read_bytes();assert len(g)==28 and hashlib.sha256(g).hexdigest()=='2598fd1e092ca2779ebae0ae31843e37880ff01caaf196e1010ea2ac28f77928';glyphs[0xc94c]=g
extra=(base/'ServiceGoodsName3Remaining/9664.bin').read_bytes();assert len(extra)==28 and hashlib.sha256(extra).hexdigest()=='fcb44cecd7e27018630e848b19baae0947febeb2a1c319a9ae1962c4267efab8';glyphs[0x9664]=extra
# Fail if ANY name lacks one of its raw encoded glyphs, including mixedbanks.
pos=10
for i in range(46):
 ident,ptr,n=struct.unpack_from('<HHH',raw,pos);pos+=6;name=raw[pos:pos+n];pos+=n;assert ident==i and n%2==0
 for j in range(0,n,2):assert int.from_bytes(name[j:j+2],'big') in glyphs,(i,name.hex())
assert pos==len(raw) and len(glyphs)==84
#Same ordered string records, changed envelope magic only.
output=bytearray(b'S2SVGDN1'+raw[8:]);output+=struct.pack('<H',len(glyphs))
for c,g in sorted(glyphs.items()):output+=struct.pack('<H',c)+g
dest.write_bytes(output);m=dict(bytes=len(output),sha256=hashlib.sha256(output).hexdigest(),recordCount=46,glyphCount=84,c94cFile='2.pat',c94cSlot=4722,c94cSHA=hashlib.sha256(glyphs[0xc94c]).hexdigest())
(out/'complete-v2-manifest.json').write_text(json.dumps(m,indent=2)+'\n',encoding='utf-8')
print('PASS localonly46names84PAT-fullglyphcoverage/'+str(len(output))+'B SHA='+m['sha256']+'; legacy45bankretained')
