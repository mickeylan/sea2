"""Fixed original GRAPH1 calculator, static decode only. No ROM/ASCII substitute."""
from pathlib import Path
import importlib.util,struct,hashlib
s=importlib.util.spec_from_file_location('bg',Path(__file__).with_name('Extract-OriginalBackground.py'));bg=importlib.util.module_from_spec(s);s.loader.exec_module(bg)
g=Path('F:/test/DHH2/GRAPH.DAT').read_bytes();assert hashlib.sha256(g).hexdigest()=='bbb0762c1452e56d40aebdcc9c03763159b6146b5aecdb904dbeaad9555b720a'
a,b=struct.unpack_from('>II',g,4);w,h,pixels,stats=bg.decode_graph(g[a:b],encoding='dictionary');assert(w,h)==(136,152)
bank=b'S2JQTY21'+pixels
Path('Assets/StreamingAssets/OriginalCity/john-quantity-screen.bytes').write_bytes(bank)
print('PASS original GRAPH1 136x152/'+str(len(bank))+'bytes/no invented font; SHA='+hashlib.sha256(bank).hexdigest())
