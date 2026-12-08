"""One-shot required type3 caller mapping; only DS[AF56,AF72)."""
from pathlib import Path
import hashlib,json,struct
out=Path('Builds/PortEntryEvidence/ServiceCallbackMapping');assert not out.exists()
owner=Path('Builds/PortEntryEvidence/ServiceCallbacks/information.bin').read_bytes()
assert len(owner)==757 and hashlib.sha256(owner).hexdigest()=='a7c3147b152b6ea10799c34fabd4eb5d83a7322c5d262c9fb76b93b1626c1daf'
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x3d350+0xaf56);raw=f.read(28);assert len(raw)==28
out.mkdir();(out/'mapping.bin').write_bytes(raw)
manifest=dict(dsStart=0xaf56,fileOffset=0x482a6,bytes=28,sha256=hashlib.sha256(raw).hexdigest(),words=list(struct.unpack('<14H',raw)))
(out/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
print('PASS bounded callback mapping28B retained SHA='+manifest['sha256']+' words='+','.join(hex(x) for x in manifest['words'])+'; no execution/saves/whole reads')
