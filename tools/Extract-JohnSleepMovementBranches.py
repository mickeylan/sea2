"""Required4432 branches, A340 tail and direction masks; code/data only."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/SleepMovementBranches');assert not out.exists();out.mkdir();reads=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,seg,ip,n in [('4317',0x1fd9,0x4317,0x4432-0x4317),('3516',0x1fd9,0x3516,256),('a4e0',0xfea,0xa4e0,0xa605-0xa4e0),('ae30',None,0xae30,16)]:
  at=(0x3d350+ip) if seg is None else 0x5200+16*seg+ip;f.seek(at);b=f.read(n);assert len(b)==n;p=out/(name+'.bin');p.write_bytes(b);reads.append(dict(segment=seg,ip=ip,offset=at,bytes=n,sha256=hashlib.sha256(b).hexdigest()))
  if seg is not None:
   if name=='a4e0':b=Path('Builds/PortEntryEvidence/SleepWeatherCall/a440-aligned.bin').read_bytes()+b;ip=0xa340
   p=out/(name+'-aligned.bin');p.write_bytes(b);(out/(name+'-aligned.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(reads,indent=2)+'\n');print('PASS bounded4432branches/A340tail/16Bdirectionmasks retained; no original execution/save reads')
