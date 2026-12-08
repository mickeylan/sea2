"""Repair only referenced GRAPH city background placement from existing local city.
Never run the historical broad extractor: read exactly GRAPH.DAT[68B3,+22221).
Terrain/sprite rectangle and palette remain byte-identical. Originals read-only.
Default writes candidate/evidence; --apply publishes to the existing Unity bank.
"""
import ast
import hashlib
import json
import struct
from collections import Counter
from pathlib import Path
import sys


def need(ok, message):
    if not ok:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def function(path, name, scope):
    tree = ast.parse(Path(path).read_text(encoding='utf-8'))
    node = next(n for n in tree.body if isinstance(n, ast.FunctionDef) and n.name == name)
    exec(compile(ast.fix_missing_locations(ast.Module(body=[node], type_ignores=[])), path, 'exec'), scope)
    return scope[name]


def main():
    old_path = Path('Builds/OriginalPortEvidence/john-start-city.bytes')
    old = old_path.read_bytes()
    need(sha(old) == '55db2ed10ec5fb1fe68b6b652dba853f1dacbba22ca3a777d820446b6c93decb', 'historical local city identity')
    need(len(old) == 307256 and old[:8] == b'S2JCITY1', 'local city shape')
    with Path('F:/test/DHH2/GRAPH.DAT').open('rb') as f:
        f.seek(0x68b3)
        raw = f.read(22221)
    need(len(raw) == 22221, 'bounded actual GRAPH span')
    need(sha(raw) == 'facde85c7b13fde2b5def0743d05e57013e1e1945744e2b28886eac8c712a04f', 'referenced GRAPH span identity')
    scope = dict(struct=struct, need=need)
    background, used = function('tools/Render-JohnStartingCity.py', 'packed', scope)(raw)
    scope2 = dict(struct=struct, require=need, Counter=Counter)
    w, h, independent, stats = function('tools/Extract-OriginalBackground.py', 'decode_graph', scope2)(raw, 'packed')
    need((w, h, used) == (640, 400, 22221) and background == independent, 'independent packed decoders')
    before = old[8:307208]
    # Independently bind the newly read span to the old local source composition.
    for y in range(400):
        for x in range(640):
            if not (96 <= x < 480 and 48 <= y < 432):
                need(before[y*640+x] == independent[y*640+x], 'source span versus old unobscured GRAPH')
    canvas = bytearray(307200)
    canvas[40*640:440*640] = background
    for y in range(48, 432):
        canvas[y*640+96:y*640+480] = before[y*640+96:y*640+480]
    checks = 0
    for y in range(480):
        for x in range(640):
            expected = before[y*640+x] if 96 <= x < 480 and 48 <= y < 432 else independent[(y-40)*640+x] if 40 <= y < 440 else 0
            need(canvas[y*640+x] == expected, 'full composition oracle')
            checks += 1
    result = old[:8]+canvas+old[307208:]
    out = Path('Builds/CityBackgroundY40')
    out.mkdir(parents=True, exist_ok=True)
    (out/'john-start-city.bytes').write_bytes(result)
    report = dict(originalRead='GRAPH.DAT', offset=0x68b3, bytes=22221, rawSha256=sha(raw), oldLocalSha256=sha(old), bankSha256=sha(result), backgroundPhysicalY=40, terrainPhysicalRect=[96,48,384,384], fullCanvasChecks=checks, independentDecoderStats=stats, limits=['Source indexed projection, not original execution or whole UI acceptance', 'Historical broad extractor not executed; no CHAR/DATA/KAO/saves read', 'Original dynamic text coordinates and palette unchanged'])
    (out/'manifest.json').write_text(json.dumps(report, indent=2)+'\n', encoding='utf-8')
    if '--apply' in sys.argv:
        target = Path('Assets/StreamingAssets/OriginalCity/john-start-city.bytes')
        current = target.read_bytes()
        need(current == old or current == result, 'refuse unrelated Unity bank changes')
        target.write_bytes(result)
    print('PASS boundedGRAPH22221B/twoindependentdecoders/307200compositionpixels/147456terrain-spritepixelsunchanged/palette48unchanged/Y40-once; bankSHA='+sha(result)+' applied='+str('--apply' in sys.argv))


if __name__ == '__main__':
    main()
