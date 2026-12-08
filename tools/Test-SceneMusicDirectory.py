"""Read-only D2.MML directory identity check, not a score decoder/audio generator."""
from pathlib import Path
import hashlib,struct,json
p=Path('F:/test/DHH2/D2.MML');b=p.read_bytes()
assert len(b)==27866 and hashlib.sha256(b).hexdigest()=='dbf29098e4b5c0e3130a8ce367465b20e8d370247b565e4c0752148078403dae'
# FMDRV runtime2A2 directory: resourceID-1, times10; each nonzero LE16
# relative channel pointer adds entry address. Zero means absent, not offset0.
cases={18:('05477347c04716480000',[0x47af,0x481d,0x486a,0x48c0,None]),2:('3e064c072a08ff080000',[0x648,0x756,0x834,0x909,None]),11:('e431d5323c332a340000',[0x3248,0x3339,0x33a0,0x348e,None]),16:('88404d42af4300000000',[0x411e,0x42e3,0x4445,None,None]),20:('a24a3f4cc34d1f4f0000',[0x4b60,0x4cfd,0x4e81,0x4fdd,None])}
rows=[]
for resource,(raw,expected) in cases.items():
 at=(resource-1)*10
 assert b[at:at+10].hex()==raw
 actual=[at+x if x else None for x in struct.unpack_from('<5H',b,at)]
 assert actual==expected and all(x is None or 0<=x<len(b) for x in actual)
 rows.append(dict(driver_resource_id=resource,directory_offset=at,raw=raw,channel_offsets=actual))
out=Path('Builds/SceneMusicStatic');out.mkdir(parents=True,exist_ok=True)
(out/'directory-audit.json').write_text(json.dumps(dict(kind='static-resource-directory-only-NOT-audio',sha256=hashlib.sha256(b).hexdigest(),tracks=rows),indent=2)+'\n',encoding='utf-8')
print('PASS D2.MML SHA/27866bytes/5resourceIDs/25relativechannelpointers/nullpreserved; resourceID != logicalID; NO score parsing/OPL/PCM/audio claims')
