"""Export fixed CHAR record6 and parameter-free NPC MESSAGE bodies. No saves/execution."""
from pathlib import Path
import importlib.util,struct,hashlib,json
s=importlib.util.spec_from_file_location('city',Path(__file__).with_name('Render-JohnStartingCity.py'))
m=importlib.util.module_from_spec(s);s.loader.exec_module(m)
def sha(b):return hashlib.sha256(b).hexdigest()
root=Path('F:/test/DHH2');out=Path('Assets/StreamingAssets/OriginalCity')
b=(root/'CHAR.LZW').read_bytes()
assert sha(b)=='f1d606475e653e87d5a3ddaf05523a1f59a1c70d16e5a4a3d6c6d513c6c4a537'
r=m.record(b,6)
assert len(r)==15360 and sha(r)=='d90a27857e3d7f4fbd20b609613b8d0f95e027252a84d26ebbabf907525f0783'
message=(root/'MESSAGE.DAT').read_bytes()
assert sha(message)=='f232fe2835b0dc216830b3bf92721b34df0932313f1deb8916a689e3089eabd8'
ids=[0x282]+list(range(0x276,0x280))+list(range(0x26b,0x26e))
records=[]
for i in ids:
 at=struct.unpack_from('>H',message,2*i)[0];end=message.index(0,at)
 records.append(dict(id=i,offset=at,hex=message[at:end].hex()))
assert records[0]['offset']==0x47fe
out.mkdir(parents=True,exist_ok=True)
(out/'john-city-npcs.bytes').write_bytes(r)
p=Path('Builds/OriginalPortEvidence');p.mkdir(parents=True,exist_ok=True)
(p/'npc-message-records.json').write_text(json.dumps(records,indent=2)+'\n')
# Retain source encoded bytes and original 1.PAT bitmaps; no guessed Unicode.
s=importlib.util.spec_from_file_location('skill',Path(__file__).with_name('Extract-OriginalSkills.py'))
sk=importlib.util.module_from_spec(s);s.loader.exec_module(sk)
font=(root/'1.PAT').read_bytes();assert sha(font)==sk.FONT_SHA
codes=set()
for item in records:
 raw=bytes.fromhex(item['hex']);i=0
 while i<len(raw):
  if raw[i]==10:i+=1;continue
  assert raw[i]>=0x81 and i+1<len(raw),'unhandled ASCII/control'
  code=(raw[i]<<8)|raw[i+1];codes.add(code);i+=2
payload=b'S2NMSG01'+struct.pack('<H',len(records))
for item in records:
 raw=bytes.fromhex(item['hex']);payload+=struct.pack('<HH',item['id'],len(raw))+raw
payload+=struct.pack('<H',len(codes))
for code in sorted(codes):
 slot=code-0x8130+1 if 0x8130<=code<=0x8139 else sk.number(code)
 off=sk.offset(slot);glyph=font[off:off+28];assert len(glyph)==28
 payload+=struct.pack('<H',code)+glyph
(out/'john-city-messages.bytes').write_bytes(payload)
data1=(root/'DATA1.LZW').read_bytes()
assert sha(data1)=='00e9bcbeff65a5978d26c902715d1fc29b0a3f073c45153080e22267376f2572'
assert data1[0x110+14*12:0x110+15*12].hex()=='00001ef200003ea00001329b'
ui=m.record(data1,14);assert len(ui)==0x3ea0
(out/'john-dialogue-ui.bytes').write_bytes(ui)
print('PASS dialogue UI DATA1record14 bytes='+str(len(ui))+' SHA='+sha(ui))
print('PASS NPC record6 exact15360B/source hashes/14 MESSAGE records/header offsets; original glyphs='+str(len(codes))+' message bankSHA='+sha(payload)+'; conditional baseline population, not special placement')
