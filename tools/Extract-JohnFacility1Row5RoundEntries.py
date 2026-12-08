"""Bounded read-only row5 accepted-round code entries; never execute originals."""
from pathlib import Path
import json, hashlib, subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row5RoundEntries')
assert not out.exists(), 'Reuse retained packet; do not reread originals'
records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for ip,size in ((0x0695,456),(0x0a1e,139),(0x0b1e,70),(0x17e3,384)):
  offset=0x5200+16*0x2e09+ip
  f.seek(offset);data=f.read(size);assert len(data)==size
  records.append((ip,offset,data))
out.mkdir()
for ip,offset,data in records:
 p=out/f'{ip:04x}.bin';p.write_bytes(data)
 (out/f'{ip:04x}.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
# The tail starts inside an instruction: disassemble only with retained prefix.
prefix=Path('Builds/PortEntryEvidence/Facility1Row5InitialHelpers/0aa9.bin').read_bytes()[0x0ae0-0x0aa9:]
assert len(prefix)==62
p=out/'0ae0-joined.bin';p.write_bytes(prefix+next(d for ip,o,d in records if ip==0x0b1e))
(out/'0ae0-joined.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0xae0',str(p)]))
(out/'manifest.json').write_text(json.dumps([dict(segment=0x2e09,ip=ip,offset=offset,bytes=len(data),sha256=hashlib.sha256(data).hexdigest()) for ip,offset,data in records],indent=2)+'\n')
print('PASS read-only 1049B row5 accepted-round entries 2E09:0695/0A1E/missing0B1E/17E3; joined0AE0 retainedprefix; bounded windows NOT full rounds')
