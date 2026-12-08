"""One-shot missing0000:00AA register-preservation dependency for719F3."""
from pathlib import Path
import hashlib,json,subprocess
base=Path('Builds/PortEntryEvidence');out=base/'ServiceType3Seek';assert not out.exists()
owner=(base/'ServiceCallbacks/information.bin').read_bytes();assert hashlib.sha256(owner).hexdigest()=='a7c3147b152b6ea10799c34fabd4eb5d83a7322c5d262c9fb76b93b1626c1daf'
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x5200+0xaa);raw=f.read(128);assert len(raw)==128
out.mkdir();p=out/'seek00aa.bin';p.write_bytes(raw)
(out/'seek00aa.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0xaa',str(p)]))
(out/'manifest.json').write_text(json.dumps(dict(cs=0,start=0xaa,bytes=128,fileOffset=0x52aa,sha256=hashlib.sha256(raw).hexdigest()),indent=2)+'\n',encoding='utf-8')
print('PASS bounded0000:00AA128B retained/source-reviewpending/no execution/saves/wholeMAIN')
