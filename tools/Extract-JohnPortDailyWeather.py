"""Required initial month04 WINDCUR maps and reached daily code, read only."""
from pathlib import Path
import json,hashlib,subprocess
out=Path('Builds/PortEntryEvidence/PortDailyWeather');assert not out.exists();out.mkdir();records=[]
with Path('F:/test/DHH2/WINDCUR.DAT').open('rb') as f:
 for name,at in [('season03to08',0),('second',0x384)]:
  f.seek(at);b=f.read(450);assert len(b)==450;(out/(name+'.bin')).write_bytes(b);records.append(dict(file='WINDCUR.DAT',offset=at,bytes=450,sha256=hashlib.sha256(b).hexdigest()))
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,seg,ip,n in [('8494',0,0x8494,16),('5fef',0x2e09,0x5fef,192)]:
  at=0x5200+seg*16+ip;f.seek(at);b=f.read(n);assert len(b)==n;p=out/(name+'.bin');p.write_bytes(b);records.append(dict(file='MAIN.EXE',segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()));(out/(name+'.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(records,indent=2)+'\n');print('PASS required initialseason450B+fixed450B/weather+dailyepilogue+routearrival source retained; no save/original execution')
