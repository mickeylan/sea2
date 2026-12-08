"""Close only missing mode0 blit tail; reuse retained overlapping bytes."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row5BlitTail');assert not out.exists()
old=Path('Builds/PortEntryEvidence/native-snapshot-put042f.bin').read_bytes()
assert len(old)>=0x4ae-0x42f
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x5200+0x4ae);tail=f.read(55);assert len(tail)==55
code=old[0x44d-0x42f:0x4ae-0x42f]+tail
assert len(code)==0x4e5-0x44d
out.mkdir();p=out/'044d-mode0.bin';p.write_bytes(code)
(out/'044d-mode0.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x44d',str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=0,ip=0x44d,reused_bytes=len(code)-55,new_tail_ip=0x4ae,new_tail_bytes=55,new_tail_sha256=hashlib.sha256(tail).hexdigest(),joined_sha256=hashlib.sha256(code).hexdigest(),limits='Mode0 path only; jump table precedes retained entry; not other modes.'),indent=2)+'\n')
print('PASS reused retained044D..04AD + missing55B04AE..04E4 read-only; no original execution')
