"""REA22 fixed GRAPH0 packed span; preserve opaque residual, never execute originals."""
from pathlib import Path
import importlib.util,struct,hashlib,collections
def sha(b):return hashlib.sha256(b).hexdigest()
s=importlib.util.spec_from_file_location('bg',Path(__file__).with_name('Extract-OriginalBackground.py'));bg=importlib.util.module_from_spec(s);s.loader.exec_module(bg)
g=Path('F:/test/DHH2/GRAPH.DAT').read_bytes();assert sha(g)=='bbb0762c1452e56d40aebdcc9c03763159b6146b5aecdb904dbeaad9555b720a'
assert struct.unpack_from('>II',g)==(0x104,0x759)
stream=g[0x104:0x691];residual=g[0x691:0x759]
assert sha(stream)=='14036d7ca098795b90ce69b97cc7c9cb710dd1d307f8a766228497b7c5638105'
assert len(residual)==200 and sha(residual)=='693190e4f68632c1653e37af9458240064c6ee259f6bcb2eddd631c0294d3630'
w,h,pixels,stats=bg.decode_graph(stream,encoding='packed');assert(w,h)==(144,56)
assert sha(pixels)=='78fffeec4ae8e53a64a2f80e08afe913f3154780486c85935ec94778f0e2b1f8'
assert collections.Counter(pixels)=={0:1491,1:4,2:1681,4:1056,6:1700,7:2132}
# Independent indexed-pixel copy model, screen stride640; source bounds must be written.
pos=0x108;screen={};ends=[];tokens=literal=copy=0
for y in range(56):
 x=0
 while x<144:
  c=g[pos];pos+=1;tokens+=1
  if c<128:
   word=((c&15)<<8)|g[pos];pos+=1;n=((c>>4)&7)+1;literal+=1
   pattern=[sum(((word>>(4*k+3-p))&1)<<k for k in range(4)) for p in range(4)]
   distance=None
  else:n=(c&15)+1;distance=(((c&48)+16)*10 if c&64 else ((c>>4)&3)+1)*4;copy+=1
  assert x+4*n<=144
  for j in range(n):
   at=y*640+x
   for p in range(4):screen[at+p]=screen[at+p-distance] if distance is not None else pattern[p]
   x+=4
 ends.append(pos)
assert (pos,tokens,literal,copy)==(0x691,859,558,301)
assert ends==[int(v,16) for v in '115,13D,168,17A,186,193,19B,1A5,1B1,1BD,1C9,1D8,203,22E,258,25E,286,2B3,2D8,2F7,314,338,354,364,380,39C,3BD,3CD,3E8,407,425,436,44B,45D,478,496,4AF,4C9,4DE,4F2,50B,51A,53A,553,574,59C,5C6,5E1,603,612,61E,628,63E,668,689,691'.split(',')]
assert pixels==bytes(screen[y*640+x] for y in range(56) for x in range(144))
assert g[0x689:0x691].hex()=='0ad07a509f990b50'
# Portable bank keeps full original record (incl residual), decoded pixels and exact consumption metadata.
bank=b'S2JYES22'+struct.pack('<II',len(stream),len(stream)+len(residual))+stream+residual+pixels
Path('Assets/StreamingAssets/OriginalCity/john-price-choice.bytes').write_bytes(bank)
print('PASS GRAPH0 packed1421B/residual200B preserved/56row endpoints/859tokens/2016groups/two models8064pixels/SHA; bankBytes='+str(len(bank))+' SHA='+sha(bank))
