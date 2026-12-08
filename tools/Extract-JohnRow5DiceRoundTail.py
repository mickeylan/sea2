"""Read only missing bounded dice helpers/round tail; never execute originals."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row5DiceRoundTail')
assert not out.exists(), 'Reuse retained packet rather than reread originals'
records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for ip,size in ((0x09c7,0x0a1e-0x09c7),(0x15f8,0x17e3-0x15f8),(0x1963,0x1bd0-0x1963)):
  offset=0x5200+16*0x2e09+ip
  f.seek(offset);data=f.read(size);assert len(data)==size
  records.append((ip,offset,data))
out.mkdir()
for ip,offset,data in records:
 p=out/f'{ip:04x}.bin';p.write_bytes(data)
 if ip!=0x1963:
  (out/f'{ip:04x}.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
prefix=Path('Builds/PortEntryEvidence/Facility1Row5RoundEntries/17e3.bin').read_bytes()
assert len(prefix)==384
joined=prefix+next(data for ip,offset,data in records if ip==0x1963)
p=out/'17e3-joined.bin';p.write_bytes(joined)
(out/'17e3-joined.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x17e3',str(p)]))
(out/'manifest.json').write_text(json.dumps([dict(segment=0x2e09,ip=ip,offset=offset,bytes=len(data),sha256=hashlib.sha256(data).hexdigest()) for ip,offset,data in records],indent=2)+'\n')
print('PASS readonly missing dice code bytes='+str(sum(len(data) for ip,offset,data in records))+'; retained384B17E3prefix joined; no original execution or round certification')
