"""One-shot remaining name3 glyph9664, exact1.PAT28B only."""
from pathlib import Path
import hashlib,json
from Facility1Resources import font_slot,font_offset
base=Path('Builds/PortEntryEvidence');out=base/'ServiceGoodsName3Remaining';assert not out.exists()
raw=(base/'ServiceGoodsNames/names-raw.bytes').read_bytes();assert hashlib.sha256(raw).hexdigest()=='39f2dccf3e0ab27f416db71efbc80f7897c80848e8f9a3f5ee1229238f6f6420'
slot=font_slot(0x9664);offset=font_offset(slot)
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 f.seek(offset);g=f.read(28);assert len(g)==28
out.mkdir();(out/'9664.bin').write_bytes(g);m=dict(code=0x9664,slot=slot,offset=offset,sha256=hashlib.sha256(g).hexdigest())
(out/'manifest.json').write_text(json.dumps(m,indent=2)+'\n',encoding='utf-8')
print('PASS remaining9664 exact1.PAT28B SHA='+m['sha256']+'; no MAIN/originalexecution/saves')
