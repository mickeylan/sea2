"""One-shot static 1FD9:1FED outline primitive; never executes source."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/NativeChoiceDragOutline')
if out.exists():raise RuntimeError('Existing evidence; do not rerun')
known=Path('Builds/PortEntryEvidence/NativeChoiceDragOwner/drag3c3c.bin').read_bytes()
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x5200+0xfea*16+0x3c3c)
 if f.read(len(known))!=known:raise ValueError('Retained owner mismatch')
 f.seek(0x5200+0x1fd9*16+0x1fed);raw=f.read(128)
 if len(raw)!=128:raise ValueError('Truncated primitive')
out.mkdir();p=out/'outline1fed.bin';p.write_bytes(raw)
r=subprocess.run(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=8173',str(p)],capture_output=True,check=True)
(out/'outline1fed.asm').write_bytes(r.stdout)
(out/'manifest.json').write_text(json.dumps(dict(cs='0x1fd9',ip='0x1fed',bytes=128,sha256=hashlib.sha256(raw).hexdigest(),rawHex=raw.hex(),exit=r.returncode),indent=2)+'\n',encoding='utf-8')
print('PASS bounded outline128B/no original execution/whole-file read/hash')
