"""Narrow approved GRAPH11/PAT1 and newly authorized SNR1.MES57/58 pack.
No source execution, other script text, original saves or external caches.
"""
from pathlib import Path
import hashlib, importlib.util, json, struct
R=Path(__file__).resolve().parent.parent
E=R/'Builds/OrdinarySlot1GateEvidence'
A=R/'Assets/StreamingAssets/OriginalCity'
spec=importlib.util.spec_from_file_location('ordinary',R/'tools/Export-JohnOrdinarySlot1.py')
h=importlib.util.module_from_spec(spec);spec.loader.exec_module(h)
def sha(b):return hashlib.sha256(b).hexdigest()
def pinned(name,digest):
 b=Path('F:/test/DHH2',name).read_bytes();assert sha(b)==digest,name;return b
# Source text is read only from the two already extracted and authenticated records.
m=json.loads((E/'slot5-authorized-dialogue.json').read_text())
assert m['sourceSHA256']=='c6af51a6d4830dee69ce220e1606515bf67d52a8cb9f22578fd0160946233aad'
raw=(E/'SNR1-MSG0058.raw').read_bytes();row=next(x for x in m['records'] if x['id']==0x58)
assert raw.hex()==row['rawHex'] and sha(raw)==row['sha256'] and raw.startswith(b'$n') and raw.endswith(b'\0')
graph=pinned('GRAPH.DAT',h.SOURCES['GRAPH.DAT']);start,end=struct.unpack_from('>II',graph,11*4)
assert (start,end)==(0x1dd3c,0x1ef8e)
w,height,pixels,commands=h.graph_decode(graph[start:end]);assert (w,height)==(136,112)
pat=pinned('1.PAT',h.SOURCES['1.PAT'])
# $n is a source given-name control, not a percent-s formatter argument.
codes=h.codes_in(raw)|h.codes_in(bytes.fromhex('99fba994'));glyphs=[]
for code in sorted(codes):
 at=h.pat_offset(h.pat_slot(code));b=pat[at:at+28];assert len(b)==28
 glyphs.append(dict(code=code,offset=at,rawHex=b.hex(),sha256=sha(b)))
bank=b'S2J5BLK1'+pixels+struct.pack('<H',len(raw))+raw+struct.pack('<H',len(glyphs))+b''.join(struct.pack('<H',g['code'])+bytes.fromhex(g['rawHex']) for g in glyphs)
out=A/'john-slot5-blocked.bytes';out.write_bytes(bank);assert out.read_bytes()==bank
(A/'john-slot5-blocked.manifest.json').write_text(json.dumps(dict(scope='post2B slot5 authentic blocked MSG58 only; no ordinary admission or business',bankSHA256=sha(bank),bankBytes=len(bank),graphRange=[start,end],graphRawSHA=sha(graph[start:end]),graphPixelsSHA=sha(pixels),message=row,glyphs=glyphs,graphCommands=commands),indent=2)+'\n')
print('PASS GRAPH11 exact stream, authorized SNR1.MES58, PAT1 glyphs',len(glyphs),'bank',len(bank),'SHA',sha(bank))
