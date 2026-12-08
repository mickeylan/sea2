"""Reached2E09:5891 destination owner, bounded until5959 next function."""
from pathlib import Path
import json,hashlib,subprocess
out=Path('Builds/PortEntryEvidence/PortDailyDestinationOwner');assert not out.exists();out.mkdir();ip=0x5891;n=0x5959-ip;at=0x5200+0x2e090+ip
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:f.seek(at);b=f.read(n)
assert len(b)==n;p=out/'5891.bin';p.write_bytes(b);(out/'5891.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]));(out/'manifest.json').write_text(json.dumps(dict(segment=0x2e09,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()),indent=2)+'\n');print('PASS required5891 source200B/nooriginalexecution/save')
