"""Required MENU0E callbacks only, read-only original; no saves or execution."""
from pathlib import Path
import hashlib,json
root=Path('Builds/PortEntryEvidence/ServiceCallbacks');assert not root.exists()
spans=[('service-gift',0x6bb1,0x6cd4),('inventory-gift',0x6cd4,0x6e4c),('appointment',0x713e,0x719f),('information',0x719f,0x7494),('relation-entry',0x7494,0x74b1)]
records=[];payloads=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,start,end in spans:
  offset=0x5200+0x1fd9*16+start;f.seek(offset);raw=f.read(end-start);assert len(raw)==end-start
  payloads.append((name,raw));records.append(dict(name=name,cs=0x1fd9,start=start,end=end,fileOffset=offset,bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest()))
root.mkdir()
for name,raw in payloads:(root/(name+'.bin')).write_bytes(raw)
(root/'manifest.json').write_text(json.dumps(records,indent=2)+'\n')
print('PASS required row4 five aligned callback windows '+str(sum(r['bytes'] for r in records))+'B retained with SHA256; no execution/saves/whole bank')
