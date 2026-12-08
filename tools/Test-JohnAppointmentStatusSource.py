"""Local aligned appointment dispatch: skip source jump-table DATA before decoding."""
from pathlib import Path
import hashlib,struct,subprocess
root=Path('Builds/PortEntryEvidence/ServiceHelpers');raw=(root/'appointment-positive.bin').read_bytes()
start=0x6e4c
jump=struct.unpack_from('<10H',raw,0x704b-start)
assert jump==(0x705f,0x705f,0x705f,0x7070,0x7081,0x708c,0x708c,0x708c,0x709d,0x70ae)
code=raw[0x705f-start:0x7070-start]
assert code==bytes.fromhex('8a441c9a9a5c000005040050b81e02eb4d')
p=root/'status705f.bin'
if p.exists():assert p.read_bytes()==code
else:p.write_bytes(code)
asm=subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x705f',str(p)])
p=root/'status705f.asm'
if p.exists():assert p.read_bytes()==asm
else:p.write_bytes(asm)
print('PASS exact10jump-table entries/status0-2 aligned17B: port selector5C9A+4 then append21E; SHA='+hashlib.sha256(code).hexdigest()+'; local only')
