"""Read only missing dice classification/comparison/roll dependencies, no execution."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row5DiceRollHelpers')
assert not out.exists(), 'Reuse retained evidence rather than reread originals'
ip=0x0ce4;size=0x15f8-ip;offset=0x5200+16*0x2e09+ip
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(offset);data=f.read(size);assert len(data)==size
prefix=Path('Builds/PortEntryEvidence/Facility1Row5InitialHelpers/0b64.bin').read_bytes()[0x0c89-0x0b64:]
assert len(prefix)==0x0ce4-0x0c89
out.mkdir();(out/'0ce4.bin').write_bytes(data)
p=out/'0c89-joined.bin';p.write_bytes(prefix+data)
(out/'0c89-joined.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0xc89',str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=0x2e09,ip=ip,offset=offset,bytes=size,sha256=hashlib.sha256(data).hexdigest(),retained_prefix_bytes=len(prefix)),indent=2)+'\n')
print('PASS readonly missing dice dependencies '+str(size)+'B classification0D07/comparison0ECB/roll13E1 contiguous closure; no original execution or business claim')
