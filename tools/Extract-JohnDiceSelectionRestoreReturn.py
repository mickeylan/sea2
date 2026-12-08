"""Read-only32B return closure after retained0000:7AFF NOP."""
from pathlib import Path
import subprocess,hashlib
out=Path('Builds/PortEntryEvidence/Facility1Row5DiceSelectionRestore/7b00.bin');assert not out.exists()
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x5200+0x7b00);d=f.read(32)
assert len(d)==32
out.write_bytes(d)
p=out.with_name('7a8e-complete.bin');p.write_bytes(out.with_name('7a8e-joined.bin').read_bytes()+d)
p.with_suffix('.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x7a8e',str(p)]))
print('PASS bounded readonly32B return tail SHA256='+hashlib.sha256(d).hexdigest())
