"""One-shot TABLE92 title18 and6710 MENU22 quality strings; no live candidate assumed."""
from pathlib import Path
import hashlib,json,struct
out=Path('Builds/PortEntryEvidence/ServiceTable92Menus')
if out.exists():raise RuntimeError('Evidence exists; never repeat successful extraction')
rows=[]
def take(f,offset,size,label):
    f.seek(offset);b=f.read(size)
    if len(b)!=size:raise ValueError('Truncated '+label)
    rows.append(dict(name=label,offset=offset,bytes=size,rawHex=b.hex(),sha256=hashlib.sha256(b).hexdigest()))
    return b
with Path('F:/test/DHH2/MENU.DAT').open('rb') as f:
    p=take(f,0x44,4,'menu22-pointer');start,end=struct.unpack('>HH',p)
    if not 2<end-start<512:raise ValueError('Quality record bounds')
    quality=take(f,start,end-start,'menu22-quality-record')
    if quality[-1]!=0:raise ValueError('Quality terminator')
    q=quality[2:].split(b'\0')[:-1]
    if len(q)!=5 or any(not s for s in q):raise ValueError('Expected five quality strings indexed by unsignedbyte/25')
    p=take(f,0x5e,4,'menu2f-pointer');start,end=struct.unpack('>HH',p)
    if not 2<end-start<1024:raise ValueError('Title directory bounds')
    f.seek(start+2);at=start+2
    for i in range(19):
        begin=at;raw=bytearray()
        while at<end:
            b=f.read(1);at+=1
            if len(b)!=1:raise ValueError('Truncated title directory')
            if b==b'\0':break
            raw+=b
        else:raise ValueError('Unterminated title')
        if i==18:
            if not raw:raise ValueError('Empty TABLE92 title')
            b=bytes(raw)+b'\0';rows.append(dict(name='table92-title18',offset=begin,bytes=len(b),rawHex=b.hex(),sha256=hashlib.sha256(b).hexdigest()))
out.mkdir();(out/'manifest.json').write_text(json.dumps(rows,indent=2)+'\n')
print('PASS TABLE92 title18/'+str(len(q))+' MENU22 quality strings/bounded pointers+referenced records; NOT candidate selection/COLONY/artwork or playable business')
