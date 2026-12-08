"""One-shot name3 C94C: authenticated local4554/46E0 source and exact2.PAT28B.
Only MAIN filename7B then its exact2.PAT referenced glyph. No execution.
"""
from pathlib import Path
import hashlib,json,struct
base=Path('Builds/PortEntryEvidence');out=base/'ServiceGoodsName3';assert not out.exists()
raw=(base/'ServiceGoodsNames/names-raw.bytes').read_bytes();assert hashlib.sha256(raw).hexdigest()=='39f2dccf3e0ab27f416db71efbc80f7897c80848e8f9a3f5ee1229238f6f6420'
source=(base/'text-font.bin').read_bytes();assert source[0x466d-0x4554:0x4679-0x4554]==bytes.fromhex('807efeb07264807efed8775e')
assert source[0x47bf-0x4554:0x47c3-0x4554]==bytes.fromhex('ff36b0bd')
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x3d350+0xa269);filename=f.read(7);assert filename.split(b'\0')[0]==b'2.pat',filename.hex()
#4554: ((high+50)&FF)*188; low41..5A => low-41+0B.
slot=((0xc9+0x50)&255)*188+(0x4c-0x41)+11;assert slot==4722
offset=28*(slot-1)+8*((slot-1)//18)
with Path('F:/test/DHH2/2.PAT').open('rb') as f:
 f.seek(offset);glyph=f.read(28);assert len(glyph)==28
out.mkdir();(out/'filename.bin').write_bytes(filename);(out/'c94c.bin').write_bytes(glyph)
m=dict(code=0xc94c,slot=slot,offset=offset,filename=filename.hex(),glyphSHA=hashlib.sha256(glyph).hexdigest(),sourceSHA=hashlib.sha256(source).hexdigest())
(out/'manifest.json').write_text(json.dumps(m,indent=2)+'\n',encoding='utf-8')
print('PASS source4554-C94Cslot4722/46E0BDB0/MAINfilename7B/2.PATexact28B SHA='+m['glyphSHA']+'; no execution/wholebank/saves')
