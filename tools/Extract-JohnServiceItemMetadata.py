"""Referenced6710 resources only: item file path at0A74 plus five bounded formats.
Reads required MAIN fragments only, never item bank until exact needed records known.
"""
from pathlib import Path
import hashlib,json
out=Path('Builds/PortEntryEvidence/ServiceItemMetadata');assert not out.exists()
rows=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for name,address in [('item-path',0xa74),('control',0xb910),('name-format',0xb917),('category-format',0xb91a),('quality-format',0xb921),('description-format',0xb92a)]:
  f.seek(0x3d350+address);raw=bytearray()
  for _ in range(256):
   b=f.read(1);assert b
   if b==b'\0':break
   raw+=b
  else:raise ValueError('Bounded source string '+name)
  rows.append(dict(name=name,address=address,rawHex=bytes(raw).hex(),sha256=hashlib.sha256(raw).hexdigest()))
out.mkdir();(out/'manifest.json').write_text(json.dumps(rows,indent=2)+'\n')
print('PASS six exactly referenced bounded item path/formats '+str(sum(len(bytes.fromhex(r['rawHex'])) for r in rows))+'B retained; original read-only/no execution/saves')
