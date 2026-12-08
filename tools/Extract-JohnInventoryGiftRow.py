"""Read-only required FEA4DC8 TABLE13 row renderer; no original execution."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/InventoryGiftOwners/row4dc8.bin');assert not out.exists()
start=0x4dc8;end=0x4e28;offset=0x5200+0xfea*16+start
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:f.seek(offset);raw=f.read(end-start);assert len(raw)==end-start
out.write_bytes(raw)
r=subprocess.run(['/usr/bin/objdump','-D','-b','binary','-m','i8086','-M','intel',f'--adjust-vma={start}',str(out)],capture_output=True,text=True,check=True)
out.with_suffix('.asm').write_text(r.stdout);out.with_suffix('.json').write_text(json.dumps(dict(cs=0xfea,start=start,end=end,fileOffset=offset,bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest()),indent=2)+'\n')
print('PASS required TABLE13 row4DC8 96B retained with identity/aligned entry; no saves/original execution')
