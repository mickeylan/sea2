"""AD79 required movement calls A22A/A340 and4432 predicate33EC only."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/SleepFleetMovement');assert not out.exists();out.mkdir();records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,seg,ip,n in [('a22a',0xfea,0xa22a,0xa340-0xa22a),('a340',0xfea,0xa340,256),('33ec',0x1fd9,0x33ec,64)]:
  at=0x5200+16*seg+ip;f.seek(at);b=f.read(n);assert len(b)==n;p=out/(name+'.bin');p.write_bytes(b);(out/(name+'.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]));records.append(dict(segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()))
(out/'manifest.json').write_text(json.dumps(records,indent=2)+'\n');print('PASS required movement windows598B retained/aligned; not complete daily implementation')
