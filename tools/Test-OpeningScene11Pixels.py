"""Independent final-scene source VRAM + captured RGB oracle. No ignored pixels."""
from pathlib import Path
import hashlib,struct,importlib.util
import OpeningSceneTiming as timing
exe=Path('F:/test/DHH2/OPEN.EXE').read_bytes();font=Path('F:/test/DHH2/1.PAT').read_bytes()
assert hashlib.sha256(exe).hexdigest()==timing.OPEN_SHA256
assert hashlib.sha256(font).hexdigest()=='c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c'
def module(name,file):
    s=importlib.util.spec_from_file_location(name,Path(__file__).with_name(file));m=importlib.util.module_from_spec(s);s.loader.exec_module(m);return m
pictures=module('bank','Export-OpeningPictureBank.py').parse(Path('Builds/OriginalUiEvidence/opening-picture-bank.bytes').read_bytes())
picture=pictures[11,0][2]
# Independent planar encoding, including plane3 (shift helper reads only three contiguous bytes).
encoded=bytearray()
for start in range(0,len(picture),8):
    for plane in range(4):encoded.append(sum(((picture[start+bit]>>plane)&1)<<(7-bit) for bit in range(8)))
name=struct.unpack_from('<H',exe,0xa2b0+0x898+18)[0]
# Page9 has the original8130 blank glyph, not an empty name. Slot1 is genuinely blank.
assert exe[0xa2b0+name:0xa2b0+name+3]==bytes.fromhex('813000') and font[:28]==bytes(28)
ptr=struct.unpack_from('<H',exe,0xa2b0+0x8ae+18)[0];stream=exe[0xa2b0+ptr:exe.index(0,0xa2b0+ptr)]
text=bytearray([8])*(376*40);x=y=i=0
while i<len(stream):
    if stream[i]==10:x=0;y+=20;i+=1;continue
    hi,lo=stream[i:i+2];i+=2
    tail=lo-0x30+1 if 0x30<=lo<=0x39 else lo-0x41+11 if 0x41<=lo<=0x5a else lo-0x61+37 if 0x61<=lo<=0x7a else lo-0x80+63
    n=tail if hi==0x81 else ((lo+0x60)&255)+0xeb if hi==0x82 and 0xa0<=lo<=0xf3 else (hi-0x92)*188+590+tail
    off=(n-1)*28+((n-1)//18)*8
    for row in range(16):
        for col in range(16):
            assert x+col<376 and y+row<40
            bit=row<14 and font[off+row*2+col//8]&(128>>(col%8))
            text[(y+row)*376+x+col]=8 if bit else 15
    x+=16
# Unused canvas is zero, not index8. Glyph cell pixels explicitly set plane3.
# Source5f49 clears canvas before rendering; only each16x16 glyph cell receives8/15.
used=bytearray(376*40);x=y=i=0
while i<len(stream):
    if stream[i]==10:x=0;y+=20;i+=1;continue
    i+=2
    for row in range(16):used[(y+row)*376+x:(y+row)*376+x+16]=bytes([1])*16
    x+=16
for i in range(len(text)):
    if not used[i]:text[i]=0
schedule=Path('Builds/OriginalUiEvidence/opening-scene11-timeline.bytes').read_bytes()
assert hashlib.sha256(schedule).hexdigest()=='f6b86fbe65ade34ed1aa56b3f00c1fa31fbd6fc87056829dbec3cf6e1a6337bb'
count,duration=struct.unpack_from('<II',schedule,8);assert(count,duration)==(120,7188)
events=[struct.unpack_from('<IHH48s',schedule,16+i*56) for i in range(count)]
folder=Path('Builds/EraScrollValidation/scene11');raw=bytearray(307200);cursor=0;tm=rm=128
ror=lambda v,n:((v>>n)|(v<<(8-n)))&255
def reveal(src,xb,y,w,h,mask):
    for row in range(h):
        for col in range(w):
            s=src[row*w+col]
            if s and mask&(128>>(col%8)):raw[(y+40+row)*640+xb*8+col]=s
        mask=ror(mask,((h-row)&3)+1)
    return mask|ror(mask,5)
for index in range(4):
    irq=int((folder/('character%d.irq'%index)).read_text())
    while cursor<count and events[cursor][0]<=irq:
        _,op,arg,palette=events[cursor];cursor+=1
        if op==1:raw[:]=bytes(307200)
        elif op==2:raw[140*640:340*640]=picture
        elif op==3:
            for row in (*range(140),*range(340,480)):
                for col in range(640):raw[row*640+col]|=8
        elif op==4:
            for row in range(200):
                d=(140+row)*640;s=(arg&254)*2+row*128
                for col in range(632):raw[d+col]=(raw[d+col]&8)|(raw[d+col+8]&7)
                for bit in range(8):raw[d+632+bit]=(raw[d+632+bit]&8)|sum(((encoded[s+p]>>(7-bit))&1)<<p for p in range(3))
        elif op==5:raw[140*640:340*640]=bytes([7])*(200*640)
        elif op==6:saved=bytearray().join(raw[(220+row)*640+32:(220+row)*640+608] for row in range(40))
        elif op==7:tm=reveal(text,16,180,376,40,tm)
        elif op==8:rm=reveal(saved,4,180,576,40,rm)
        else:assert op in (0,9)
    actual=(folder/('character%d.indices'%index)).read_bytes()
    assert actual==raw,'Final source VRAM mismatch%d:%d'%(index,sum(a!=b for a,b in zip(actual,raw)))
    assert (folder/('character%d.palette'%index)).read_bytes()==palette
png=module('png','Test-SelectionPixels.py')
for index in range(4):
    indices=(folder/('character%d.indices'%index)).read_bytes();pal=(folder/('character%d.palette'%index)).read_bytes()
    digital=lambda n:(n*4*255+31)//63
    colors=[bytes((digital(pal[p+1]),digital(pal[p+2]),digital(pal[p]))) for p in range(0,48,3)]
    w,h,rgb=png.read_png((folder/('character%d.png'%index)).read_bytes());assert(w,h)==(1280,800)
    actual=b''.join(rgb[((40+y)*w+320)*3:((40+y)*w+960)*3] for y in range(480))
    assert actual==b''.join(colors[p] for p in indices)
print('PASS cb11 actual Player:4x307200 source VRAM+RGB exact/original inverse font/32stride128 shifts/ending fade;NOT originalruntime1:1 or production delivery')
