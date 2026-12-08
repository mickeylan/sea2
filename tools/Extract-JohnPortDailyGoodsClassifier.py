"""Required ready-status2 child1FD9:468E, bounded prefix only."""
from pathlib import Path
import json,hashlib,subprocess
out=Path('Builds/PortEntryEvidence/PortDailyGoodsClassifier');assert not out.exists();out.mkdir();ip=0x468e;n=128;at=0x5200+0x1fd90+ip
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:f.seek(at);b=f.read(n)
assert len(b)==n;p=out/'468e.bin';p.write_bytes(b);(out/'468e.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]));(out/'manifest.json').write_text(json.dumps(dict(segment=0x1fd9,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()),indent=2)+'\n');print('PASS required468E source'+str(n)+'B prefix/nooriginalexecution/save')
