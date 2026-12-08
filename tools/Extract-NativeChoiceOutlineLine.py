"""One-shot source line callback dependency for popup drag outline."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/NativeChoiceOutlineLine')
if out.exists():raise RuntimeError('Existing evidence; do not rerun')
known=Path('Builds/PortEntryEvidence/NativeChoiceDragOutline/outline1fed.bin').read_bytes()
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x5200+0x1fd9*16+0x1fed)
 if f.read(len(known))!=known:raise ValueError('Retained primitive mismatch')
 f.seek(0x5200+0x1fd9*16+0x1b15);raw=f.read(299)
 if len(raw)!=299:raise ValueError('Truncated line')
out.mkdir();p=out/'line1b15.bin';p.write_bytes(raw)
r=subprocess.run(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=6933',str(p)],capture_output=True,check=True)
(out/'line1b15.asm').write_bytes(r.stdout)
(out/'manifest.json').write_text(json.dumps(dict(cs='0x1fd9',ip='0x1b15',bytes=299,sha256=hashlib.sha256(raw).hexdigest(),rawHex=raw.hex(),exit=r.returncode),indent=2)+'\n',encoding='utf-8')
print('PASS bounded line299B/no original execution/whole-file read/hash')
