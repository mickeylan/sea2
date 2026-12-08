"""One-shot two required719F type11 helpers; original read-only, never execute."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/ServiceStoryItemHelpers');assert not out.exists()
owner=Path('Builds/PortEntryEvidence/ServiceCallbacks/information.bin').read_bytes()
assert len(owner)==757 and hashlib.sha256(owner).hexdigest()=='a7c3147b152b6ea10799c34fabd4eb5d83a7322c5d262c9fb76b93b1626c1daf'
assert owner[0x720f-0x719f:0x7214-0x719f]==bytes.fromhex('9ade5c0000')
assert owner[0x7239-0x719f:0x723e-0x719f]==bytes.fromhex('9a7c4d0000')
records=[];packets=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,start,length in [('minimum4d7c',0x4d7c,24),('itemname5cde',0x5cde,32)]:
  offset=0x5200+start;f.seek(offset);raw=f.read(length);assert len(raw)==length
  packets.append((name,start,raw));records.append(dict(name=name,cs=0,start=start,bytes=length,fileOffset=offset,sha256=hashlib.sha256(raw).hexdigest()))
out.mkdir()
for name,start,raw in packets:
 p=out/(name+'.bin');p.write_bytes(raw)
 (out/(name+'.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(start),str(p)]))
(out/'manifest.json').write_text(json.dumps(records,indent=2)+'\n',encoding='utf-8')
print('PASS required719F11 two bounded helper windows56B retained/hash/localASM; not all transitive dependencies; no original execution/saves/whole reads')
