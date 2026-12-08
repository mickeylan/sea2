"""AD79 invokes1FD9:4432 before movement: bounded required code only."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/SleepMovementGate');assert not out.exists();out.mkdir()
at=0x5200+0x1fd90+0x4432
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:f.seek(at);b=f.read(128)
assert len(b)==128;p=out/'4432.bin';p.write_bytes(b);(out/'4432.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x4432',str(p)]));(out/'manifest.json').write_text(json.dumps(dict(segment=0x1fd9,ip=0x4432,offset=at,bytes=128,sha256=hashlib.sha256(b).hexdigest()),indent=2)+'\n');print('PASS required movement gate128B SHA='+hashlib.sha256(b).hexdigest()+'; bounded code only, not executed')
