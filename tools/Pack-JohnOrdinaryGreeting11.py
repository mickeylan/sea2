"""Local-only original greeting11 prerequisites; no original-file access."""
from pathlib import Path
import hashlib,json,struct
R=Path(__file__).resolve().parent.parent
E=R/'Builds/OrdinarySlot1GreetingEvidence'
A=R/'Assets/StreamingAssets/OriginalCity'
def sha(b):return hashlib.sha256(b).hexdigest()
def pinned(p,h):
 b=p.read_bytes();assert sha(b)==h,(p,sha(b));return b
m=json.loads(pinned(E/'manifest.json','3e059577d8bf5ed6bea612c0de0182d2f6e3e06a6780912b989ee57ee070cc3b'))
graph=pinned(E/'GRAPH7.indices','2489123a423f2c0c05dfd32c2b02442923abe0c5cf722000a64028f688a8467f')
raw=(E/'MSG0011.raw').read_bytes();assert raw.hex()=='9d5581392573945593ec81340a25739941a69ca74b813800'
ev=pinned(A/'john-slot1-event09.bytes','614eafc97a2f1f5350a3b9ee0bf022156e38dfb6720aca81d036047e29e7fb55')
assert ev[:9]==b'S2JEVENT9';n=struct.unpack_from('<H',ev,9)[0];face=ev[11+n+15232:11+n+15232+5120];assert len(face)==5120
ui=pinned(A/'john-slot7-ui.bytes','f2f9daee7c6865a4eceb78080db4a77482d7b2fb30c20c011043ba492da16bd9')
at=8+48+15232+3*5120;count=struct.unpack_from('<H',ui,at)[0];at+=2
glyphs={}
for _ in range(count):
 code=struct.unpack_from('<H',ui,at)[0];glyphs[code]=ui[at+2:at+30];at+=30
assert at==len(ui)
for g in m['glyphs']:
 b=bytes.fromhex(g['variants']['1.PAT']['rawHex']);assert len(b)==28 and sha(b)==g['variants']['1.PAT']['sha256'];glyphs[int(g['codeHex'],16)]=b
extra=json.loads((R/'Builds/OrdinarySlot1PortraitEvidence/header-glyphs.json').read_text())
assert extra['sourceSHA256']=='c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c'
for g in extra['glyphs']:
 b=bytes.fromhex(g['rawHex']);assert len(b)==28 and sha(b)==g['sha256'];glyphs[g['code']]=b
formatted=raw.replace(b'%s',bytes.fromhex('99fba994'),1).replace(b'%s',bytes.fromhex('9b9796ea9cd7'),1)
# MAIN8B6A portrait label: 8162 %s 8163 newline; AEEC record starts with this name.
header=bytes.fromhex('816293a5ab429be198de8163')
i=0;codes=set(int.from_bytes(header[j:j+2],'big') for j in range(0,len(header),2))
assert all(c in glyphs for c in codes)
while i<len(formatted)-1:
 if formatted[i]==10:i+=1;continue
 code=int.from_bytes(formatted[i:i+2],'big');assert code in glyphs;codes.add(code);i+=2
bank=b'S2JOG11A'+graph+face+struct.pack('<H',len(raw))+raw+struct.pack('<H',len(codes))+b''.join(struct.pack('<H',c)+glyphs[c] for c in sorted(codes))
out=A/'john-ordinary-greeting11.bytes';out.write_bytes(bank);assert out.read_bytes()==bank
(A/'john-ordinary-greeting11.manifest.json').write_text(json.dumps({'scope':'local original GRAPH7/portrait97/MSG11/PAT; not admission or full pixel certification','sourceManifestSHA':sha((E/'manifest.json').read_bytes()),'bankSHA':sha(bank),'bytes':len(bank),'glyphs':len(codes),'defaultFirstArgument':'99fba994','secondArgument':'9b9796ea9cd7'},indent=2)+'\n')
print('PASS local greeting11 pack',len(bank),len(codes),'SHA',sha(bank))
