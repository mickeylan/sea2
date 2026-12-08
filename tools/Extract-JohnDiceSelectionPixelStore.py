"""Read-only98B pixel-store primitive; no original execution."""
from pathlib import Path
import subprocess,hashlib
out=Path('Builds/PortEntryEvidence/Facility1Row5DiceSelectionPixel/store0ad1.bin');assert not out.exists()
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x5200+0xad1);d=f.read(0xb33-0xad1)
assert len(d)==98
out.write_bytes(d)
out.with_suffix('.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0xad1',str(out)]))
print('PASS readonly98B 0000:0AD1 store SHA256='+hashlib.sha256(d).hexdigest())
