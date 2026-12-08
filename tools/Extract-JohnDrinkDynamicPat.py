"""Only PAT glyphs in locally captured source-referenced John0/port0..4 names."""
from pathlib import Path
import struct,hashlib,json
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/DrinkDynamicPat')
assert not out.exists(),'Verify existing output locally; no reread'
s=Path('Builds/PortEntryEvidence/init-DS-template.bin').read_bytes()
assert hashlib.sha256(s).hexdigest()=='2c138dd25cff81c44d2c65cf14b841f0cded670e9b240a6a6a704d12c568d43c'
fields=[0x12b6,0x12b6+13]+[0x5f54+22*p+4 for p in range(5)]
codes=set();records=[]
for at in fields:
    raw=s[at-0xca4:at-0xca4+256].split(b'\0',1)[0];assert len(raw)<256
    codes.update(codes_in(raw));records.append(dict(address=at,raw=raw.hex()))
b=bytearray(b'S2DRPAT1'+struct.pack('<H',len(codes)));glyphs=[]
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
    for code in sorted(codes):
        at=font_offset(font_slot(code));f.seek(at);raw=f.read(28);assert len(raw)==28
        b+=struct.pack('<H',code)+raw;glyphs.append(dict(code=code,offset=at,sha256=hashlib.sha256(raw).hexdigest()))
out.mkdir();(out/'dynamic-pat.bytes').write_bytes(b)
report=dict(fields=records,glyphs=glyphs,bytes=len(b),sha256=hashlib.sha256(b).hexdigest(),limit='John0 default names/port0 nearby0..4 names only; not arbitrary names or all ports')
(out/'manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
print('PASS bounded dynamicPAT '+str(len(codes))+' glyphs/'+str(28*len(codes))+' original read bytes/bankSHA='+report['sha256']+'; no original execution/saves/fullbanks')
