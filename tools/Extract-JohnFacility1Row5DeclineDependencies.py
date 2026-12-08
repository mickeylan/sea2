"""Small source fragments required by initial decline, never original execution."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row5DeclineDependencies')
assert not out.exists(), 'Reuse retained evidence instead of rereading'
records=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for seg,ip,size in ((0x2e09,0x008e,29),(0,0x055e,20),(0,0x747a,128)):
  offset=0x5200+16*seg+ip;f.seek(offset);data=f.read(size);assert len(data)==size
  records.append((seg,ip,offset,data))
 f.seek(0x3d350+0xb54b);raw=f.read(128);assert b'\0' in raw
 text=raw[:raw.index(0)+1]
out.mkdir()
for seg,ip,offset,data in records:
 p=out/f'{seg:04x}-{ip:04x}.bin';p.write_bytes(data)
 (out/f'{seg:04x}-{ip:04x}.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]))
(out/'b54b.bin').write_bytes(text)
manifest={'code':[dict(segment=s,ip=i,offset=o,bytes=len(b),sha256=hashlib.sha256(b).hexdigest()) for s,i,o,b in records],'text':dict(ds=0xb54b,offset=0x3d350+0xb54b,bytes=len(text),hex=text.hex(),sha256=hashlib.sha256(text).hexdigest()),'limits':'Bounded windows only; inspect actual instruction extents/callees. No full rounds.'}
(out/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
print('PASS bounded decline source29+20+128B and B54B NUL string',text.hex(),'; NOT initial decline implementation')
