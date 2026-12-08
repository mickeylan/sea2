"""Original SNR1 A7-AA glyphs and default$s source bytes, not a Unicode conversion."""
from pathlib import Path
import importlib.util,hashlib,struct

def load(n):
 s=importlib.util.spec_from_file_location(n,Path(__file__).with_name(n+'.py'));m=importlib.util.module_from_spec(s);s.loader.exec_module(m);return m
c=load('Render-JohnStartingCity');sk=load('Extract-OriginalSkills')
root=Path('F:/test/DHH2');out=Path('Assets/StreamingAssets/OriginalCity')
def sha(b):return hashlib.sha256(b).hexdigest()
main=(root/'MAIN.EXE').read_bytes();assert sha(main)==c.identities['MAIN.EXE']
assert main[0x3d350+0xb814:0x3d350+0xb814+24].hex()=='1e0008001e0080000d00100011007000200010001a007000'
name=main[0x3d350+0x12c3:0x3d350+0x12ca];assert name.hex()=='97cda474a58000'
mes=(root/'SNR1.MES').read_bytes();assert sha(mes)=='c6af51a6d4830dee69ce220e1606515bf67d52a8cb9f22578fd0160946233aad'
font=(root/'1.PAT').read_bytes();assert sha(font)==sk.FONT_SHA
codes=set();expanded=[]
for id in range(0xa7,0xab):
 at=struct.unpack_from('>I',mes,id*4)[0];raw=mes[at:mes.index(0,at)].replace(b'$s',name[:-1]);assert len(raw)%2==0 and b'$' not in raw
 if id==0xa7:assert raw.hex()=='a38f9da596be96ae97cda474a58092fbaab997faad59a2f88134'
 expanded.append(raw);codes.update(struct.unpack('>'+str(len(raw)//2)+'H',raw))
bank=b'S2JGLY01'+struct.pack('<H',len(codes))
for code in sorted(codes):
 slot=code-0x8130+1 if 0x8130<=code<=0x8139 else sk.number(code);at=sk.offset(slot)
 bank+=struct.pack('<H',code)+font[at:at+28]
(out/'john-first-story-glyphs.bytes').write_bytes(bank)
print('PASS sourceSNRwindow24B/default$s sixbytes/A7expanded26B/4rawmessages/glyphs='+str(len(codes))+' SHA='+sha(bank))
