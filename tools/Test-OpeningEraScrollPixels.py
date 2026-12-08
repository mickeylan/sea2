"""Full raw viewport RGB validation of five real Player captures; not original runtime."""
import importlib.util
import json
from pathlib import Path
import re
pngspec=importlib.util.spec_from_file_location('png_reader',Path(__file__).with_name('Test-SelectionPixels.py'))
png=importlib.util.module_from_spec(pngspec)
pngspec.loader.exec_module(png)

spec=importlib.util.spec_from_file_location('bank_export',Path(__file__).with_name('Export-OpeningPictureBank.py'))
bank_module=importlib.util.module_from_spec(spec)
spec.loader.exec_module(bank_module)
import sys
continuous='--continuous' in sys.argv
folder=Path('Builds/EraScrollValidation/'+('continuous' if continuous else 'current'))
facts=json.loads(Path('Builds/OriginalUiEvidence/opening-era-scroll.json').read_text())
bank=bank_module.parse(Path('Builds/OriginalUiEvidence/opening-picture-bank.bytes').read_bytes())
background=bank[0,4][2]
strip=bank[0,5][2]
log=(folder/'player.log').read_text(encoding='utf-8')
frames=re.findall(r'ERA_CAPTURE frame=(\d+) rawSha=([0-9a-f]+)',log)
assert len(frames)==5
assert ('PASS continuous opening subset:8319IRQs/prefixThenCb1/noAudioRestart/' if continuous else
        'PASS bounded era Player:2734IRQs/106frames/5freshcaptures') in log
assert not re.search(r'^FAIL(?:\s|:)',log,re.M) and 'Exception:' not in log
previous=None
for checkpoint,(frame,digest) in enumerate(frames):
    frame=int(frame)
    event=facts['events'][frame+1]
    assert event['frame']==frame and digest==event['rawSha256']
    raw=bytearray(640*480)
    for row in range(128):
        raw[(160+row)*640+40:(160+row)*640+576]=background[row*536:(row+1)*536]
    for row in range(120):
        for x in range(536):
            pos=(164+row)*640+40+x
            raw[pos]=(raw[pos]&8)|(strip[((frame+row)%120)*536+x]&7)
    palette=bytes.fromhex(event['palette'])
    digital=lambda n: (n*4*255+31)//63
    rgb=[bytes((digital(palette[i+1]),digital(palette[i+2]),digital(palette[i]))) for i in range(0,48,3)]
    expected=b''.join(rgb[p] for p in raw)
    width,height,screen=png.read_png((folder/('era%d.png'%checkpoint)).read_bytes())
    assert (width,height)==(1280,800)
    actual=b''.join(screen[((40+y)*width+320)*3:((40+y)*width+960)*3] for y in range(480))
    assert actual==expected,'Full viewport RGB mismatch at checkpoint%d'%checkpoint
    if previous is not None:
        assert actual!=previous,'Expected changing era frame'
    previous=actual
print('PASS real era Player:5x307200RGB pixels exact;no masks;distinct dynamic checkpoints;NOT original runtime/full intro')
