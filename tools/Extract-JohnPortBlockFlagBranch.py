"""One-shot bounded read-only source closure for slot3 flags; never execute originals."""
from pathlib import Path
import hashlib, json
out = Path('Builds/PortEntryEvidence/PortBlockFlags')
assert not out.exists(), 'One-shot evidence already exists; do not rerun'
prior = Path('Builds/PortEntryEvidence/SNR1-DAT-entrances-591-5f0.bin').read_bytes()
assert hashlib.sha256(prior).hexdigest() == '2abe40dd3650f315fd822c26d3e84c0f166dbd871ef6e4c428a94d1245fa9d18'
with Path('F:/test/DHH2/SNR1.DAT').open('rb') as f:
    f.seek(0x5d6)
    raw = f.read(0x40)
assert len(raw) == 0x40 and raw[:0x1a] == prior[0x45:0x5f], 'Retained prefix differs'
assert raw[0x2c:0x3f].hex() == 'c000c80088c7ac0705e3c002cc0000c80089c7', 'Retained exporter script differs'
out.mkdir()
(out/'slot3-5d6-616.bin').write_bytes(raw)
(out/'manifest.json').write_text(json.dumps({'source':'SNR1.DAT','start':0x5d6,'endExclusive':0x616,'length':len(raw),'sha256':hashlib.sha256(raw).hexdigest(),'hex':raw.hex(),'scope':'bounded original read only; no original execution; terminal and flag routing require interpretation'},indent=2)+'\n',encoding='utf-8')
print('PASS bounded slot3 source64B prefix-authenticated/exporter-script-authenticated; '+raw.hex())
