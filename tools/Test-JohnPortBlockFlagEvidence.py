"""Independent bounded slot3 source interpreter; retained bytes only, not game execution."""
from pathlib import Path
import hashlib,json
root=Path('Builds/PortEntryEvidence/PortBlockFlags')
code={}
# Pin original identities independently of editable manifest declarations.
for name,manifest,start,end,sha in [
    ('slot3-5d6-616.bin','manifest.json',0x5d6,0x616,'1a31a59d63cdaf46274732d93f60cf657c55861f4834e4f44a14c2051603002d'),
    ('slot3-615-626.bin','tail-manifest.json',0x615,0x626,'dd4b9a079a8e9d612fc103c53b223d3c43d2b74979c91c586388ecbea8789b0f')]:
    m=json.loads((root/manifest).read_text(encoding='utf-8'));b=(root/name).read_bytes()
    assert m['source']=='SNR1.DAT' and m['start']==start and m['endExclusive']==end
    assert len(b)==m['length']==end-start and hashlib.sha256(b).hexdigest()==m['sha256']==sha
    for i,v in enumerate(b):
        at=m['start']+i
        assert at not in code or code[at]==v
        code[at]=v
assert Path('Builds/PortEntryEvidence/SNR1-slot3-initial-terminal77a.bin').read_bytes()==b'\xf2'
code[0x77a]=0xf2

def run(flags):
    pc=0x5d6;slot=face=message=None;waits=[];result=1
    for _ in range(64):
        op=code[pc];pc+=1
        if op in (0xac,0xad):
            bit=code[pc];target=256*code[pc+1]+code[pc+2]+0x32;pc+=3
            if bool(flags&(1<<bit))==(op==0xac):pc=target
        elif op==0x0c:
            assert [code[pc+i] for i in range(3)]==[63,0,1];pc+=3
        elif op==0xc0:slot=code[pc];pc+=1
        elif op in (0xc8,0xcc):
            value=256*code[pc]+code[pc+1];pc+=2
            if op==0xc8:message=value
            else:face=value
        elif op==0xc7:waits.append((message,slot,face))
        elif op==0xfe:pc=256*code[pc]+code[pc+1]+0x32
        elif op==0xf8:result=0
        elif op==0xf2:return waits,result
        else:raise AssertionError((hex(pc-1),hex(op)))
    raise AssertionError('budget')
for flag in (0x2b,0x3b):assert run(flag)==([(0x88,0,None),(0x89,2,0)],0)
# AC07 at60A skips89 when bit7 is set; AD07 at615 then selects8A.
for flag in (0xab,0xbb):assert run(flag)==([(0x88,0,None),(0x8a,2,0)],0)
print('PASS retained slot3 2B/3B identical88-89/twoACK/return0; AB/BB different8A-not89 NOT admitted; bit4 preserved/sourcebranch ignoresbit4; bounded interpreter not natural Player')
