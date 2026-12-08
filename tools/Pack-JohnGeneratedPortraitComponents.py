"""Pack already extracted generated-face components; no originals."""
from pathlib import Path
import hashlib,json,struct
root=Path('Builds/PortEntryEvidence/GeneratedPortraitComponents')
m=json.loads((root/'manifest.json').read_text(encoding='utf-8'))
b=bytearray(b'S2GENPF1'+struct.pack('<H',252))
assert len(m['records'])==252
for r in m['records']:
    raw=(root/r['file']).read_bytes()
    assert len(raw)==r['length'] and hashlib.sha256(raw).hexdigest()==r['sha256']
    b+=struct.pack('<BBBHH',r['style'],r['component'],r['selector'],r['length'],r['destination'])+raw
assert len(b)==175150
out=Path('Assets/StreamingAssets/OriginalCity/john-generated-portraits.bytes')
assert not out.exists(),'Do not overwrite an unreviewed bank'
out.write_bytes(b)
assert out.read_bytes()==b
print('PASS generatedportrait bank175150B/252 localcomponents/SHA='+hashlib.sha256(b).hexdigest()+'; no original access')
