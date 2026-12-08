"""Verify actual cb1 tail pixels against frozen-source planar oracle; not full intro."""
import importlib.util
from pathlib import Path
import hashlib
import re
import sys
import OpeningSceneTiming as timing
continuous = '--continuous' in sys.argv
ending = continuous or '--ending' in sys.argv
icons = ending or '--icons' in sys.argv


def load(name):
    spec=importlib.util.spec_from_file_location(name,Path(__file__).with_name(name+'.py'))
    module=importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module

bank=load('Export-OpeningPictureBank').parse(Path('Builds/OriginalUiEvidence/opening-picture-bank.bytes').read_bytes())
png=load('Test-SelectionPixels')
raw=bytearray(640*480)
def paste(picture,x,y):
    width,height,pixels=bank[0,picture]
    for row in range(height):
        raw[(y+row)*640+x:(y+row)*640+x+width]=pixels[row*width:(row+1)*width]
paste(4,40,160)
strip=bank[0,5][2]
for row in range(120):
    for x in range(536):
        d=(164+row)*640+40+x
        raw[d]=(raw[d]&8)|(strip[((105+row)%120)*536+x]&7)
paste(6,40,160)
for step in range(5):
    before=bytes(raw)
    for row in range(128):
        for x in range(584):
            d=(160+row)*640+x
            raw[d]=(before[d]&8)|(before[d+8]&7)
paste(6,0,160)
paste(8,528,152)
if icons:
    for frame in range(18):
        paste(8,528,152)
        si=frame if frame<5 else frame-4
        slot=si if frame<5 else si&3
        pixels=bank[0,10+slot][2]
        top=(si+33)*16 if frame<5 else 608
        bottom=(38-si)*16 if frame<5 else 528
        for xpos,ypos in ((top,152),(bottom,272)):
            for row in range(32):
                for x in range(32):
                    pixel=pixels[row*32+x]
                    if pixel: raw[(ypos+row)*640+xpos+x]=pixel
    paste(8,528,152)
    for row in range(480):
        if row<140 or row>=340:
            for x in range(640): raw[row*640+x]|=8
if ending:
    # Decode original fixed packet independently of exported runtime pixels.
    series=load('Trace-OriginalOpeningSeries')
    graph=Path('F:/test/DHH2/OPGRAPH.LZW').read_bytes()
    assert hashlib.sha256(graph).hexdigest()==series.opening.GRAPH_SHA
    w,h,pixels,_=series.decode_three_plane(graph[0x6f7fd:0x6f7fd+0x3594])
    assert (w,h)==(640,128)
    for i,pixel in enumerate(pixels): raw[102400+i]=(raw[102400+i]&8)|pixel
folder=Path('Builds/EraScrollValidation/'+('continuous' if continuous else 'ending' if ending else 'icons' if icons else 'tail'))
log=(folder/'player.log').read_text(encoding='utf-8')
assert 'Exception:' not in log
match=re.search(r'PASS cb1 (?:tail:5shifts/pic6thenpic8|icons:18frames/outerplane3|ending:4094IRQs/1713)/rawSha=([0-9a-f]+)',log)
assert match and match[1]==hashlib.sha256(raw).hexdigest(),'actual terminal raw state mismatch'
# Palette216=1e6; low eight colors white except0, upper eight black.
white=(15*4*255+31)//63
palette=timing.PALETTES[0x246 if ending else 0x276 if icons else 0x216]
digital=lambda n:(n*4*255+31)//63
colors=[bytes((digital(palette[i+1]),digital(palette[i+2]),digital(palette[i]))) for i in range(0,48,3)]
expected=b''.join(colors[p] for p in raw)
w,h,rgb=png.read_png((folder/('ending.png' if ending else 'icons.png' if icons else 'tail.png')).read_bytes())
assert (w,h)==(1280,800)
actual=b''.join(rgb[((40+y)*w+320)*3:((40+y)*w+960)*3] for y in range(480))
assert actual==expected,'actual full viewport RGB mismatch'
print('PASS cb1 '+('ending' if ending else 'icons' if icons else 'tail')+':307200RGB pixels exact/no masks;frozen-source planar oracle;NOT full intro')
