"""Only MAIN city time-selector palettes and MENU8's directly referencedA730.
No runtime execution, hardware/BIOS reads or unrelated resource access.
"""
from pathlib import Path
import hashlib,struct,json
ROOT=Path('F:/test/DHH2');OUT=Path('Assets/StreamingAssets/OriginalCity')
def build():
    with (ROOT/'MAIN.EXE').open('rb') as f:
        f.seek(0x3d350+0xa4a4);selectors=f.read(6)
        if selectors!=bytes((0,1,2,2,3,0)):raise ValueError('Source98BA six time selectors')
        f.seek(0x3d350+0xa4ac);city=f.read(4*48)
        f.seek(0x3d350+0xa730);storage=f.read(48)
    if len(city)!=192 or len(storage)!=48 or max(city+storage)>15:raise ValueError('Source palette nibble bounds')
    data=b'S2CPAL01'+selectors+struct.pack('<H',4)+city+storage
    report=dict(bytes=len(data),sha256=hashlib.sha256(data).hexdigest(),selectorDS='a4a4',selector=selectors.hex(),cityDS='a4ac',city=city.hex(),storageDS='a730',storage=storage.hex(),scope='Source target/current endpoint data only; no initial preconvergence state or timing claim')
    (OUT/'john-port-palettes.bytes').write_bytes(data)
    (OUT/'john-port-palettes.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(json.dumps(report))
if __name__=='__main__':build()
