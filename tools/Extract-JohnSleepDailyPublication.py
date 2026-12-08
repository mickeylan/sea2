"""Reached port-daily weather lookup,8067 andB2BA caller; bounded code windows."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/SleepDailyPublication');assert not out.exists();out.mkdir();reads=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,seg,ip,n in [('32c4',0x1fd9,0x32c4,0x33ec-0x32c4),('8067',0,0x8067,160),('b2ba',0xfea,0xb2ba,0xb332-0xb2ba)]:
  at=0x5200+16*seg+ip;f.seek(at);b=f.read(n);assert len(b)==n;p=out/(name+'.bin');p.write_bytes(b);reads.append(dict(segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()));(out/(name+'.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(reads,indent=2)+'\n');print('PASS required port daily caller/weatherlookup/8067 source576B only; no game execution/save reads')
