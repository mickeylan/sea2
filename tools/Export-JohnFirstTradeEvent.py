"""Pinned normal-new-game first trade event inputs; static fixed originals only."""
from pathlib import Path
import struct,hashlib,importlib.util
s=importlib.util.spec_from_file_location('city',Path(__file__).with_name('Render-JohnStartingCity.py'))
c=importlib.util.module_from_spec(s);s.loader.exec_module(c)
root=Path('F:/test/DHH2');out=Path('Assets/StreamingAssets/OriginalCity')
def sha(b):return hashlib.sha256(b).hexdigest()
main=(root/'MAIN.EXE').read_bytes();assert sha(main)==c.identities['MAIN.EXE']
data=(root/'DATA1.LZW').read_bytes();assert sha(data)==c.identities['DATA1.LZW']
template=c.record(data,15);assert len(template)==32117 and sha(template)=='2c138dd25cff81c44d2c65cf14b841f0cded670e9b240a6a6a704d12c568d43c'
assert template==main[0x3d350+0xca4:0x3d350+0x8a19]
public=(root/'SNR0.DAT').read_bytes();assert sha(public)=='ffe666532ce6f27ca00264997aad5bdc0e4693559bc229843b84159f6c06a409'
john=(root/'SNR1.DAT').read_bytes();assert sha(john)=='e9ce10639cbb5baf6638311ac0fe678f60f257d675c6bb86b9f0bca3068ffca9'
mes=(root/'SNR1.MES').read_bytes();assert sha(mes)=='c6af51a6d4830dee69ce220e1606515bf67d52a8cb9f22578fd0160946233aad'
assert public[0x306:0x30b].hex()=='dc09020007' and public[0x432]==0xf2
assert john[0x77b:0x7ae].hex()=='ac000766c000c800a7c7c000c800a8c7c000c800a9c7c000c800aac7f8ad00077bac03077bc000c800abc7c000c800acc7f8f2'
bank=b'S2JEVT01'+template+public[0x306:0x433]+john[0x77b:0x7ae]
records=[]
for id in range(0xa7,0xad):
 at=struct.unpack_from('>I',mes,4*id)[0];end=mes.index(0,at);raw=mes[at:end]
 records.append((id,at,raw));bank+=struct.pack('<HIH',id,at,len(raw))+raw
(out/'john-first-trade-event.bytes').write_bytes(bank)
print('PASS initialDS=rec15 all32117B; public/body/John51B source exact; SNR.MES BE32 six records retained raw including$s/$n; SHA='+sha(bank))
