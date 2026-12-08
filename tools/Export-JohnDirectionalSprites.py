"""Authorized read-only CHAR.LZW John record0, original masked directional frames."""
from pathlib import Path
import hashlib, importlib.util
sp=importlib.util.spec_from_file_location('city',Path(__file__).with_name('Render-JohnStartingCity.py'))
m=importlib.util.module_from_spec(sp);sp.loader.exec_module(m)
b=Path('F:/test/DHH2/CHAR.LZW').read_bytes()
assert hashlib.sha256(b).hexdigest()==m.identities['CHAR.LZW']
j=m.record(b,0)
assert len(j)==5120 and hashlib.sha256(j).hexdigest()=='af3c46fbafa6ddce1e09e5c31c268159c06bedcd446023fb5a84b73e6a9db3bf'
old=Path('Assets/StreamingAssets/OriginalCity/john-city-walking.bytes').read_bytes()
assert old[39972:]==j[0xc80:0xc80+640]
Path('Assets/StreamingAssets/OriginalCity/john-directional-sprites.bytes').write_bytes(j)
print('PASS original John 4directions*2phases*640B masked blocks, initialC80 matches existing bank; SHA='+hashlib.sha256(j).hexdigest())
