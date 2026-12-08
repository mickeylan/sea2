"""Render an EXPLICIT conditional helper-poll skip fixture through authentic OPL stop.

Not arbitrary OS-input support: caller supplies F1/palette at a normalized helper
poll. No CPU execution, saves, PCM gain/fade, copied PCM or AudioSource control.
Outputs are diagnostic, never promoted to the production audio manifest.
"""
import argparse
import struct
import json
from pathlib import Path
import wave
import OpeningMusicLifetime as lifetime
import OpeningMusicStream as stream
import OpeningSceneTiming as scene
import OpeningSkipTiming as skip
import importlib.util
spec=importlib.util.spec_from_file_location('scene_renderer',Path(__file__).with_name('Render-OpeningSceneWav.py'))
renderer=importlib.util.module_from_spec(spec);spec.loader.exec_module(renderer)
wav=renderer.wav

def render(irq, palette, countdown, phase, output, cb1_poll_index=None, cb4_poll_index=None, source_poll_index=None, poll_irq=None):
    allowed=(Path(__file__).resolve().parent.parent/'Builds/OpeningSkipValidation').resolve()
    output=output.resolve()
    if output==allowed or not output.is_relative_to(allowed):
        raise ValueError('diagnostic output must be a child of Builds/OpeningSkipValidation')
    if sum(x is not None for x in (cb1_poll_index,cb4_poll_index,source_poll_index))>1:
        raise ValueError('select only one source poll scope')
    if poll_irq is not None and source_poll_index is None:raise ValueError('poll IRQ requires full source poll scope')
    poll_origin=None;prior_controls=[];normalized_al=13
    selected_index=source_poll_index if source_poll_index is not None else cb4_poll_index if cb4_poll_index is not None else cb1_poll_index
    if selected_index is not None:
        spec=importlib.util.spec_from_file_location('poll_export',Path(__file__).with_name('Export-OpeningPollSlice.py'))
        poll=importlib.util.module_from_spec(spec);spec.loader.exec_module(poll)
        poll.validate(skip.CODE.read_bytes())
        records=poll.render(True,True,True,True,True,True,True,11) if source_poll_index is not None else poll.render(True,True,True,True,True,True,True) if cb4_poll_index is not None else poll.render(True,True,True,True)
        poll.test_states(records)
        eligible=[r for r in records if r['kind']=='poll-interval-begin' and (source_poll_index is not None or r.get('acceptedAl')==[13,32])]
        scope='source' if source_poll_index is not None else 'cb4' if cb4_poll_index is not None else 'cb1'
        if not 0<=selected_index<len(eligible):raise ValueError(scope+' Enter/Space poll index out of bounds')
        poll_origin=eligible[selected_index]
        irq,countdown,phase=poll_origin['irq'],poll_origin['f1'],poll_origin['phase']
        normalized_al=poll_origin['acceptedAl'][0]
        if poll_irq is not None:
            end=next(r for r in records[poll_origin['order']+1:] if r['kind']=='poll-interval-end')
            if not irq<=poll_irq<=end['irq']:raise ValueError('IRQ outside selected source poll interval')
            timer=scene.Countdown(countdown,phase);timer.irq(poll_irq-irq)
            irq,countdown,phase=poll_irq,timer.value,timer.phase
        for r in records[:poll_origin['order']]:
            if r['kind']=='music-repeat-disable':prior_controls.append((r['irq'],'repeat',0))
            elif r['kind']=='music-fade-request':prior_controls.append((r['irq'],'fade',r['duration']))
    if source_poll_index is None and not 0<irq<47006:raise ValueError('fixture IRQ must precede normal repeat-disable')
    skip.validate_code(skip.CODE.read_bytes())
    opening,driver=renderer.source_check(Path('F:/test/DHH2'))
    snap=skip.PollSnapshot(poll_origin['helper'] if poll_origin else 0x510d,normalized_al,irq,countdown,phase,
                          bytes(poll_origin['palette']) if poll_origin else scene.PALETTES[palette])
    cleanup=skip.cleanup(snap)
    controls=prior_controls+[(e['irq'],'fade',e['value']) for e in cleanup['events'] if e['operation']=='AH2']
    # Parse the fixed original bytes afresh, not a historical report's event list.
    embedded=renderer.repeat.prior.embedded
    segment=opening[0x93a0:0xa2b0]
    words=struct.unpack_from('<5H',segment,2)
    assert words==(0x390,0x687,0xb70,0xd23,0)
    starts=[2+x for x in words[:4]];events=[]
    for index,(start,upper) in enumerate(zip(starts,starts[1:]+[len(segment)])):
        parsed=embedded.model.walk(segment,start,upper)
        assert (parsed.notes,len(parsed.events),parsed.end_offset,parsed.repeat_pointer,parsed.event_sha256)==embedded.EXPECTED[index]
        embedded.linear_crosscheck(segment,start,parsed.end_offset,parsed.events)
        events.append(parsed.events)
    targets=sorted({e['relative_target'] for es in events for e in es if 'relative_target' in e})
    assert targets==[12,122,144,166,276,320,386,430,826,870]
    patches={p:segment[p:p+22] for p in targets}
    def simulate(cs):
        return lifetime.simulate(events,patches,renderer.repeat.prior.inputs(),
            stream.QueueClock(stream.tempo_increment(120),0,0,0,0,1),0,893,cs,(0,)*5,(0,)*5,0,0,0)
    result=simulate(controls)
    normal=scene.render_timeline().events
    baseline=simulate([(normal['disable'],'repeat',0),(normal['fade40'],'fade',40),(normal['fade20'],'fade',20)])
    # Controls apply after the named IRQ service: that service itself is unchanged.
    prefix=[w for w in baseline['writes'] if w['irq']<=irq]
    assert [w for w in result['writes'] if w['irq']<=irq]==prefix
    assert result['stopIRQ']>irq and len(result['writes'])>len(prefix)
    stop_writes=result['writes'][-43:]
    _,expected=lifetime.stop_requests(renderer.repeat.prior.inputs(),0)
    assert [(w['channel'],w['register'],w['value']) for w in stop_writes]==list(expected)
    assert len({w['irq'] for w in stop_writes})==1
    assert stop_writes[0]['irq']==result['stopIRQ']
    # Stop can precede the second foreground request. Do not pretend simulate
    # continued servicing a stopped driver or that every control was consumed.
    pending=[c for c in controls if c[0]>result['stopIRQ']]
    requests=wav.startup_requests(driver)+[(wav.ceil_div(w['irq']*512,3),w['register'],w['value']) for w in result['writes']]
    frames=wav.ceil_div(result['stopIRQ']*512,3)+8192
    output.mkdir(parents=True,exist_ok=True)
    seq=output/'skip.seq';pcm=output/'skip.native.pcm'
    seq.write_bytes(wav.encode(frames,requests))
    executable=Path('Builds/AudioTools/Sea2OplRender.exe').resolve()
    wav.run([executable,seq,pcm]);native=wav.pcm_array(pcm.read_bytes())
    assert len(native)==frames and not any(native[-4096:])
    last=max(i for i,v in enumerate(native) if v)
    count=((last+1)*72*wav.SAMPLE_RATE)//wav.OPL_HZ+1
    raw=wav.resample(native,count);samples=wav.pcm_array(raw)
    while samples and samples[-1]==0:samples.pop()
    raw=raw[:len(samples)*2]
    path=output/'opening-skip-conditional-ym3812.wav'
    with wave.open(str(path),'wb') as writer:
        writer.setparams((1,2,48000,len(samples),'NONE','not compressed'));writer.writeframes(raw)
    # Already delivered full WAV remains unchanged, and all samples well before
    # control (minus2 interpolation samples) must be byte-exact, not PCM reused.
    old=Path('Builds/OpeningAudio/opening-scene-lifetime-conditional-ym3812.wav')
    assert wav.sha(old.read_bytes())=='aa5070a99366caf5c614ba80a5c6b6c478fb47bebf48dfffd64c9235527a840b'
    with wave.open(str(old),'rb') as reader:oldraw=reader.readframes(reader.getnframes())
    before=max(0,int(irq*4096/1193182*48000)-2)*2
    assert raw[:before]==oldraw[:before]
    replay=output/'skip.replay.pcm';wav.run([executable,seq,replay]);assert pcm.read_bytes()==replay.read_bytes()
    metrics=wav.inspect_wav(path,len(samples))
    trace={k:v for k,v in result.items() if k not in ('channels','clock','fade')}
    (output/'skip-registers.json').write_text(json.dumps(trace,indent=2)+'\n',encoding='utf-8')
    manifest=dict(kind='explicit-helper-poll-skip-fixture-NOT-runtime-input',
        snapshot=dict(helper=format(snap.helper,'x'),al=normalized_al,irq=irq,countdown=countdown,phase=phase,
                      palette=list(snap.palette) if poll_origin else palette),
        sourcePollRecord=poll_origin,priorSourceControls=prior_controls,
        conditionalForegroundEndIRQ=cleanup['endIRQ'],requestedControls=controls,
        servicedControls=result['controls'],controlsAfterInternalStop=pending,stopIRQ=result['stopIRQ'],
        unchangedPrefixRequests=len(prefix),unchangedPrefixPCMBytes=before,stopRequests=43,
        registerRequests=len(requests),wav=metrics,conditions=list(skip.CONDITIONS)+[
            'fresh diagnostic music phase/globaltick0/seed893/nullcallback/nullpercussion',
            'all baseline music state is simulated from IRQ0; never reset at skip',
            'no external teardown before internal stop; opaque foreground calls remain conditional'],
        verification=['precontrol requests exact','precontrol PCM exact','43 source stop writes exact',
            'full native replay exact','last4096 native samples zero','old fullWAV SHA unchanged'],
        runtimeSkipComplete=False)
    (output/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
    print('PASS conditional skip OPL fixture:IRQ%d->stop%d/%dsource-stop-writes/%dprecontrolPCMbytes exact/%dframes;NOT runtime skip'%(irq,result['stopIRQ'],43,before,len(samples)))
    return manifest
if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--irq',type=int,default=3000)
    p.add_argument('--palette',type=lambda x:int(x,16),default=0xf6)
    p.add_argument('--countdown',type=int,default=0)
    p.add_argument('--phase',type=int,default=0)
    p.add_argument('--output',type=Path,default=Path('Builds/OpeningSkipValidation/irq3000'))
    p.add_argument('--cb1-poll-index',type=int,help='source-authenticated zero-based cb1 Enter/Space poll BEGIN, overrides explicit snapshot')
    p.add_argument('--cb4-poll-index',type=int,help='source-authenticated zero-based cb1..4 Enter/Space poll BEGIN, includes5131')
    p.add_argument('--source-poll-index',type=int,help='all1768 source intervals,includingEscape;retains prior music controls')
    p.add_argument('--poll-irq',type=int,help='absolute IRQ inside selected source interval,including endpoints')
    a=p.parse_args();render(a.irq,a.palette,a.countdown,a.phase,a.output,a.cb1_poll_index,a.cb4_poll_index,a.source_poll_index,a.poll_irq)
