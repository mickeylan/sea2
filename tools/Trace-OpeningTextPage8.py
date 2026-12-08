"""Independent original page8 pixel oracle; never execute original binaries."""
from pathlib import Path
import hashlib
import importlib.util
import struct
spec=importlib.util.spec_from_file_location('skills',Path(__file__).with_name('Extract-OriginalSkills.py'))
skills=importlib.util.module_from_spec(spec);spec.loader.exec_module(skills)
root=Path('F:/test/DHH2');exe=(root/'OPEN.EXE').read_bytes();font=(root/'1.PAT').read_bytes()
assert hashlib.sha256(exe).hexdigest()=='5a4da16f21bd1c32f9fb738fd3f1d025629631af81092dfa53061434140b56fc'
assert hashlib.sha256(font).hexdigest()==skills.FONT_SHA
assert exe[0x6011:0x6015]==bytes.fromhex('8346fa14') # body LF +20 not name+36
assert exe[0x6067:0x606a]==bytes.fromhex('e889fc') # actual era body5cf3
assert exe[0x5d24:0x5d26]==bytes.fromhex('f6d0') # inverse source byte
base=0xa2b0
name,=struct.unpack_from('<H',exe,base+0x898+16)
body,=struct.unpack_from('<H',exe,base+0x8ae+16)
assert (name,body)==(0x4c5,0x80e) and exe[base+name:base+name+3]==bytes.fromhex('813000')
stream=exe[base+body:exe.index(0,base+body)]
indices=bytearray(576*40);x=y=i=count=0
while i<len(stream):
    if stream[i]==10:y+=20;x=0;i+=1;continue
    code=int.from_bytes(stream[i:i+2],'big');i+=2
    if code>>8==0x81:
        assert 0x30<=code&255<=0x39
        slot=(code&255)-0x30+1
    else:slot=skills.number(code)
    glyph=font[skills.offset(slot):skills.offset(slot)+28]
    for row in range(16):
        for col in range(16):
            bit=0 if row>=14 else bool(glyph[row*2+col//8]&(128>>(col%8)))
            indices[(y+row)*576+x+col]=8 if bit else 15
    x+=16;count+=1
planes=bytearray(len(indices)//2)
for index,pixel in enumerate(indices):
    for p in range(4):
        if pixel&(1<<p):planes[index//8*4+p]|=128>>(index%8)
folder=Path('Builds/OriginalUiEvidence')
(folder/'opening-page8-planar-oracle.bytes').write_bytes(planes)
print('PASS original page8 oracle:%dglyphs/576x40/5cf3invertedbody/20rowLF/planarSHA=%s'%(count,hashlib.sha256(planes).hexdigest()))
