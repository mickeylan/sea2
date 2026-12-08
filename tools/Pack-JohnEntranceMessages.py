"""User-approved bounded SNR1.MES records38..3F,B3..BC only; never read whole MES."""
from pathlib import Path
import hashlib, json, struct
root=Path('F:/test/DHH2')
font=(root/'1.PAT').read_bytes()
assert hashlib.sha256(font).hexdigest()=='c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c'
ids=list(range(0x38,0x40))+list(range(0xb3,0xbd))
records=[];codes={0x99fb,0xa994,0x97cd,0xa474,0xa580}
with (root/'SNR1.MES').open('rb') as f:
    for id in ids:
        f.seek(4*id);pointer=f.read(4);assert len(pointer)==4
        at=struct.unpack('>I',pointer)[0];f.seek(at);raw=bytearray()
        for _ in range(256):
            c=f.read(1);assert c,'MES EOF'
            if c==b'\0':break
            raw+=c
        else:raise ValueError('MES record lacks bounded NUL')
        i=0
        while i<len(raw):
            if raw[i]==10:i+=1;continue
            if raw[i]==36:
                assert raw[i+1] in (110,115),bytes(raw).hex();i+=2;continue
            assert raw[i]>=0x81 and i+1<len(raw),bytes(raw).hex()
            codes.add(raw[i]*256+raw[i+1]);i+=2
        records.append(dict(id=id,offset=at,pointerHex=pointer.hex(),rawHex=raw.hex(),bytesIncludingNul=len(raw)+1))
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
bank=b'S2JENT01'+struct.pack('<H',len(records))
for r in records:
    raw=bytes.fromhex(r['rawHex']);bank+=struct.pack('<HH',r['id'],len(raw))+raw
bank+=struct.pack('<H',len(codes))
for code in sorted(codes):
    n=slot(code)-1;assert 0<=n<6086;at=28*n+8*(n//18);g=font[at:at+28];assert len(g)==28
    bank+=struct.pack('<H',code)+g
out=Path('Assets/StreamingAssets/OriginalCity/john-entrance-messages.bytes');out.write_bytes(bank)
manifest=dict(records=records,glyphCount=len(codes),bytes=len(bank),sha256=hashlib.sha256(bank).hexdigest(),scope='Only user-approved SNR1.MES records38..3F,B3..BC and their pointers; 256-byte NUL bound; no execution/save/other MES')
Path('Builds/PortEntryEvidence/entrance-messages.json').write_text(json.dumps(manifest,indent=2)+'\n')
assert len(records)==18
print('PASS18 bounded records/'+str(len(codes))+' originalPAT glyphs/'+str(len(bank))+'bytes SHA='+manifest['sha256'])
