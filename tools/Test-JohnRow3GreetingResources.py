"""Retained-only6270 packet validation. Never reads originals."""
from pathlib import Path
import hashlib,json,struct
from Facility1Resources import codes_in
root=Path('Builds/PortEntryEvidence/Facility1Row3GreetingResources');m=json.loads((root/'manifest.json').read_text());b=(root/'greeting.bytes').read_bytes();assert len(b)==m['bytes']==1416 and hashlib.sha256(b).hexdigest()==m['sha256']=='e6667abc257614a5e164404d418ddc91076b8629899db006dd179e291a4a90ca';assert b[:8]==b'S2R3GRE1';at=10;assert struct.unpack_from('<H',b,8)[0]==5;raws=[]
for row in m['messages']:
 i,n=struct.unpack_from('<HH',b,at);at+=4;raw=b[at:at+n];at+=n;assert i==row['id'] and raw.hex()==row['raw'] and row['pointerAt']==2*i and int(row['pointer'],16)==row['offset'];raws.append(raw)
for key,n in [('countries',6),('jobs',7)]:
 assert struct.unpack_from('<H',b,at)[0]==n;at+=2
 for expected in m[key]:
  size=struct.unpack_from('<H',b,at)[0];at+=2;raw=b[at:at+size];at+=size;assert raw.hex()==expected;raws.append(raw)
assert m['jobs'][0]=='' and m['jobs'][1]==m['jobs'][2]
n=struct.unpack_from('<H',b,at)[0];at+=2;assert n==m['glyphs']==41 and len(b)-at==30*n;codes=[struct.unpack_from('<H',b,at+30*i)[0]for i in range(n)];assert codes==sorted(set(codes));needed=set()
for raw in raws:needed.update(codes_in(raw))
assert set(codes)==needed
assert len(bytes.fromhex(m['jobDirectory']))==14
print('PASS retained6270 1416B SHA/5MSG pointer-offset/raw bytes/6countries/7jobs-empty0-alias1and2/41exactPAT/no original reads')
