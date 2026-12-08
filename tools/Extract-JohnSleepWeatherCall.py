"""Required A171→9D01 callee prefix plus A340 continuation, no execution."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/SleepWeatherCall');assert not out.exists();out.mkdir();items=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,ip,n in [('9d01',0x9d01,256),('a440',0xa440,160)]:
  at=0x5200+16*0xfea+ip;f.seek(at);b=f.read(n);assert len(b)==n;p=out/(name+'.bin');p.write_bytes(b);items.append(dict(segment=0xfea,ip=ip,bytes=n,offset=at,sha256=hashlib.sha256(b).hexdigest()))
  if name=='a440':b=Path('Builds/PortEntryEvidence/SleepFleetMovement/a340.bin').read_bytes()+b;ip=0xa340
  p=out/(name+'-aligned.bin');p.write_bytes(b);(out/(name+'-aligned.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(items,indent=2)+'\n');print('PASS two required sleep continuation sourcewindows416B retained/aligned; no simulation claim')
