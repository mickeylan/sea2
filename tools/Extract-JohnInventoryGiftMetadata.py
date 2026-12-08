"""Required TABLE8D/config, item path and formatting strings only, read-only MAIN."""
from pathlib import Path
import hashlib,json
root=Path('Builds/PortEntryEvidence/InventoryGiftMetadata');assert not root.exists()
fixed=[('table0d',0x10a8+13*10,10),('row0d',0xa1d8+13*4,4),('category-pointers',0x962,32)]
strings=[('item-path',0xa1a),('header',0xb0e4),('header-suffix',0xb0ed),('detail-prefix',0xb11a)]
records=[];payloads=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 def take(name,at,size=None):
  f.seek(0x3d350+at)
  if size is not None:
   raw=f.read(size);assert len(raw)==size
  else:
   out=bytearray()
   for _ in range(128):
    b=f.read(1);assert b
    out+=b
    if b==b'\0':break
   else:raise AssertionError('bounded C string unterminated')
   raw=bytes(out)
  records.append(dict(name=name,ds=at,bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest(),hex=raw.hex()));payloads.append((name,raw));return raw
 for name,at,size in fixed:take(name,at,size)
 for name,at in strings:take(name,at)
 table=payloads[2][1]
 for i in (10,11):take('category'+str(i),int.from_bytes(table[2*i:2*i+2],'little'))
root.mkdir()
for name,raw in payloads:(root/(name+'.bin')).write_bytes(raw)
(root/'manifest.json').write_text(json.dumps(records,indent=2)+'\n')
print('PASS required inventory gift '+str(sum(r['bytes'] for r in records))+'B config/row/path/formats/categories; no save/execution/whole bank')
