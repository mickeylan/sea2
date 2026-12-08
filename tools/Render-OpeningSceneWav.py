"""Offline conditional12-scene opening -> original driver fade -> YM3812 WAV.

No original execution/saves/BIOS; no PCM fade, repeat-copy, normalization or
silence padding. NOT an original-runtime recording: instantaneous successful
helpers/no input/fresh diagnostic driver snapshots, nominal clocks, and no
external driver teardown after OPENexit until pending fade completes.
"""
import importlib.util
import json
from pathlib import Path
import struct
import wave

import OpeningMusicLifetime as lifetime
import OpeningMusicStream as stream
import OpeningSceneTiming as scene


def load(name, filename):
    spec=importlib.util.spec_from_file_location(name,Path(__file__).with_name(filename))
    module=importlib.util.module_from_spec(spec); spec.loader.exec_module(module)
    return module

wav=load('wavconversion','Render-OpeningWav.py')
repeat=load('repeataudit','Trace-OpeningMusicRepeat.py')
fadeaudit=load('fadeaudit','Trace-OpeningMusicFade.py')


def source_check(root):
    opening=(root/'OPEN.EXE').read_bytes(); driver=(root/'FMDRV.COM').read_bytes()
    wav.require(wav.sha(opening)==scene.OPEN_SHA256 and wav.sha(driver)==wav.DRIVER_SHA,'fresh fixedsource identities')
    repeat.validate(driver,opening); fadeaudit.validate(driver)
    for offset,palette in scene.PALETTES.items():
        wav.require(len(palette)==48 and palette==opening[scene.DS_FILE_BASE+offset:scene.DS_FILE_BASE+offset+48],
                    'exact source palette%x'%offset)
    for i,address,table in scene.SCENES:
        #Stored code offset excludes the512-byte MZ header used by listings.
        wav.require(struct.unpack_from('<H',opening,table)[0]+0x200==address,'12 callback table slot%d'%i)
    wav.require(opening[0x1a56:0x1a60].hex()=='061eb800008ec01f07cb','cleanup restoressegments only')
    wav.require(opening[0x4706:0x470c].hex()=='9933c22bc2cb','signed16abs helper')
    wav.require(driver[0x4da:0x4e4]==bytes(10) and driver[0x388:0x38c]==bytes(4),
                'explicit freshdriver zero percussion bases/counters and nullcallback')
    wav.require(opening[0x896b:0x8972].hex()=='b014900ee899c2','final AH2 duration20')
    return opening,driver


def render(root=Path('F:/test/DHH2'),output=Path('Builds/OpeningAudio')):
    output.mkdir(parents=True,exist_ok=True)
    wav.self_test(); lifetime.self_test(); scene.self_test()
    opening,driver=source_check(root)
    evidence=Path('Builds/OriginalUiEvidence')
    # Fresh existing source audit authenticates the parsed score, patch semantics,
    # modulation and old4096IRQ prefix. Never trust a historicalPASS alone.
    repeat.prior.audit(root,evidence)
    prefix_path=evidence/'opening-music-register-prefix.json'
    wav.require(wav.sha(prefix_path.read_bytes())==wav.TRACE_SHA,'fresh audited prefix identity')
    prefix=json.loads(prefix_path.read_text())
    source=json.loads((evidence/'opening-embedded-music-manifest.json').read_text())
    events=[c['events'] for c in source['channels']]
    patches={p:opening[0x93a0+p:0x93a0+p+22] for p in source['observedSharedPatchTargets']}
    timeline=scene.render_timeline(); e=timeline.events
    controls=[(e['disable'],'repeat',0),(e['fade40'],'fade',40),(e['fade20'],'fade',20)]
    result=lifetime.simulate(events,patches,repeat.prior.inputs(),
        stream.QueueClock(stream.tempo_increment(120),0,0,0,0,1),0,893,controls,
        (0,)*5,(0,)*5,0,0,0)
    old=stream.simulate_repeat_once(events,patches,repeat.prior.inputs(),
        stream.QueueClock(stream.tempo_increment(120),0,0,0,0,1),0,893,0)
    wav.require([w for w in result['writes'] if w['irq']<old['cutoffIRQ']]==old['writes'],
                'every delivered121s continuation request unchanged')
    wav.require(result['writes'][:len(prefix['writes'])]==prefix['writes'],'fresh sourceaudited shortprefix unchanged')
    wav.require(len(result['controls'])==3 and result['stopIRQ']>e['fade20'],'all controls executed before actual fade stop')
    initial=wav.startup_requests(driver)
    requests=initial+[(wav.ceil_div(w['irq']*512,3),w['register'],w['value']) for w in result['writes']]
    stop_frame=wav.ceil_div(result['stopIRQ']*512,3)
    # Synthesize bounded real chip release, then REMOVE exact trailing zeros.
    # No invented blanktail is ever delivered. Require final4096native samples0.
    native_frames=stop_frame+8192
    executable=wav.build(Path('Builds/AudioTools'))
    seq=output/'opening-scene-lifetime.seq'; pcm=output/'opening-scene-lifetime.native.pcm'
    seq.write_bytes(wav.encode(native_frames,requests)); wav.run([executable,seq,pcm])
    native=wav.pcm_array(pcm.read_bytes())
    wav.require(len(native)==native_frames and not any(native[-4096:]),'authentic release reached exactzero before bounded horizon')
    last=max(i for i,v in enumerate(native) if v)
    wav.require(last>=stop_frame-4096,'do not silently truncate a missing ending')
    frames=((last+1)*72*wav.SAMPLE_RATE)//wav.OPL_HZ+1
    raw=wav.resample(native,frames)
    # Trim exact zero48000Hz samples only; never alter a nonzero sample.
    samples=wav.pcm_array(raw)
    while samples and samples[-1]==0: samples.pop()
    frames=len(samples); raw=raw[:frames*2]
    path=output/'opening-scene-lifetime-conditional-ym3812.wav'
    with wave.open(str(path),'wb') as writer:
        writer.setparams((1,2,wav.SAMPLE_RATE,frames,'NONE','not compressed')); writer.writeframes(raw)
    metrics=wav.inspect_wav(path,frames)
    replay=output/'opening-scene-lifetime.replay.pcm'; wav.run([executable,seq,replay])
    wav.require(pcm.read_bytes()==replay.read_bytes(),'deterministic full nativePCM replay')
    muted=[]
    for at,reg,value in requests:
        if 0xb0<=reg<=0xb8: value &= 223
        if reg==0xbd: value &= 224
        muted.append((at,reg,value))
    mute_seq=output/'opening-scene-lifetime.muted.seq'; mute_pcm=output/'opening-scene-lifetime.muted.pcm'
    mute_seq.write_bytes(wav.encode(native_frames,muted)); wav.run([executable,mute_seq,mute_pcm])
    wav.require(not any(wav.pcm_array(mute_pcm.read_bytes())),'all triggers removed -> exactzero fulloutput')
    for name,expected in (
        ('opening-prefix-conditional-ym3812.wav','847e9df98b47c857e5310733dbd1dc0fdc7bd42125ae53a7934e8478e0ead4c6'),
        ('opening-firstpass-conditional-ym3812.wav','d0ad2fcbe12a8eb2aa21fe81a5e405e5f57952cdc8399fc77ccc8358ae0d9ce6'),
        ('opening-one-repeat-conditional-ym3812.wav','c6a6328939bc23943a104ad56a9bb590bd6817058431c16ea4a7b15837491ffe')):
        prior=output/name; wav.require(wav.sha(prior.read_bytes())==expected,'preserved olddelivery '+name)
        with wave.open(str(prior),'rb') as reader:
            n=reader.getnframes(); oldraw=reader.readframes(n)
        # Last cut sample(s) can interpolate a future frame not yet in oldexcerpt.
        wav.require(raw[:(n-2)*2]==oldraw[:(n-2)*2],'all olddelivery samples before interpolation cut unchanged '+name)
    trace={k:v for k,v in result.items() if k not in ('channels','clock','fade')}
    trace_path=output/'opening-scene-lifetime-registers.json'
    trace_path.write_text(json.dumps(trace,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    manifest={'kind':'conditional12scene-originalregisterfade-and-stop-NOT-original-runtime',
        'conditions':['noinput;successful instantaneous CPU/DOS/VGA/ROM/resource helpers',
            'fresh diagnostic zero pending/phases/globaltick, seed893;collapsed59resetwrites',
            'nullcallback and null percussion score, initial zero percussion bases/counters',
            'OPENexit is not full launcher lifetime; no external driver teardown until pendingfade finishes',
            'nominalPIT1193182/OPL3579546; sameIRQ writes zero instructiontime; no analogfilter'],
        'sceneControlsIRQ':e,'sceneEntries':timeline.scene_entries,'stopIRQ':result['stopIRQ'],
        'driverControls':result['controls'],'registerRequests':len(requests),'scoreRequests':len(result['writes']),
        'nativeFrames':native_frames,'lastNonzeroNativeFrame':last,'stopNativeFrame':stop_frame,
        'trailingNativeZeroSamplesRemoved':native_frames-last-1,'wav':metrics,
        'registerTraceSha256':wav.sha(trace_path.read_bytes()),'nativePcmSha256':wav.sha(pcm.read_bytes()),
        'verification':['26552delivered continuation requests exact','deterministic nativePCM replay exact',
            'trigger-muted entirePCM exactzero','all3oldWAV SHA unchanged','oldWAV pre-cut samples exact'],
        'sourceSha256':{'OPEN.EXE':wav.sha(opening),'FMDRV.COM':wav.sha(driver)},
        'toolSha256':{p.name:wav.sha(p.read_bytes()) for p in (Path(__file__),Path('tools/OpeningMusicLifetime.py'),Path('tools/OpeningSceneTiming.py'))}}
    manifest_path=output/'opening-scene-lifetime-wav-manifest.json'
    manifest_path.write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print('PASS scene-controlled WAV',json.dumps(metrics), 'stopIRQ',result['stopIRQ'])
    print('MANIFEST',manifest_path,'SHA',wav.sha(manifest_path.read_bytes()))
    return path

if __name__=='__main__': render()
