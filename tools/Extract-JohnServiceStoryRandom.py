"""One-shot required719F1/2/6 random helper; bounded read-only original window."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/ServiceStoryRandom');assert not out.exists()
owner=Path('Builds/PortEntryEvidence/ServiceCallbacks/information.bin').read_bytes()
assert len(owner)==757 and hashlib.sha256(owner).hexdigest()=='a7c3147b152b6ea10799c34fabd4eb5d83a7322c5d262c9fb76b93b1626c1daf'
assert owner[0x72cd-0x719f:0x72d5-0x719f]==bytes.fromhex('b896009ac44d0000')
start=0x4dc4;length=96
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x5200+start);raw=f.read(length);assert len(raw)==length
out.mkdir();p=out/'random4dc4.bin';p.write_bytes(raw)
(out/'random4dc4.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(start),str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(cs=0,start=start,bytes=length,fileOffset=0x5200+start,sha256=hashlib.sha256(raw).hexdigest()),indent=2)+'\n',encoding='utf-8')
print('PASS required719F1-2-6 bounded4DC4 window96B retained/hash/localASM; complete helper to be reviewed/no execution/saves/whole reads')
