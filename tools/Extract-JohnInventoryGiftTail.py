"""Required inventory detail continuation only; never execute originals."""
from pathlib import Path
import hashlib,json,subprocess
root=Path('Builds/PortEntryEvidence/InventoryGiftOwners');out=root/'confirmation96af.bin';assert not out.exists()
start=0x96af;end=0x97b0;offset=0x5200+0x1fd9*16+start
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(offset);raw=f.read(end-start);assert len(raw)==end-start
out.write_bytes(raw)
r=subprocess.run(['/usr/bin/objdump','-D','-b','binary','-m','i8086','-M','intel',f'--adjust-vma={start}',str(out)],capture_output=True,text=True,check=True)
(root/'confirmation96af.asm').write_text(r.stdout)
(root/'confirmation96af.json').write_text(json.dumps(dict(cs=0x1fd9,start=start,end=end,fileOffset=offset,bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest()),indent=2)+'\n')
print('PASS required95B0 continuation257B retained/hash/aligned96AF; no original execution/save')
