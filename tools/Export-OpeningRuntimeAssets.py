"""Package verified opening assets under StreamingAssets, separate from listening exports.
Only copies modern derived artifacts; never executes or changes original files.
"""
from pathlib import Path
import hashlib,json
root=Path('Builds/OriginalUiEvidence');out=Path('Assets/StreamingAssets/Opening');out.mkdir(parents=True,exist_ok=True)
assets=[('opening.pictures','opening-picture-bank.bytes'),('opening.text.original','opening-text.bytes'),('opening.cb1.scroll','opening-era-scroll-timeline.bytes'),('opening.cb1.ending','opening-cb1-ending.bytes'),('opening.cb2','opening-era-page-timeline.bytes')]
assets += [('opening.cb%d'%(n+3),'opening-character%d-timeline.bytes'%n) for n in range(5)]
assets += [('opening.cb%d'%n,'opening-scene%d-timeline.bytes'%n) for n in range(8,12)]
records=[]
for id,name in assets+[('opening.music.main','opening-scene-lifetime-conditional-ym3812.wav')]:
    source=Path('Builds/OpeningAudio')/name if name.endswith('.wav') else root/name
    data=source.read_bytes();sha=hashlib.sha256(data).hexdigest()
    if name.endswith('.wav'):assert sha=='aa5070a99366caf5c614ba80a5c6b6c478fb47bebf48dfffd64c9235527a840b'
    target=out/name
    if not target.exists() or target.read_bytes()!=data:target.write_bytes(data)
    assert target.read_bytes()==data
    records.append(dict(id=id,file=name,bytes=len(data),sha256=sha))
manifest=dict(format='sea2.opening.assets.v1',language='zh-Hant-original',audio=dict(id='opening.music.main',loop=False,control='source-conditioned register timeline including original repeat-disable and driver fade/stop',frames=8063155,sampleRate=48000),limitations=['conditional timing; not original runtime lifetime certification','Simplified conversion deferred'],assets=records)
(out/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
assert len({r['id'] for r in records})==len(records)==15
print('PASS opening packaging:15stableIDs/%dbytes/byte-exact copies/WAVidentity/no external original access'%sum(r['bytes'] for r in records))
