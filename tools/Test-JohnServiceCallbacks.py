"""Verify retained row4 aligned windows and produce local-only disassembly."""
from pathlib import Path
import hashlib,json,subprocess
root=Path('Builds/PortEntryEvidence/ServiceCallbacks')
rows=json.loads((root/'manifest.json').read_text())
assert len(rows)==5 and sum(r['bytes'] for r in rows)==1550
for r in rows:
 p=root/(r['name']+'.bin');raw=p.read_bytes()
 assert len(raw)==r['bytes']==r['end']-r['start'] and hashlib.sha256(raw).hexdigest()==r['sha256']
 assert r['cs']==0x1fd9 and r['fileOffset']==0x5200+16*r['cs']+r['start']
 asm=subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(r['start']),str(p)])
 dest=root/(r['name']+'.asm')
 if dest.exists():assert dest.read_bytes()==asm
 else:dest.write_bytes(asm)
source=(root/'service-gift.bin').read_bytes()
assert source[0x6c24-0x6bb1:0x6c33-0x6bb1]==bytes.fromhex('b83801509afc7f00005b9a0b49ea0f')
source=(root/'inventory-gift.bin').read_bytes()
assert source[0x6e41-0x6cd4:0x6e46-0x6cd4]==bytes.fromhex('9a6d790000')
source=(root/'appointment.bin').read_bytes()
assert source[0x7192-0x713e:0x7197-0x713e]==bytes.fromhex('b81502ebc0')
print('PASS required5 callback windows1550B/hash/address invariants/aligned source138-ACK,inventory-owned796D,appointment215; local ASM generated; not actual route proof')
