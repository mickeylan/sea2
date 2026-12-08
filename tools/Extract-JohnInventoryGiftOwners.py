"""Read only two required inventory-gift owners; no saves or original execution."""
from pathlib import Path
import hashlib,json,subprocess
root=Path('Builds/PortEntryEvidence/InventoryGiftOwners')
assert not root.exists()
spans=[('confirmation95b0',0x1fd9,0x95b0,0x96b0),('filter32ca',0xfea,0x32ca,0x3343)]
records=[];payloads=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,cs,start,end in spans:
  offset=0x5200+cs*16+start;f.seek(offset);raw=f.read(end-start);assert len(raw)==end-start
  payloads.append((name,start,raw));records.append(dict(name=name,cs=cs,start=start,end=end,fileOffset=offset,bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest()))
root.mkdir()
for name,start,raw in payloads:
 path=root/(name+'.bin');path.write_bytes(raw)
 result=subprocess.run(['/usr/bin/objdump','-D','-b','binary','-m','i8086','-M','intel',f'--adjust-vma={start}',str(path)],capture_output=True,text=True,check=True)
 (root/(name+'.asm')).write_text(result.stdout)
(root/'manifest.json').write_text(json.dumps(records,indent=2)+'\n')
print('PASS retained bounded inventory95B0/filter32CA '+str(sum(r['bytes'] for r in records))+'B with hashes/aligned entry; no original execution/save/whole-bank read')
