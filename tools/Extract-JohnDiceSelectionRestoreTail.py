"""Retain missing correct0000:7AC0 snapshot tail and bounded initial clip8B. No original execution."""
from pathlib import Path
import hashlib,json,struct,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row5DiceSelectionRestore');assert not out.exists()
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x5200+0x7ac0);tail=f.read(64)
 f.seek(0x3d350+0xaaac);clip=f.read(8)
assert len(tail)==64 and struct.unpack('<4h',clip)==(0,0,639,399)
old=Path('Builds/PortEntryEvidence/snapshot-restore-complete.bin').read_bytes()
assert len(old)==0x7ac0-0x796d
out.mkdir();(out/'7ac0.bin').write_bytes(tail);(out/'initial-clip-aaac.bin').write_bytes(clip)
p=out/'7a8e-joined.bin';p.write_bytes(old[0x7a8e-0x796d:]+tail)
(out/'7a8e-joined.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x7a8e',str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=0,ip=0x7ac0,bytes=64,sha256=hashlib.sha256(tail).hexdigest(),clip_ds=0xaaac,clip_bytes=8,clip_sha256=hashlib.sha256(clip).hexdigest(),clip_words=list(struct.unpack('<4h',clip))),indent=2)+'\n')
print('PASS readonly64B correct0000 snapshot tail +8B initialclip/hash; original executable not executed')
