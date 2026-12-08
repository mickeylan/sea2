"""Verify local extracted drink bank bounds, IDs, format bytes and glyph coverage."""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in
root=Path('Builds/PortEntryEvidence/DrinkResources')
b=(root/'drink-resources.bytes').read_bytes()
assert hashlib.sha256(b).hexdigest()=='72ce8343a2e2d92937eaecb89d3807a70d5c283bb0146751197b5dc02ca40340'
m=json.loads((root/'manifest.json').read_text(encoding='utf-8'))
assert m['sha256']==hashlib.sha256(b).hexdigest() and m['messages']==45
p=10;assert b[:8]==b'S2DRINK1';n=struct.unpack_from('<H',b,8)[0];assert n==60
records={};required=set()
for _ in range(n):
    kind,ident,size=struct.unpack_from('<BHH',b,p);p+=5
    assert size<256 and p+size<=len(b)
    raw=b[p:p+size];p+=size;assert (kind,ident) not in records;records[kind,ident]=raw
    if kind!=3:required.update(codes_in(raw))
assert sum(k==0 for k,i in records)==45
assert all((0,i) in records for i in [0x13,0x24,0x25,0x28,0x84,0x85,0x82,0x83,0x199,0x1a0,0x34e,0x34f,0x2e6,*range(0x7e,0x82),*range(0x181,0x189),*range(0x19a,0x1aa),*range(0x257,0x25c)])
g=struct.unpack_from('<H',b,p)[0];p+=2;codes=set()
for _ in range(g):
    code=struct.unpack_from('<H',b,p)[0];p+=30;assert code not in codes;codes.add(code)
assert p==len(b) and g==164 and codes==required
for r in m['records']:assert records[r['kind'],r['id']]==bytes.fromhex(r['raw'])
print('PASS drink bank5985B/60 bounded records/45 exact messageIDs/164 PAT/all pointer data+raw manifest equality; no original reads; renderer/business not certified')
