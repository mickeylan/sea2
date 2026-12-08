"""Independent local checks for required row4 resources; not business acceptance."""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in
root=Path('Builds/PortEntryEvidence/ServicePresentation');m=json.loads((root/'manifest.json').read_text())
owner=(root/'record7eac.bin').read_bytes();assert len(owner)==90 and hashlib.sha256(owner).hexdigest()==m['ownerSHA']=='6088108a4a572c3fc0a6fcd9007b7d56945f43f7a44858a046c4ed7332ee5a65'
assert owner[:8]==bytes.fromhex('558bec5053b014b2')
assert owner[0x7eb1-0x7eac:0x7eb5-0x7eac]==bytes.fromhex('b014b2c0')
assert owner[0x7eb9-0x7eac:0x7ebf-0x7eac]==bytes.fromhex('b81600bad000')
assert owner[0x7ec9-0x7eac:0x7ecd-0x7eac]==bytes.fromhex('b86a8b50')
assert owner[0x7ed4-0x7eac:0x7ed8-0x7eac]==bytes.fromhex('8be55dcb')
b=(root/'message138.bytes').read_bytes();assert hashlib.sha256(b).hexdigest()==m['bankSHA']=='2304dbf54c7864d50a03601185461b09ecee0a6818a0d3c7b922271c81273199'
assert b[:8]==b'S2SVMSG1';ident,n=struct.unpack_from('<HH',b,8);assert ident==0x138
raw=b[12:12+n];assert raw.hex()==m['message']['raw'] and 0 not in raw
p=12+n;count=struct.unpack_from('<H',b,p)[0];p+=2;assert count==16==len(m['glyphs']);codes=[]
for expected in m['glyphs']:
 code=struct.unpack_from('<H',b,p)[0];glyph=b[p+2:p+30];p+=30
 assert code==expected['code'] and len(glyph)==28 and hashlib.sha256(glyph).hexdigest()==expected['sha256'];codes.append(code)
assert p==len(b) and set(codes)==set(codes_in(raw))
print('PASS row4 local7EAC90B/5 sourceframe-portrait-format-return opcodes/MSG138 exact bytes/16PAT hashes/fullbounds; no business/Player certification')
