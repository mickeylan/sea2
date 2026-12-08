"""One-shot bounded tails for source outline line/XOR dependencies."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/NativeChoiceOutlineTail')
if out.exists():raise RuntimeError('Existing evidence; do not rerun')
spans=[('line-tail',0x1fd9,0x1c40,0x1c80),('xor-b33',0,0xb33,0xb8c)]
rows=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 known=Path('Builds/PortEntryEvidence/NativeChoiceOutlineLine/line1b15.bin').read_bytes();f.seek(0x5200+0x1fd9*16+0x1b15)
 if f.read(len(known))!=known:raise ValueError('Retained dependency mismatch')
 for name,cs,ip,end in spans:
  f.seek(0x5200+cs*16+ip);raw=f.read(end-ip)
  if len(raw)!=end-ip:raise ValueError('Truncated dependency')
  rows.append((name,cs,ip,raw))
out.mkdir();manifest=[]
for name,cs,ip,raw in rows:
 p=out/(name+'.bin');p.write_bytes(raw)
 r=subprocess.run(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+str(ip),str(p)],capture_output=True,check=True);(out/(name+'.asm')).write_bytes(r.stdout)
 manifest.append(dict(name=name,cs=hex(cs),ip=hex(ip),bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest(),rawHex=raw.hex(),exit=r.returncode))
(out/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
print('PASS bounded outline tails153B/no original execution or whole-file read/hash')
