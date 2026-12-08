"""Export authenticated cb1 1713 ending; fixed files read-only, never executed."""
import hashlib
import importlib.util
import json
from pathlib import Path
import struct

spec = importlib.util.spec_from_file_location('series', Path(__file__).with_name('Trace-OriginalOpeningSeries.py'))
series = importlib.util.module_from_spec(spec)
spec.loader.exec_module(series)
sha = lambda b: hashlib.sha256(b).hexdigest()
source = Path('F:/test/DHH2')
opening = (source/'OPEN.EXE').read_bytes()
graph = (source/'OPGRAPH.LZW').read_bytes()
assert sha(opening) == '5a4da16f21bd1c32f9fb738fd3f1d025629631af81092dfa53061434140b56fc'
assert sha(graph) == series.opening.GRAPH_SHA
# File addresses include MZ0x200. Fixed seek6:f7fd/read3594;4b2d source offset3c.
assert opening[0x5c2e:0x5c34] == bytes.fromhex('b9fdf7ba0600')
assert opening[0x5c42:0x5c48] == bytes.fromhex('b8943550b83c')
assert opening[0x5c8c:0x5c93] == bytes.fromhex('b8800050b85000')
packet = graph[0x6f7fd:0x6f7fd+0x3594]
assert sha(packet) == 'f78b0e097d2d2e656a3142f3c7a1c2583963085e2fd7896f55792d9527799a00'
w,h,pixels,stats = series.decode_three_plane(packet)
assert (w,h) == (640,128)
assert sha(pixels) == '81ed4cc400c4066eaa81d445467ab83aa03d6e9a89e4a8dc378df42101f54228'
bank = b'S2CB1END'+struct.pack('<HH',w,h)+pixels
folder = Path('Builds/OriginalUiEvidence')
folder.mkdir(parents=True,exist_ok=True)
(folder/'opening-cb1-ending.bytes').write_bytes(bank)
(folder/'opening-cb1-ending.json').write_text(json.dumps(dict(id='opening.cb1.ending',sourceOffset=0x6f7fd,packetBytes=len(packet),packetSha256=sha(packet),width=w,height=h,pixelSha256=sha(pixels),bankSha256=sha(bank),decodeStats=stats,rawDestination=[0,160],planes=[0,1,2],limitations='Static1713 subset and rawVRAM+40, not original runtime/visible-origin/full intro proof'),indent=2),encoding='utf-8')
print('PASS cb1 ending export:640x128/81920 decoded pixels;bankSHA='+sha(bank))
