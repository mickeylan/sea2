"""One-shot TABLE92 resolved row renderer, bounded static owner window only."""
from pathlib import Path
import hashlib,json,subprocess
out=Path('Builds/PortEntryEvidence/ServiceTable92Renderer')
if out.exists():raise RuntimeError('Evidence exists; do not repeat extraction')
m=json.loads(Path('Builds/PortEntryEvidence/ServiceTable92Metadata/manifest.json').read_text())
row=next(r for r in m if r['name']=='table92-row-callback')
assert row['rawHex']=='4d4eea0f'
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
    f.seek(0x3d350+0xa220)
    if f.read(4)!=bytes.fromhex(row['rawHex']):raise ValueError('Descriptor identity mismatch')
    start=0x4e4d;end=0x4f4d;f.seek(0x5200+0xfea*16+start);raw=f.read(end-start)
    if len(raw)!=256:raise ValueError('Truncated renderer owner')
out.mkdir();p=out/'row4e4d.bin';p.write_bytes(raw)
r=subprocess.run(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(start),str(p)],capture_output=True,check=True)
(out/'row4e4d.asm').write_bytes(r.stdout)
(out/'manifest.json').write_text(json.dumps(dict(cs=0xfea,start=start,end=end,bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest(),disassembler_exit=r.returncode),indent=2)+'\n')
print('PASS TABLE92 authenticated pointer -> FEA4E4D static256B ownerwindow; complete coverage requires return inspection/no original execution')
