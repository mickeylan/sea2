"""Pinned first slot7 event. Static original reads only; no saves or execution."""
from pathlib import Path
import importlib.util,struct,hashlib
s=importlib.util.spec_from_file_location('city',Path(__file__).with_name('Render-JohnStartingCity.py'));c=importlib.util.module_from_spec(s);s.loader.exec_module(c)
root=Path('F:/test/DHH2');out=Path('Assets/StreamingAssets/OriginalCity')
def sha(b):return hashlib.sha256(b).hexdigest()
main=(root/'MAIN.EXE').read_bytes();assert sha(main)==c.identities['MAIN.EXE']
data=(root/'DATA1.LZW').read_bytes();assert sha(data)==c.identities['DATA1.LZW']
template=c.record(data,15);assert sha(template)=='2c138dd25cff81c44d2c65cf14b841f0cded670e9b240a6a6a704d12c568d43c'
snr=(root/'SNR1.DAT').read_bytes();assert sha(snr)=='e9ce10639cbb5baf6638311ac0fe678f60f257d675c6bb86b9f0bca3068ffca9'
mes=(root/'SNR1.MES').read_bytes();assert sha(mes)=='c6af51a6d4830dee69ce220e1606515bf67d52a8cb9f22578fd0160946233aad'
assert snr[0x15c:0x160].hex()=='ac000262' and snr[0x28c:0x296].hex()=='fb452c0001fe0262f8f2'
body=snr[0x160:0x296];p=0;sequence=[]
while p<len(body):
 op=body[p];p+=1
 if op==0xc0:slot=body[p];p+=1
 elif op==0xcc:portrait=int.from_bytes(body[p:p+2],'big');p+=2
 elif op==0xc8:msg=int.from_bytes(body[p:p+2],'big');p+=2;sequence.append((slot,portrait,msg))
 elif op in (0xc7,0xf8,0xf2):pass
 elif op in (0xf9,0xfe):p+=2
 elif op==0xfb:p+=1
 elif op==0x2c:p+=2
 else:raise ValueError(hex(op))
assert len(sequence)==33 and [x[2] for x in sequence]==list(range(0x16,0x37))
bank=b'S2JSLOT7'+template+struct.pack('<H',len(body))+body
for slot,portrait,msg in sequence:
 at=int.from_bytes(mes[4*msg:4*msg+4],'big');raw=mes[at:mes.index(0,at)]
 bank+=struct.pack('<BBHH',slot,portrait,msg,len(raw))+raw
out.mkdir(parents=True,exist_ok=True);(out/'john-slot7-event.bytes').write_bytes(bank)
print('PASS slot7 source33ordered messages/portraits/slots/F9 FB flag-tail/initialtemplate; SHA='+sha(bank))
