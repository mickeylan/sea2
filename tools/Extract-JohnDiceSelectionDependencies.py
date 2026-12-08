"""Bounded read-only dice selection dependencies; no execution of original code."""
from pathlib import Path
import subprocess,json,hashlib
out=Path('Builds/PortEntryEvidence/Facility1Row5DiceSelectionDependencies')
assert not out.exists(), 'Reuse retained dependencies'
out.mkdir()
records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for cs,ip,size,label in [(0xfea,0x3ee0,0x70,'input3ee0'),(0x1fd9,0x1f9d,0x100,'frame1f9d'),(0xfea,0x7a8e,0x100,'restore7a8e')]:
  f.seek(0x5200+cs*16+ip);data=f.read(size);assert len(data)==size
  p=out/(label+'.bin');p.write_bytes(data)
  (out/(label+'.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
  records.append(dict(segment=cs,ip=ip,bytes=size,sha256=hashlib.sha256(data).hexdigest()))
p=Path('Builds/PortEntryEvidence/chat-table-highlight3554.bin')
(out/'refresh3554.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x3554',str(p)]))
(out/'manifest.json').write_text(json.dumps(records,indent=2)+'\n')
print('PASS read-only 624B bounded input/frame/restore dependencies plus retained3554 disassembly; no original execution')
