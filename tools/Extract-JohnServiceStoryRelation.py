"""One-shot required719F1 messages/PAT and missing underlying RNG50B only."""
from pathlib import Path
import hashlib,json,struct,subprocess
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/ServiceStoryRelation');assert not out.exists()
owner=Path('Builds/PortEntryEvidence/ServiceCallbacks/information.bin').read_bytes()
assert len(owner)==757 and hashlib.sha256(owner).hexdigest()=='a7c3147b152b6ea10799c34fabd4eb5d83a7322c5d262c9fb76b93b1626c1daf'
assert owner[0x7306-0x719f:0x7309-0x719f]==bytes.fromhex('b89101')
records=[]
with Path('F:/test/DHH2/MESSAGE.DAT').open('rb') as f:
 for mid in (0x189,0x18a,0x18b,0x18c,0x18d,0x18f,0x191,0x192):
  f.seek(2*mid);ptr=f.read(2);assert len(ptr)==2;at=int.from_bytes(ptr,'big');f.seek(at);raw=bytearray()
  for _ in range(256):
   b=f.read(1);assert b
   if b==b'\0':break
   raw+=b
  else:raise ValueError('Required message exceeds256')
  assert raw;records.append(dict(id=mid,offset=at,raw=bytes(raw).hex()))
codes=sorted(set(c for r in records for c in codes_in(bytes.fromhex(r['raw']))))
bank=bytearray(b'S2SVRL01'+struct.pack('<H',len(records)))
for r in records:
 raw=bytes.fromhex(r['raw']);bank+=struct.pack('<HH',r['id'],len(raw))+raw
bank+=struct.pack('<H',len(codes));glyphs=[]
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for code in codes:
  offset=font_offset(font_slot(code));f.seek(offset);raw=f.read(28);assert len(raw)==28
  bank+=struct.pack('<H',code)+raw;glyphs.append(dict(code=code,offset=offset,sha256=hashlib.sha256(raw).hexdigest()))
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
 f.seek(0x5200+0x4d92);rng=f.read(50);assert len(rng)==50
out.mkdir();p=out/'rng4d92.bin';p.write_bytes(rng);(out/'rng4d92.asm').write_bytes(subprocess.check_output(['objdump','-D','-b','binary','-m','i8086','-M','intel','--adjust-vma=0x4d92',str(p)]))
(out/'story-relation.bytes').write_bytes(bank)
m=dict(messages=records,glyphs=glyphs,bytes=len(bank),bankSHA=hashlib.sha256(bank).hexdigest(),rngSHA=hashlib.sha256(rng).hexdigest());(out/'manifest.json').write_text(json.dumps(m,indent=2)+'\n',encoding='utf-8')
print('PASS required719F1 eightMSG/'+str(len(codes))+'PAT/'+str(len(bank))+'B SHA='+m['bankSHA']+' plus50B underlyingRNG; no execution/saves/whole reads')
