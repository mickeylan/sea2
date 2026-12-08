"""Only natural-career gift52: ITEM.MES record, TABLE13 title, icon251 and referenced PAT."""
from pathlib import Path
import hashlib,json,struct,importlib.util
from Facility1Resources import codes_in,font_slot,font_offset
out=Path('Builds/PortEntryEvidence/InventoryGift52');assert not out.exists()
reads=[]
def read(f,at,size,purpose):
 f.seek(at);b=f.read(size);assert len(b)==size;reads.append(dict(file=Path(f.name).name,offset=at,bytes=size,purpose=purpose,sha256=hashlib.sha256(b).hexdigest()));return b
with Path('F:/test/DHH2/ITEM.MES').open('rb') as f:description=read(f,52*145,145,'natural gift52 description')
assert b'\0' in description
with Path('F:/test/DHH2/MENU.DAT').open('rb') as f:
 ptr=read(f,2*0x2f,4,'TABLE titles menu2F pointer');start,end=struct.unpack('>HH',ptr);assert 0<end-start<1024
 menu=read(f,start,end-start,'TABLE title directory2F');rows=menu[2:].split(b'\0');title=rows[13];assert title
with Path('F:/test/DHH2/MAIN.EXE').open('rb') as f:item=read(f,0x3d350+0x8248+20*52,20,'natural item52 template for independent live comparison')
assert item.hex()=='9c61a66daa33a48900000000000000263200050a'
icon=128+85+item[15];assert icon==251
spec=importlib.util.spec_from_file_location('codec',Path(__file__).with_name('Extract-OriginalPortraits.py'));codec=importlib.util.module_from_spec(spec);spec.loader.exec_module(codec);codec.self_test()
with Path('F:/test/DHH2/KAO.LZW').open('rb') as f:
 assert read(f,0,16,'LS11 signature')==b'LS11'+bytes(12)
 dictionary=read(f,16,256,'icon LS11 dictionary');entry=read(f,272+12*icon,12,'only icon251 entry');length,size,offset=struct.unpack('>III',entry);assert size==864 and 0<length<=size
 payload=read(f,offset,length,'only icon251 payload')
planes=codec.decode(payload,size,dictionary)
pixels=bytes(sum(((planes[3*(y*6+x//8)+p]>>(7-x%8))&1)<<p for p in range(3)) for y in range(48) for x in range(48));assert len(pixels)==2304
meta=Path('Builds/PortEntryEvidence/InventoryGiftMetadata')
texts=[title,item.split(b'\0')[0],description.split(b'\0')[0],(meta/'category10.bin').read_bytes()[:-1]]
codes=sorted(set().union(*(codes_in(t) for t in texts)));glyphs=[]
with Path('F:/test/DHH2/1.PAT').open('rb') as f:
 for code in codes:g=read(f,font_offset(font_slot(code)),28,'referenced PAT '+hex(code));glyphs.append((code,g))
bank=bytearray(b'S2IGFT01'+struct.pack('<H',52))
for t in texts:bank+=struct.pack('<H',len(t))+t
bank+=pixels+struct.pack('<H',len(glyphs))
for code,g in glyphs:bank+=struct.pack('<H',code)+g
out.mkdir();(out/'gift52.bytes').write_bytes(bank);(out/'icon251.planes').write_bytes(planes)
(out/'manifest.json').write_text(json.dumps(dict(reads=reads,item52=item.hex(),icon=icon,texts=[t.hex() for t in texts],planesSHA=hashlib.sha256(planes).hexdigest(),pixelsSHA=hashlib.sha256(pixels).hexdigest(),bankSHA=hashlib.sha256(bank).hexdigest()),indent=2)+'\n')
print('PASS bounded gift52 ITEM145B/title13/icon251 2304 independentpixels/'+str(len(codes))+'PAT bankSHA='+hashlib.sha256(bank).hexdigest()+'; no original execution/save/whole-bank reads')
