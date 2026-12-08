"""event09 static extraction; reads fixed originals without executing them or accessing saves."""
from pathlib import Path
import hashlib,importlib.util,struct

def load(name):
 spec=importlib.util.spec_from_file_location(name,Path(__file__).with_name(name+'.py'));m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m);return m

def sha(b):return hashlib.sha256(b).hexdigest()
root=Path('F:/test/DHH2');out=Path('Assets/StreamingAssets/OriginalCity/john-slot1-event09.bytes')
ui=load('Export-JohnSlot7Ui');graph_decoder=load('Extract-OriginalBackground');portrait_decoder=load('Extract-OriginalPortraits');font_helper=load('Extract-OriginalSkills')
snr=(root/'SNR1.DAT').read_bytes();mes=(root/'SNR1.MES').read_bytes();graph=(root/'GRAPH.DAT').read_bytes();kao=(root/'KAO.LZW').read_bytes();font=(root/'1.PAT').read_bytes()
assert sha(snr)=='e9ce10639cbb5baf6638311ac0fe678f60f257d675c6bb86b9f0bca3068ffca9'
assert sha(mes)=='c6af51a6d4830dee69ce220e1606515bf67d52a8cb9f22578fd0160946233aad'
assert sha(graph)=='bbb0762c1452e56d40aebdcc9c03763159b6146b5aecdb904dbeaad9555b720a'
assert sha(kao)=='ffd3fb6660f92fef089861aa42bc7c2a4a50370cb27017f3cd2149361580ef87' and sha(font)==font_helper.FONT_SHA
assert snr[0x36:0x3a]==bytes.fromhex('00010264')
assert snr[0x2f1:0x2f5].hex()=='ad0003cb' and snr[0x2f5:0x2f9].hex()=='ad0502d9' and snr[0x30b:0x313].hex()=='ac0503cb0c3f0001'
body=snr[0x313:0x3fe];assert len(body)==235 and body[-5:]==bytes.fromhex('2c0501f8f2')
width,height,picture,stats=graph_decoder.decode_graph(graph[0x1933a:0x1a4e3],encoding='dictionary');assert (width,height)==(136,112)
portraits=[]
for record,directory,expected in ((97,0x59c,(0x688,0x780,0x2714b)),(98,0x5a8,(0x751,0x780,0x277d3))):
 assert 272+record*12==directory
 got=struct.unpack_from('>III',kao,directory);assert got==expected
 comp,size,offset=got;portraits.append(portrait_decoder.indices(portrait_decoder.decode(kao[offset:offset+comp],size,kao[16:272])))
messages=[];codes=set()
for msg in range(0x40,0x57):
 at=struct.unpack_from('>I',mes,msg*4)[0];raw=mes[at:mes.index(0,at)];messages.append((msg,raw));codes.update(ui.message_codes(raw,ui.default_n,ui.default_s))
bank=b'S2JEVENT9'+struct.pack('<H',len(body))+body+picture+b''.join(portraits)+struct.pack('<H',len(messages))
for msg,raw in messages:bank+=struct.pack('<HH',msg,len(raw))+raw
bank+=struct.pack('<H',len(codes))
for code in sorted(codes):
 p=font_helper.offset(ui.glyph_slot(code));bank+=struct.pack('<H',code)+font[p:p+28]
out.write_bytes(bank)
print('PASS event09 body313..3FD/messages40..56/GRAPH7/KAO97,98/glyphs=%d SHA=%s'%(len(codes),sha(bank)))
