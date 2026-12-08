"""Required5891 child57BE, source bounded by next5891owner."""
from pathlib import Path
import json,hashlib,subprocess
out=Path('Builds/PortEntryEvidence/PortDailyDestinationPredicate');assert not out.exists();out.mkdir();ip=0x57be;n=0x5891-ip;at=0x5200+0x2e090+ip
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:f.seek(at);b=f.read(n)
assert len(b)==n;p=out/'57be.bin';p.write_bytes(b);(out/'57be.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]));(out/'manifest.json').write_text(json.dumps(dict(segment=0x2e09,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()),indent=2)+'\n');print('PASS required57BE source'+str(n)+'B/nooriginalexecution/save')
