"""Required AD79 callees only: bounded read-only MAIN code, never execute originals."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/SleepFleetHelpers');assert not out.exists()
# Retained AD79 direct calls establish these exact FEA targets. Keep windows
# individually bounded; disassembly may end midinstruction and is not a full owner proof.
spans=[('a605',0xa605,256),('a838',0xa838,208),('abd9',0xabd9,256)]
records=[];out.mkdir()
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,ip,size in spans:
  offset=0x5200+0xfea*16+ip;f.seek(offset);b=f.read(size);assert len(b)==size
  p=out/(name+'.bin');p.write_bytes(b)
  asm=subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]);(out/(name+'.asm')).write_bytes(asm)
  records.append(dict(segment=0xfea,ip=ip,offset=offset,bytes=size,sha256=hashlib.sha256(b).hexdigest()))
(out/'manifest.json').write_text(json.dumps(dict(reads=records),indent=2)+'\n')
print('PASS three bounded AD79 helper windows720B retained/disassembled; NOT complete callees/daily owner or sleep implementation')
