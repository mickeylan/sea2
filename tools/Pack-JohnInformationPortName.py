"""Bounded approved PAT1/MESSAGE/MAIN static port0 information extraction only."""
from pathlib import Path
import hashlib,struct,json
from importlib.util import spec_from_file_location,module_from_spec
spec=spec_from_file_location('ordinary',Path(__file__).with_name('Export-JohnOrdinarySlot1.py'));mod=module_from_spec(spec);spec.loader.exec_module(mod)
def sha(b):return hashlib.sha256(b).hexdigest()
r=Path('F:/test/DHH2');p=(r/'1.PAT').read_bytes();assert sha(p)==mod.SOURCES['1.PAT']
m=(r/'MESSAGE.DAT').read_bytes();assert sha(m)==mod.SOURCES['MESSAGE.DAT'];start=int.from_bytes(m[0x302:0x304],'big');raw=m[start:m.index(0,start)+1];assert raw==bytes.fromhex('9444936e954900')
a=(r/'MAIN.EXE').read_bytes();assert sha(a)=='16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806';assert a[0x45f28:0x45f2e]==bytes.fromhex('0a2573a0aa00')
codes=[0x9444,0x936e,0x9549,0x967a,0xa076,0x93da,0xa0aa];entries=[];bank=b'S2IPORT1'
for code in codes:
 off=mod.pat_offset(mod.pat_slot(code));g=p[off:off+28];assert len(g)==28;bank+=struct.pack('<H',code)+g;entries.append({'code':hex(code),'offset':off,'length':28,'sha256':sha(g)})
out=Path('Assets/StreamingAssets/OriginalCity');(out/'john-information-port0.bytes').write_bytes(bank)
(out/'john-information-port0.manifest.json').write_text(json.dumps({'scope':'port0 culture0 title MESSAGE181 and descriptor name+original suffix; not all information','bankSHA256':sha(bank),'bytes':len(bank),'PAT1SHA256':sha(p),'MESSAGE181':{'offset':start,'rawHex':raw.hex()},'glyphs':entries},indent=2)+'\n')
print('PASS bounded original port0 information pack',len(bank),'SHA',sha(bank))
