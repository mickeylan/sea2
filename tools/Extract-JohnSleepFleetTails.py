"""Complete only truncated helper tails identified from retained branch targets."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/SleepFleetTails');assert not out.exists();out.mkdir();records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,ip,size in [('a705',0xa705,0xa838-0xa705),('acd9',0xacd9,32)]:
  at=0x5200+0xfea0+ip;f.seek(at);b=f.read(size);assert len(b)==size;(out/(name+'.bin')).write_bytes(b);records.append(dict(ip=ip,offset=at,bytes=size,sha256=hashlib.sha256(b).hexdigest()))
# Rejoin contiguous windows locally, decode at known function starts, never at split instructions.
for name,tail,ip in [('a605','a705',0xa605),('abd9','acd9',0xabd9)]:
 b=(Path('Builds/PortEntryEvidence/SleepFleetHelpers')/(name+'.bin')).read_bytes()+(out/(tail+'.bin')).read_bytes();p=out/(name+'-joined.bin');p.write_bytes(b);(out/(name+'-joined.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'manifest.json').write_text(json.dumps(records,indent=2)+'\n');print('PASS required helper tails339B and local aligned rejoin; no original execution/save')
