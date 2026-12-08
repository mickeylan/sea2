"""9D01's reached MAIN5D8B, retained prefix plus missing tail only."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/SleepCrewReleaseTail');assert not out.exists();out.mkdir()
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:f.seek(0x5200+0x5da0);b=f.read(75)
assert len(b)==75;(out/'5da0.bin').write_bytes(b)
# Existing5D80 window includes exact5D8B start through5D9F.
prefix=Path('Builds/PortEntryEvidence/slot3-capacity-tail5d80.bin').read_bytes();assert len(prefix)>=32
joined=prefix[11:32]+b;p=out/'5d8b-aligned.bin';p.write_bytes(joined);(out/'5d8b-aligned.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x5d8b',str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=0,ip=0x5da0,bytes=75,sha256=hashlib.sha256(b).hexdigest()),indent=2)+'\n');print('PASS required MAIN5D8B tail75B+retainedprefix21B aligned; no guessed ship/crew effects')
