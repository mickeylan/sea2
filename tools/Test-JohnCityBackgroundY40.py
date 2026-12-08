"""Read-only local bank regression; never read original files or invoke extractors."""
from pathlib import Path
import hashlib
import json
import sys

old = Path('Builds/OriginalPortEvidence/john-start-city.bytes').read_bytes()
new = Path('Builds/CityBackgroundY40/john-start-city.bytes' if '--candidate' in sys.argv else 'Assets/StreamingAssets/OriginalCity/john-start-city.bytes').read_bytes()
report = json.loads(Path('Builds/CityBackgroundY40/manifest.json').read_text(encoding='utf-8'))
sha = lambda b: hashlib.sha256(b).hexdigest()
assert sha(old) == '55db2ed10ec5fb1fe68b6b652dba853f1dacbba22ca3a777d820446b6c93decb'
assert sha(new) == 'd538a95427c3f9a70a2ef46667cdb78c9e0cd4d8b109714105e72fcf24bddba6' == report['bankSha256']
assert len(old) == len(new) == 307256 and old[:8] == new[:8] == b'S2JCITY1'
assert old[307208:] == new[307208:]
# The runtime must accept this exact verified bank, retaining a strict hash gate.
host = Path('Assets/Scripts/OriginalJohnCityPlayer.cs').read_text(encoding='utf-8-sig')
assert 'public const string BankSha="'+sha(new)+'";' in host
assert 'hash.ComputeHash(data)' in host and '!=BankSha)' in host
assert 'throw new InvalidDataException("John city bank identity.")' in host
a, b = old[8:307208], new[8:307208]
terrain = 0
side = 0
for y in range(480):
    for x in range(640):
        if 96 <= x < 480 and 48 <= y < 432:
            assert b[y*640+x] == a[y*640+x]
            terrain += 1
        elif x < 96 or x >= 480:
            expected = a[(y-40)*640+x] if 40 <= y < 440 else 0
            assert b[y*640+x] == expected
            side += 1
        elif y < 40 or y >= 440:
            assert b[y*640+x] == 0
assert terrain == 147456 and side == 122880
assert report['bytes'] == 22221 and report['offset'] == 0x68b3
assert report['backgroundPhysicalY'] == 40 and report['fullCanvasChecks'] == 307200
assert 'canvas[640*40:640*440]=background' in Path('tools/Render-JohnStartingCity.py').read_text()
print('PASS cityGRAPH-Y40/sourcepinnedbank307256B/147456terrain-spritepixels+paletteunchanged/122880independentsidebarpixels/outerblack/sourcegeneratorY40once; nooriginalread/execution; NOTwholeUIacceptance')
