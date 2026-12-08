"""2E09:5FEF natural statuses0..2 dispatch pointers only; never execute."""
from pathlib import Path
import json,hashlib,struct
out=Path('Builds/PortEntryEvidence/PortDailyArrivalDispatch');assert not out.exists();out.mkdir()
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:f.seek(0x3d350+0xb8ae);b=f.read(12)
assert len(b)==12;(out/'b8ae.bin').write_bytes(b);targets=[dict(status=n,ip=struct.unpack_from('<H',b,4*n)[0],segment=struct.unpack_from('<H',b,4*n+2)[0]) for n in range(3)]
(out/'manifest.json').write_text(json.dumps(dict(source='2E09:5FEF',offset=0x3d350+0xb8ae,bytes=12,sha256=hashlib.sha256(b).hexdigest(),targets=targets),indent=2)+'\n');print('PASS required arrivaldispatch12B '+repr(targets)+'; no target execution')
