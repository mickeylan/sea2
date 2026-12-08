"""One-shot continuation of retained slot3 branch, read-only, no original execution."""
from pathlib import Path
import hashlib, json
out=Path('Builds/PortEntryEvidence/PortBlockFlags')
assert not (out/'slot3-615-626.bin').exists(), 'Successful extractor must not rerun'
m=json.loads((out/'manifest.json').read_text(encoding='utf-8'))
p=(out/'slot3-5d6-616.bin').read_bytes()
assert len(p)==64 and hashlib.sha256(p).hexdigest()==m['sha256'] and p[-1]==0xad
with Path('F:/test/DHH2/SNR1.DAT').open('rb') as f:
    f.seek(0x615)
    raw=f.read(0x11)
assert len(raw)==0x11 and raw[0]==p[-1]
(out/'slot3-615-626.bin').write_bytes(raw)
(out/'tail-manifest.json').write_text(json.dumps({'source':'SNR1.DAT','start':0x615,'endExclusive':0x626,'length':len(raw),'sha256':hashlib.sha256(raw).hexdigest(),'hex':raw.hex(),'scope':'bounded continuation through next branch target626; decode before claims'},indent=2)+'\n',encoding='utf-8')
print('PASS bounded slot3 tail17B authenticatedoverlap; '+raw.hex())
