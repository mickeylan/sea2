"""Bounded remaining port-NPC MESSAGE/PAT extraction; MAIN static string parameters.
No CHAR/DATA/MES/OPEN/save reads and no original execution.
"""
from pathlib import Path
import hashlib,json,struct
ROOT=Path('F:/test/DHH2')
def sha(b): return hashlib.sha256(b).hexdigest()
def pinned(name,h):
    b=(ROOT/name).read_bytes();assert sha(b)==h,name;return b
main=pinned('MAIN.EXE','16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806')
msg=pinned('MESSAGE.DAT','f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8')
font=pinned('1.PAT','c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c')
ds=main[0x3d350:];ids=list(range(0x242,0x246))+list(range(0x268,0x26b))+list(range(0x26e,0x277))+[0x280,0x281]
records=[];strings=[];codes=set()
def collect(raw):
    i=0
    while i<len(raw):
        if raw[i]==10:i+=1;continue
        if raw[i:i+2]==b'%s':i+=2;continue
        assert raw[i]>=0x81 and i+1<len(raw),raw.hex()
        codes.add(raw[i]*256+raw[i+1]);i+=2
for id in ids:
    p=struct.unpack_from('>H',msg,id*2)[0];e=msg.index(0,p,p+512);raw=msg[p:e];collect(raw)
    records.append(dict(id=id,offset=p,hex=raw.hex()))
# Current port0 name; all16 actor subtypes; both flag-prefix strings;
# 25 bounded names in the 65-record 5892..5E28 descriptor array (5C7A/5C8A);
# do not confuse the separate trade goods catalog size with this array.
# Only the current port's specialty table entry is included.
pointers=[0x5f58,0x8b0c,0x8b13]+[struct.unpack_from('<H',ds,0x8de+2*i)[0] for i in range(16)]
assert (0x5e28-0x5892)//22==65
pointers += [0x5892+22*(40+i) for i in range(25)]
special=ds[0x6a80+0x1a]
if special!=255:pointers.append(struct.unpack_from('<H',ds,0x728+2*special)[0])
for p in sorted(set(pointers)):
    e=ds.index(0,p,p+128);raw=ds[p:e];collect(raw);strings.append(dict(pointer=p,hex=raw.hex()))
def slot(code):
    hi,lo=code>>8,code&255
    if hi==0x82 and 0xa0<=lo<=0xf3:return ((lo+0x60)&255)+235
    assert hi==0x81 or (0x92<=hi<=0xaf and code<=0xaf68),hex(code)
    if 0x30<=lo<=0x39:t=lo-0x30+1
    elif 0x41<=lo<=0x5a:t=lo-0x41+11
    elif 0x61<=lo<=0x7a:t=lo-0x61+37
    elif 0x80<=lo<=0xfd:t=lo-0x80+63
    else:raise ValueError(hex(code))
    return t if hi==0x81 else (hi-0x92)*188+590+t
payload=b'S2NMSG02'+struct.pack('<H',len(records))
for r in records:
    raw=bytes.fromhex(r['hex']);payload+=struct.pack('<HH',r['id'],len(raw))+raw
payload+=struct.pack('<H',len(codes))
for code in sorted(codes):
    n=slot(code)-1;assert 0<=n<6086;at=28*n+8*(n//18);g=font[at:at+28];assert len(g)==28
    payload+=struct.pack('<H',code)+g
# Immutable original DS tables/strings are not present in the partial career
# snapshot (CA4..8A18). Carry them explicitly, never read its zero padding as text.
payload+=struct.pack('<H',len(strings))
for s in strings:
    raw=bytes.fromhex(s['hex']);payload+=struct.pack('<HH',s['pointer'],len(raw))+raw
tables=[(0x8de+2*i,struct.unpack_from('<H',ds,0x8de+2*i)[0]) for i in range(16)]
if special!=255:tables.append((0x728+2*special,struct.unpack_from('<H',ds,0x728+2*special)[0]))
payload+=struct.pack('<H',len(tables))
for at,value in tables:payload+=struct.pack('<HH',at,value)
out=Path('Assets/StreamingAssets/OriginalCity/john-city-npc-remaining.bytes');out.write_bytes(payload)
manifest=dict(bankSHA=sha(payload),bytes=len(payload),messages=records,strings=strings,glyphCount=len(codes),scope='port0 parameter coverage; source bytes not full runtime initializer or wait timing')
Path('Builds/PortEntryEvidence/npc-remaining-resources.json').write_text(json.dumps(manifest,indent=2)+'\n')
assert len(records)==18
print('PASS remaining NPC18 exact MESSAGE bodies/%s retained/'+str(len(strings))+' bounded MAIN strings/'+str(len(codes))+' original PAT glyphs; '+str(len(payload))+' bytes SHA '+sha(payload))
