"""Read only the source-referenced seven-style generated portrait components.
User clarified required original fragment reads are allowed; never executes originals.
"""
from pathlib import Path
import hashlib
import json
import argparse

OUT=Path('Builds/PortEntryEvidence/GeneratedPortraitComponents')
LAYOUT=((0,792,8,0,'copy'),(0x18c0,1128,8,792,'copy'),
        (0x3c00,432,8,504,'or'),(0x4980,576,4,696,'or'),(0x5280,456,8,1080,'or'))
def sha(b): return hashlib.sha256(b).hexdigest()
def extract(authorized=False):
    if not authorized: raise PermissionError('Use --authorized-required-components for the user-approved read-only resource extraction')
    if OUT.exists(): raise FileExistsError('Existing outputs: verify locally, do not reread originals')
    evidence=Path('Builds/PortEntryEvidence')
    assert sha((evidence/'chat-generated-face7bb5.bin').read_bytes())=='1ed79b354526d9c5711be16dd03ee3b9c14c9ef97a32e76766c2918c415acccb'
    assert sha((evidence/'chat-face-source7b0a.bin').read_bytes())=='088d812fb1ba6030fc91a0e549a563ce378b53af538a0c7bb9f28db060a720da'
    requests=[]
    for style in range(7):
        base=0x476a2+style*0x60c0
        for component,(offset,size,count,dest,mode) in enumerate(LAYOUT):
            for selector in range(count):
                requests.append(dict(style=style,component=component,selector=selector,offset=base+offset+selector*size,length=size,destination=dest,mode=mode))
    assert len(requests)==252 and sum(r['length'] for r in requests)==173376
    end=0x476a2
    for r in requests:
        assert r['offset']==end
        end+=r['length']
    assert end==0x71be2
    contents=[]
    with Path('F:/test/DHH2/KAO.LZW').open('rb') as f:
        for r in requests:
            f.seek(r['offset']);raw=f.read(r['length']);assert len(raw)==r['length']
            r['sha256']=sha(raw)
            r['file']='s%d-c%d-i%d.bin'%(r['style'],r['component'],r['selector'])
            contents.append(raw)
    OUT.mkdir(parents=True,exist_ok=False)
    for r,b in zip(requests,contents): (OUT/r['file']).write_bytes(b)
    (OUT/'manifest.json').write_text(json.dumps(dict(source='KAO.LZW bounded7E15/7CB9/7BB5 components; not whole file',readCount=252,totalReadBytes=173376,span=[0x476a2,0x71be2],records=requests,limitations='Resources only; no business or Player acceptance'),indent=2)+'\n',encoding='utf-8')
    print('PASS generated portraits252 bounded source reads/173376B/7styles/36components each; no original execution/saves/wholebank access; independent verification required')
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--authorized-required-components',action='store_true');a=p.parse_args();extract(a.authorized_required_components)
