"""Local-only independent bounds/raw coverage/known-actor composition checks."""
from pathlib import Path
import hashlib
import json
root=Path('Builds/PortEntryEvidence/GeneratedPortraitComponents')
m=json.loads((root/'manifest.json').read_text(encoding='utf-8'))
assert m['readCount']==252 and m['totalReadBytes']==173376 and m['span']==[0x476a2,0x71be2]
# Independent source cumulative layout, not imported from extraction code.
sizes=[792,1128,432,576,456];counts=[8,8,8,4,8];destinations=[0,792,504,696,1080]
records={};cursor=0x476a2
for s in range(7):
    for c in range(5):
        for i in range(counts[c]):
            r=m['records'][len(records)]
            assert [r['style'],r['component'],r['selector'],r['offset'],r['length'],r['destination']]==[s,c,i,cursor,sizes[c],destinations[c]]
            assert r['mode']==('copy' if c<2 else 'or')
            b=(root/r['file']).read_bytes();assert len(b)==sizes[c] and hashlib.sha256(b).hexdigest()==r['sha256']
            records[s,c,i]=b;cursor+=len(b)
assert cursor==0x71be2
# Known corrected actor96 independently ties this new domain to original five reads.
face=0xdd04;indices=[face&7,(face>>3)&7,(face>>8)&7,(face>>6)&3,(face>>11)&7]
p=bytearray(records[1,0,indices[0]]+records[1,1,indices[1]])
assert len(p)==1920
for c in range(2,5):
    for i,b in enumerate(records[1,c,indices[c]]): p[destinations[c]+i]|=b
assert p==Path('Builds/PortEntryEvidence/ChatFace96Corrected/actor96.planes').read_bytes()
# Each source selector participates at least once in a legal generated-face choice.
seen=set()
for f in range(0x3fff):
    selected=(f&7,(f>>3)&7,(f>>8)&7,(f>>6)&3,(f>>11)&7)
    for c,i in enumerate(selected): seen.add((c,i))
assert len(seen)==36
print('PASS generated252 raw hashes/exactcontiguousbounded173376B/all16383 face choices cover36selectors/knownactor96 five-component composition; no original access/business acceptance')
