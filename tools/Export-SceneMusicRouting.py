"""Fixed MAIN static scene music selectors only; no original execution/audio/save reads."""
from pathlib import Path
import hashlib
b=Path('F:/test/DHH2/MAIN.EXE').read_bytes()
assert hashlib.sha256(b).hexdigest()=='16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806'
def code(at,raw):
 assert b[0x5200+at:0x5200+at+len(bytes.fromhex(raw))]==bytes.fromhex(raw),hex(at)
code(0x171b0,'b0039a70960000')
code(0x8609,'a0b5120404900ee85d10')
code(0x1b786,'8bc74874072d04007406eb0bb013eb02b0129a70960000')
code(0x1b8a4,'803eae0cff74090ee807fb')
code(0x1b3bd,'2ac08846f28846f38846f4b0018846f58846f78846f88846f98846fab0028846f68846fbc646fc03b0048846fd8846fe')
code(0x1b3ed,'803eae0c647318a0ae0c9aaa5c00008bd88b772181e6ff008a42f2040aeb02b00f9a70960000')
code(0x9677,'833ee403007469f606a40c0474573c17775e')
code(0x9691,'a01e8c3846f07507803e1f8c007447b0140ee86c00')
code(0x96b2,'8a5ef02aff8a87208c8846f2')
code(0x96d5,'c6061f8c00eb05c6061f8cff8a46f0a21e8c')
mapping=b[0x3d350+0x8c20:0x3d350+0x8c38]
assert mapping.hex()=='151316120203040706050b09080a010d0e0f1014110c0000'
culture=bytes([0,0,0,1,2,1,1,1,1,2,3,4,4])
# Culture values are constructed in stack locals by1B3BD..1B3EA, NOT DS13B table.
bank=b'S2MUSIC1'+mapping+culture
Path('Assets/StreamingAssets/OriginalCity/scene-music-routing.bytes').write_bytes(bank)
print('PASS MAINsha/10sourceopcode spans/24logical-driverIDs/13stackcultureselectors bank45B SHA='+hashlib.sha256(bank).hexdigest()+'; static only noaudio')
