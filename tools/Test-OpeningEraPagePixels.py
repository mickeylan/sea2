"""Actual era-page8 Player pixels vs independently decoded original text canvas."""
from pathlib import Path
import importlib.util
import re
import OpeningSceneTiming as timing
spec=importlib.util.spec_from_file_location('png',Path(__file__).with_name('Test-SelectionPixels.py'))
png=importlib.util.module_from_spec(spec);spec.loader.exec_module(png)
folder=Path('Builds/EraScrollValidation/page8')
log=(folder/'player.log').read_text(encoding='utf-8')
assert 'PASS continuous era page:14972IRQs/oneDSP/WAV/page8originalglyphs/' in log
assert 'Exception:' not in log and not re.search(r'^FAIL',log,re.M)
raw=(folder/'page0.indices').read_bytes();pal=(folder/'page0.palette').read_bytes()
assert len(raw)==307200 and pal==timing.PALETTES[0x336]
planes=Path('Builds/OriginalUiEvidence/opening-page8-planar-oracle.bytes').read_bytes()
text=bytes(sum(1<<p for p in range(4) if planes[i//8*4+p]&(128>>(i%8))) for i in range(576*40))
expected=bytearray([7]*(640*200))
# 2975 masks only nonzero-source pixels; untouched cleared canvas stays
# index7 from B1F. Source-bit diagnosis found zero mismatches under this rule.
for y in range(40):
    for x in range(576):
        if text[y*576+x]:expected[(80+y)*640+32+x]=text[y*576+x]
assert raw[140*640:340*640]==expected,'Real era text rectangle differs from independently decoded original glyphs'
for checkpoint in range(3):
    indices=(folder/('page%d.indices'%checkpoint)).read_bytes()
    palette=(folder/('page%d.palette'%checkpoint)).read_bytes()
    digital=lambda n:(n*4*255+31)//63
    colors=[bytes((digital(palette[p+1]),digital(palette[p+2]),digital(palette[p]))) for p in range(0,48,3)]
    rgb=b''.join(colors[p] for p in indices)
    w,h,shot=png.read_png((folder/('page%d.png'%checkpoint)).read_bytes());assert (w,h)==(1280,800)
    actual=b''.join(shot[((40+y)*w+320)*3:((40+y)*w+960)*3] for y in range(480))
    assert actual==rgb,'Real viewport palette/index mapping mismatch'
assert (folder/'page2.palette').read_bytes()==bytes(48)
print('PASS actual era page8:128000 source-derived central pixels incl23040 original-font text pixels;3x307200RGB index/palette exact;blackend;NOT Simplified/fullintro/originalruntime')
