"""Pack only retained protagonist resources; never access original files."""
from pathlib import Path
import json, hashlib, struct
p=json.loads(Path('Builds/PortOperationEvidence/ProtagonistResources/resources.json').read_text())
assert p['ownerSHA']=='d004920db49c0c469da6568d0e134e158e3e04fe7c88ee3721146cc39b6161b7'
b=bytearray(b'S2PRINF1')
assert len(p['records'])==9 and len(p['glyphs'])==16
b+=struct.pack('<H',len(p['records']))
for r in p['records']:
 raw=bytes.fromhex(r['raw']);b+=struct.pack('<HH',r['id'],len(raw))+raw
b+=struct.pack('<H',len(p['glyphs']))
for g in p['glyphs']:
 raw=bytes.fromhex(g['raw']);assert len(raw)==28 and hashlib.sha256(raw).hexdigest()==g['sha256'];b+=struct.pack('<H',g['code'])+raw
Path('Assets/StreamingAssets/OriginalCity/john-protagonist-information.bytes').write_bytes(b)
print('PASS local-only protagonist bank '+str(len(b))+'B SHA='+hashlib.sha256(b).hexdigest())
