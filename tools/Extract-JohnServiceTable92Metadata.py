"""One-shot exact referenced TABLE92 descriptor/category pointers, no candidate forcing."""
from pathlib import Path
import hashlib,json,struct
out=Path('Builds/PortEntryEvidence/ServiceTable92Metadata')
if out.exists():raise RuntimeError('Evidence exists; never rerun successful extractor')
base=0x3d350
known=Path('Builds/PortEntryEvidence/ServiceItemHelpers/helpers66d1.bin').read_bytes()
rows=[]
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:
    f.seek(0x5200+0x2e09*16+0x66d1)
    if f.read(len(known))!=known:raise ValueError('Existing6710 helper authentication mismatch')
    for name,at,size in [('table92-row-callback',0xa220,4),('service-category-pointers',0x952,16)]:
        f.seek(base+at);raw=f.read(size)
        if len(raw)!=size:raise ValueError('Truncated metadata')
        rows.append(dict(name=name,address=at,rawHex=raw.hex(),sha256=hashlib.sha256(raw).hexdigest()))
    pointers=bytes.fromhex(rows[1]['rawHex'])
    for i in range(8):
        at=struct.unpack_from('<H',pointers,2*i)[0];f.seek(base+at);raw=bytearray()
        for _ in range(64):
            b=f.read(1)
            if len(b)!=1:raise ValueError('Truncated category')
            if b==b'\0':break
            raw+=b
        else:raise ValueError('Unterminated category')
        rows.append(dict(name='service-category-'+str(i),address=at,rawHex=raw.hex(),sha256=hashlib.sha256(raw).hexdigest()))
template=Path('Builds/PortEntryEvidence/init-DS-template.bin').read_bytes()
if hashlib.sha256(template).hexdigest()!='2c138dd25cff81c44d2c65cf14b841f0cded670e9b240a6a6a704d12c568d43c':raise ValueError('Template identity')
config=template[0x115c-0xca4:0x1166-0xca4]
if struct.unpack('<5H',config)!=(62,112,14,10,0):raise ValueError('TABLE92 config oracle mismatch')
rows.append(dict(name='table92-config-retained-only',address=0x115c,rawHex=config.hex(),sha256=hashlib.sha256(config).hexdigest()))
out.mkdir();(out/'manifest.json').write_text(json.dumps(rows,indent=2)+'\n',encoding='utf-8')
print('PASS exactTABLE92 callback4B/categories16B-plus-eight-boundedstrings/authenticatedoldhelpers/config62-112-14-10-0; static prerequisite NOT connected business or original execution')
