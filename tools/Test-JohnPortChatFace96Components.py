"""Independent local raw-component composition; never reads originals."""
from pathlib import Path
import hashlib
import json
root = Path('Builds/PortEntryEvidence/ChatFace96Corrected')
m = json.loads((root/'manifest.json').read_text(encoding='utf-8'))
expected = [(320450,792,0,'copy'),(323618,1128,792,'copy'),
            (334802,432,504,'or'),(336098,576,696,'or'),(339770,456,1080,'or')]
planes = [0]*1920
for i,(offset,size,dest,mode) in enumerate(expected):
    r=m['reads'][i]
    assert (r['offset'],r['length'],r['destination'],r['mode'])==(offset,size,dest,mode)
    b=(root/('component%d.bin'%i)).read_bytes()
    assert len(b)==size and hashlib.sha256(b).hexdigest()==r['sha256']
    if mode=='copy':
        planes[dest:dest+size]=list(b)
    else:
        for j in range(size): planes[dest+j] |= b[j]
assert bytes(planes)==(root/'actor96.planes').read_bytes()
# Decode by bytes, planes then bit positions, unlike extraction's pixel loop.
pixels=bytearray(5120)
for cell in range(640):
    for plane in range(3):
        value=planes[cell*3+plane]
        for bit in range(8):
            if value & (128>>bit): pixels[cell*8+bit] |= 1<<plane
assert pixels==(root/'actor96.indices').read_bytes()
assert hashlib.sha256(pixels).hexdigest()=='44f9654cc67fe8b2c32f8ca1ad08415584af80e5461c608c95d6daf02d40147e'
old=Path('Builds/PortEntryEvidence/ChatFace96/actor96.indices').read_bytes()
assert hashlib.sha256(old).hexdigest()=='76acb5f7aa4cfc9412264a5efcbb450860e725bc624bbcf01ff6b3c3a3c1214a'
changed=sum(x!=y for x,y in zip(old,pixels))
assert changed>0
print('PASS actor96 five raw components/1920 plane bytes/5120 independently decoded pixels; changed pixels='+str(changed)+'; historical output preserved; no originals')
