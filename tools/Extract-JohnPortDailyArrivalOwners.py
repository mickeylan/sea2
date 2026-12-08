"""Required5FEFstatus0..2 source callback windows from exact dispatch12B."""
from pathlib import Path
import struct,json,hashlib,subprocess
root=Path('Builds/PortEntryEvidence');out=root/'PortDailyArrivalOwners';assert not out.exists();out.mkdir();table=(root/'PortDailyArrivalDispatch/b8ae.bin').read_bytes();targets=[struct.unpack_from('<HH',table,4*n) for n in range(3)];items=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 for i,(ip,seg) in enumerate(targets):
  n=(targets[i+1][0]-ip) if i<2 else 0x5fef-ip
  assert seg==0x2e09 and 0<n<512;at=0x5200+16*seg+ip;f.seek(at);b=f.read(n);assert len(b)==n;p=out/('%04x.bin'%ip);p.write_bytes(b);(out/('%04x.asm'%ip)).write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma='+hex(ip),str(p)]));items.append(dict(segment=seg,ip=ip,bytes=n,offset=at,sha256=hashlib.sha256(b).hexdigest()))
(out/'manifest.json').write_text(json.dumps(items,indent=2)+'\n');print('PASS exact required arrivalstatus0..2 callbacks'+str(sum(item['bytes'] for item in items))+'B sourceonly; no originalexecution/saves/unrelatedrecords')
