"""Independent source/pixel oracle for cb3, including actual Player captures."""
from pathlib import Path
import struct, importlib.util, hashlib
import OpeningSceneTiming as timing
import importlib, sys
second='--second' in sys.argv
third='--third' in sys.argv
fourth='--fourth' in sys.argv
fifth='--fifth' in sys.argv
scene8='--scene8' in sys.argv
scene9='--scene9' in sys.argv
scene10='--scene10' in sys.argv
page=7 if scene10 else 6 if scene9 else 5 if scene8 else 4 if fifth else 3 if fourth else 2 if third else int(second)
record=page+3
spec=importlib.util.spec_from_file_location('bank',Path(__file__).with_name('Export-OpeningPictureBank.py'))
bank=importlib.util.module_from_spec(spec);spec.loader.exec_module(bank)
pictures=bank.parse(Path('Builds/OriginalUiEvidence/opening-picture-bank.bytes').read_bytes())
exe=Path('F:/test/DHH2/OPEN.EXE').read_bytes();font=Path('F:/test/DHH2/1.PAT').read_bytes()
assert hashlib.sha256(exe).hexdigest()==timing.OPEN_SHA256
assert hashlib.sha256(font).hexdigest()=='c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c'
def slot(code):
    hi,lo=code>>8,code&255
    if hi==0x82 and 0xa0<=lo<=0xf3:return ((lo+0x60)&255)+0xeb
    tail=lo-0x30+1 if 0x30<=lo<=0x39 else lo-0x41+11 if 0x41<=lo<=0x5a else lo-0x61+37 if 0x61<=lo<=0x7a else lo-0x80+63
    return tail if hi==0x81 else (hi-0x92)*188+590+tail
textHeight=200 if scene10 else 104 if scene9 else 64 if scene8 else 240 if fifth else 192 if fourth else 176 if page else 216
textWidth=304 if scene10 else 320 if scene8 or scene9 else 304 if fifth else 336 if third or fourth else 288
text=bytearray(textWidth*textHeight);x=y=0
for table,enlarge in ((0x898,True),(0x8ae,False)):
    ptr=struct.unpack_from('<H',exe,0xa2b0+table+page*2)[0];stream=exe[0xa2b0+ptr:exe.index(0,0xa2b0+ptr)]
    i=0
    while i<len(stream):
        if stream[i]==10:x=0;y+=36 if enlarge else 20;i+=1;continue
        code=int.from_bytes(stream[i:i+2],'big');i+=2;n=slot(code);off=(n-1)*28+((n-1)//18)*8;scale=2 if enlarge else 1
        for row in range(16*scale):
            for col in range(16*scale):
                bit=row//scale<14 and font[off+(row//scale)*2+(col//scale)//8]&(128>>((col//scale)%8))
                assert y+row<textHeight and x+col<textWidth
                text[(y+row)*textWidth+x+col]=7 if bit else 0
        x+=16*scale
    if enlarge:
        # Source5fca..5fe2 resets body row for pages5/6/8/9, even with an empty name.
        y=0 if page in (5,6,8,9) else y+36
        x=0
schedule=Path('Builds/OriginalUiEvidence/'+('opening-scene10-timeline.bytes' if scene10 else 'opening-scene9-timeline.bytes' if scene9 else 'opening-scene8-timeline.bytes' if scene8 else 'opening-character%d-timeline.bytes'%page)).read_bytes()
count,duration=struct.unpack_from('<II',schedule,8)
assert (count,duration)==((150,5219) if scene10 else (76,2403) if scene9 else (132,2900) if scene8 else (162,3413) if fifth else (150,3744) if fourth else (132,3373) if third else (147,3230) if second else (126,2492))
tables=struct.unpack_from('<35h',exe,0xa2b0+0x8f6)
if scene10:
    assert schedule[16:64]==exe[0xa2b0+0xb6a:0xa2b0+0xb9a]
    motion=struct.unpack_from('<8H',exe,0xa2b0+0xb6a);xt=struct.unpack_from('<8H',exe,0xa2b0+0xb7a);yt=struct.unpack_from('<8H',exe,0xa2b0+0xb8a)
elif scene9:
    assert schedule[16:48]==exe[0xadfa:0xae1a]
    motion=struct.unpack_from('<16H',exe,0xadfa)
elif scene8:
    assert schedule[16:32]==exe[0xa2b0+0xb3a:0xa2b0+0xb4a]
    spriteSlots=struct.unpack_from('<8H',exe,0xa2b0+0xb3a)
elif fifth:
    assert schedule[16:202]==exe[0xa2b0+0xa80:0xa2b0+0xb3a]
    phase=struct.unpack_from('<31h',exe,0xa2b0+0xa80);xt=struct.unpack_from('<31h',exe,0xa2b0+0xabe);yt=struct.unpack_from('<31h',exe,0xa2b0+0xafc)
elif fourth:
    assert schedule[16:130]==exe[0xa2b0+0xa0e:0xa2b0+0xa80]
    phase=struct.unpack_from('<19h',exe,0xa2b0+0xa0e);xt=struct.unpack_from('<19h',exe,0xa2b0+0xa34);yt=struct.unpack_from('<19h',exe,0xa2b0+0xa5a)
elif third:
    assert schedule[16:172]==exe[0xa2b0+0x972:0xa2b0+0xa0e]
    phase=struct.unpack_from('<26h',exe,0xa2b0+0x972);xt=struct.unpack_from('<26h',exe,0xa2b0+0x9a6);yt=struct.unpack_from('<26h',exe,0xa2b0+0x9da)
elif second:
    assert schedule[16:64]==exe[0xa2b0+0x942:0xa2b0+0x972]
    xt=struct.unpack_from('<12h',exe,0xa2b0+0x942);yt=struct.unpack_from('<12h',exe,0xa2b0+0x95a)
else:assert schedule[16:86]==exe[0xa2b0+0x8f6:0xa2b0+0x93c]
slots=struct.unpack_from('<25h',exe,0xa2b0+0x8c4)
live=list(tables[:7]);start=tables[7:14];by=tables[14:21];end=tables[21:28];ey=tables[28:35]
px=[0]*7;py=[0]*7;raw=bytearray(307200);mask=128;tm=128
ror=lambda v,n:((v>>n)|(v<<(8-n)))&255
def copy(pic,xb,y,sp=None,dp=None):
    w,h,src=pictures[record,pic]
    for row in range(h):
        dest=(y+40+row)*640+xb*8
        if sp is None:raw[dest:dest+w]=src[row*w:(row+1)*w]
        else:
            for x in range(w):raw[dest+x]=(raw[dest+x] & (15^(1<<dp)))|(((src[row*w+x]>>sp)&1)<<dp)
def masked(src,xb,y,w,h,mask,plane=None):
    for row in range(h):
        for col in range(w):
            if mask&(128>>(col%8)):
                d=(y+40+row)*640+xb*8+col;s=src[row*w+col]
                if plane is None:
                    if s:raw[d]=s
                else:raw[d]=(raw[d]&(15^(1<<plane)))|(s&(1<<plane))
        mask=ror(mask,((h-row)&3)+1)
    return mask|ror(mask,5)
def erase(xb,y):
    for row in range(32):
        for x in range(32):raw[(y+40+row)*640+xb*8+x]&=8
folder=Path('Builds/EraScrollValidation/'+('scene10' if scene10 else 'scene9' if scene9 else 'scene8' if scene8 else 'character%d'%page))
oldX=oldY=0
def erase3(xb,y):
    width,height=(136,136) if fifth else (56,64) if fourth else (96,96) if third else (168,168)
    for row in range(height):
        for x in range(width):raw[(y+40+row)*640+xb*8+x]&=7
shots=[int((folder/('character%d.irq'%i)).read_text()) for i in range(4)]
events=[struct.unpack_from('<IHH48s',schedule,(64 if scene10 else 48 if scene9 else 32 if scene8 else 202 if fifth else 130 if fourth else 172 if third else 64 if second else 136)+i*56) for i in range(count)]
cursor=0
for index,irq in enumerate(shots):
    while cursor<count and events[cursor][0]<=irq:
        _,op,arg,palette=events[cursor];cursor+=1
        if scene10:
            if op==1:raw[:]=bytes(307200)
            elif op in (2,3):
                erase(oldX,oldY)
                x,y=(xt[arg],yt[arg]) if op==2 else (42,136)
                src=pictures[3,motion[arg%8]][2]
                for row in range(32):
                    for col in range(32):raw[(y+40+row)*640+x*8+col]|=src[row*32+col]
                oldX,oldY=x,y
            elif op==4:erase(42,136)
            elif op==5:saved=bytearray().join(raw[(104+row)*640+48:(104+row)*640+352] for row in range(200))
            elif op==6:tm=masked(text,6,64,304,200,tm)
            elif op==7:mask=128
            elif op in (8,9):
                group,q=divmod(arg,4)
                w,h,src=pictures[10,0] if group==0 else (304,200,saved) if group==1 else pictures[10,4]
                x,y=((11,48),(6,64),(38,72))[group]
                if op==8:mask=masked(src,x,y,w,h,mask,q)
                else:
                    for row in range(h):
                        for col in range(w):
                            d=(y+40+row)*640+x*8+col;raw[d]=(raw[d]&(15^(1<<q)))|(src[row*w+col]&(1<<q))
            elif op==10:copy(1+arg,46,120)
            else:assert op==0
            continue
        if scene9:
            if op==1:raw[:]=bytes(307200)
            elif op==2:
                a,b=motion[arg]&15,(motion[arg]>>4)&15
                if a!=15:copy(a,27,72)
                if b!=15:copy(5+b,17,200)
            elif op==6:tm=masked(text,36,128,320,104,tm)
            elif op==7:mask=128
            elif op==8:
                w,h,src=pictures[9,10];mask=masked(src,11,48,w,h,mask,arg)
            elif op==9:copy(10,11,48,arg,arg)
            else:assert op==0
            continue
        if scene8:
            if op==1:raw[:]=bytes(307200)
            elif op==2:
                for g,(x,y) in enumerate(((42,96),(45,176),(53,88))):
                    if 8*g<=arg<25+8*g:copy(spriteSlots[arg%8],x,y)
                    else:
                        for row in range(64):
                            for col in range(64):raw[(y+40+row)*640+x*8+col]&=8
            elif op==6:tm=masked(text,6,176,320,64,tm)
            elif op==7:mask=128
            elif op==8:
                w,h,src=pictures[8,5];mask=masked(src,11,48,w,h,mask,arg)
            elif op==9:copy(5,11,48,arg,arg)
            elif op==10:copy(6+arg,43,120)
            elif op==11:copy(9+arg,46,192)
            elif op==12:copy(12+arg,55,112)
            else:assert op==0
            continue
        if fifth:
            if op==1:raw[:]=bytes(307200)
            elif op in (2,3):
                erase3(oldX,oldY)
                if op==2:x,y,p,q=48,16,1 if (arg&7)<4 else 2,arg%4
                else:x,y,p,q=xt[arg],yt[arg],1 if phase[arg]<4 else 2,phase[arg]%4
                copy(p,x,y,q,3);oldX,oldY=x,y
            elif op==5:erase3(oldX,oldY);copy(0,18,232)
            elif op==6:tm=masked(text,36,64,304,240,tm)
            elif op==7:mask=128
            elif op==8:
                p,q=divmod(arg,4);w,h,src=pictures[7,p];mask=masked(src,11 if p==3 else 20,48,w,h,mask,q)
            elif op==9:
                p,q=divmod(arg,4);copy(p,11 if p==3 else 20,48,q,q)
            elif op==10:copy(5+arg,25,88)
            else:assert op==0
            continue
        if fourth:
            if op==1:raw[:]=bytes(307200)
            elif op in (2,3):
                erase3(oldX,oldY)
                if op==2:x,y,p,q=xt[arg],yt[arg],1 if phase[arg]<4 else 2,phase[arg]%4
                else:x,y,p,q=58,176,1,arg%4
                copy(p,x,y,q,3);oldX,oldY=x,y
            elif op==5:erase3(oldX,oldY);copy(0,58,176)
            elif op==6:tm=masked(text,6,64,336,192,tm)
            elif op==7:mask=128
            elif op==8:
                p,q=divmod(arg,4);w,h,src=pictures[6,p];mask=masked(src,11 if p==3 else 45,48 if p==3 else 80,w,h,mask,q)
            elif op==9:
                p,q=divmod(arg,4);copy(p,11 if p==3 else 45,48 if p==3 else 80,q,q)
            elif op==10:copy(5+arg,47,128)
            else:assert op==0
            continue
        if third:
            if op==1:raw[:]=bytes(307200)
            elif op==2:
                erase3(oldX,oldY);copy(1 if phase[arg]<4 else 2,xt[arg],yt[arg],phase[arg]%4,3);oldX,oldY=xt[arg],yt[arg]
            elif op==5:erase3(oldX,oldY);copy(0,7,232)
            elif op==6:tm=masked(text,36,64,336,176,tm)
            elif op==7:mask=128
            elif op==8:
                p,q=divmod(arg,4);w,h,src=pictures[5,p];mask=masked(src,11 if p==3 else 23,48 if p==3 else 64,w,h,mask,q)
            elif op==9:
                p,q=divmod(arg,4);copy(p,11 if p==3 else 23,48 if p==3 else 64,q,q)
            elif op==10:copy(5+arg,26,112)
            else:assert op==0
            continue
        if second:
            if op==1:raw[:]=bytes(307200)
            elif op in (2,3,4):
                erase3(oldX,oldY)
                if op==2:x,y,p,q=38,32,1 if (arg&7)<4 else 2,arg&3
                elif op==3:x,y,p,q=xt[arg],yt[arg],1 if ((arg+1)&7)<4 else 2,(arg+1)&3
                else:x,y,p,q=21,56,1 if ((arg-3)&7)<4 else 2,(arg+1)&3
                copy(p,x,y,q,3);oldX,oldY=x,y
            elif op==5:erase3(oldX,oldY);copy(0,21,56)
            elif op==6:tm=masked(text,6,64,288,176,tm)
            elif op==7:mask=128
            elif op==8:
                p,q=divmod(arg,4);w,h,src=pictures[4,p];mask=masked(src,11 if p==3 else 24,48,w,h,mask,q)
            elif op==9:
                p,q=divmod(arg,4);copy(p,11 if p==3 else 24,48,q,q)
            elif op==10:copy(5+arg,54,120)
            else:assert op==0
            continue
        if op==1:raw[:]=bytes(307200);copy(5,11,48,0,3)
        elif op==2:
            for i in range(7):
                erase(px[i],py[i])
                if live[i]>=start[i]:
                    if live[i]>=end[i]:live[i]=end[i];y=ey[i]
                    else:y=by[i]+int((start[i]-live[i])*(by[i]-ey[i])/(end[i]-start[i]))
                    sprite=pictures[3,slots[arg]][2]
                    for row in range(32):
                        for x in range(32):raw[(y+40+row)*640+live[i]*8+x]|=sprite[row*32+x]
                    px[i],py[i]=live[i],y
                live[i]+=2
        elif op==3:
            for i in range(7):erase(px[i],py[i])
            copy(5,11,48)
        elif op==4:tm=masked(text,36,64,288,216,tm)
        elif op==5:copy(8+arg,23,104)
        elif op==7:mask=128
        elif op==8:
            p,q=divmod(arg,4);w,h,src=pictures[3,p];mask=masked(src,11 if p==6 else 19,48 if p==6 else 64,w,h,mask,q)
        elif op==9:
            p,q=divmod(arg,4);copy(p,11 if p==6 else 19,48 if p==6 else 64,q,q)
        else:assert op==0
    actual=(folder/('character%d.indices'%index)).read_bytes()
    assert actual==raw,'Character%d source VRAM mismatch: %d'%(index,sum(a!=b for a,b in zip(actual,raw)))
    assert (folder/('character%d.palette'%index)).read_bytes()==palette
spec=importlib.util.spec_from_file_location('png',Path(__file__).with_name('Test-SelectionPixels.py'))
png=importlib.util.module_from_spec(spec);spec.loader.exec_module(png)
for i in range(4):
    indices=(folder/('character%d.indices'%i)).read_bytes();pal=(folder/('character%d.palette'%i)).read_bytes()
    digital=lambda n:(n*4*255+31)//63
    colors=[bytes((digital(pal[p+1]),digital(pal[p+2]),digital(pal[p]))) for p in range(0,48,3)]
    w,h,rgb=png.read_png((folder/('character%d.png'%i)).read_bytes());assert(w,h)==(1280,800)
    actual=b''.join(rgb[((40+y)*w+320)*3:((40+y)*w+960)*3] for y in range(480))
    assert actual==b''.join(colors[p] for p in indices)
print('PASS cb%d actual Player:4x307200 source VRAM and RGB exact/no masks/original font+sprites+singleplane transitions;NOT full intro/original runtime'%record)
