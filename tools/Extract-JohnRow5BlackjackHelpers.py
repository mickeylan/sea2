"""Only missing source bytes for accepted blackjack helper closure; read-only."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row5BlackjackHelpers')
assert not out.exists(), 'Reuse retained packet'
records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for ip,size in ((0x26,0x8e-0x26),(0x22b,0x695-0x22b)):
  off=0x5200+16*0x2e09+ip;f.seek(off);data=f.read(size);assert len(data)==size;records.append((ip,off,data))
out.mkdir()
for ip,off,data in records:
 p=out/f'{ip:04x}.bin';p.write_bytes(data)
 if ip==0x22b:
  # Join at actual preceding function1E8, not the midinstruction tail.
  prefix=Path('Builds/PortEntryEvidence/Facility1Row5InitialHelpers/00ab.bin').read_bytes()[0x1e8-0xab:]
  assert len(prefix)==0x22b-0x1e8
  p=out/'01e8-joined.bin';p.write_bytes(prefix+data);base=0x1e8
 else:base=ip
 (out/(p.stem+'.asm')).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(base),str(p)]))
(out/'manifest.json').write_text(json.dumps([dict(segment=0x2e09,ip=ip,offset=off,bytes=len(d),sha256=hashlib.sha256(d).hexdigest()) for ip,off,d in records],indent=2)+'\n')
print('PASS read-only missing1234B blackjack helpers0026..008D/022B..0694 joinedretained1E8; no original execution or wholebank')
