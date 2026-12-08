"""Read-only bounded FEA3F50 selector navigation window; never execute originals."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/Facility1Row5DiceSelection')
assert not out.exists(), 'Reuse retained selection evidence'
start,end=0x3f50,0x442d
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x5200+16*0xfea+start); data=f.read(end-start)
assert len(data)==end-start
out.mkdir()
p=out/'3f50.bin';p.write_bytes(data)
(out/'3f50.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x3f50',str(p)]))
old=Path('Builds/PortEntryEvidence/chat-table-highlight33d8.bin')
(out/'33d8.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x33d8',str(old)]))
(out/'manifest.json').write_text(json.dumps(dict(segment=0xfea,ip=start,bytes=len(data),sha256=hashlib.sha256(data).hexdigest(),retained_highlight='chat-table-highlight33d8.bin',scope='Dice4684 BL81 navigation; source only, not playable selection'),indent=2)+'\n')
print('PASS bounded readonly FEA3F50..442D selection navigation retained '+str(len(data))+'B; disassembled already retained33D8, no original execution')
