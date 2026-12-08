"""Bounded driver control composition; no CPU execution or guessed scene timings.

Caller supplies explicit IRQ controls and snapshots. Reuses validated observed
FF->FE score subset. AH2 affects driver levels, NEVER PCM gain. Null callback,
null percussion stream and explicit percussion globals are mandatory conditions.
"""
from dataclasses import replace
import OpeningMusicStream as stream
from OpeningMusicFade import FadeState, request, step, percussion_volume
from OpeningMusicSecondary import secondary_step


def stop_requests(channels, rhythm_control):
    """833 -> four6AE then6F0, exact request order; no fabricated silence."""
    stream.byte(rhythm_control)
    updated, writes = list(channels), []
    for ch in range(4):
        c = channels[ch]
        s = c.secondary
        slot = (0, 1, 2, 8)[ch]
        writes.extend((ch, a, v) for a, v in (
            (0xa0+ch, 0), (0xb0+ch, 0), (0x80+slot, 15),
            (0x83+slot, 15), (0x40+slot, 63), (0x43+slot, 63)))
        updated[ch] = replace(c, secondary=replace(s, flags=s.flags & 31,
                              aux=s.aux & 191, pitch_cache=0, level_cache=(63,63)))
    writes.append((4, 0xbd, (rhythm_control & 224) | 32))
    for ch in range(6,9):
        writes.extend(((4,0xa0+ch,0),(4,0xb0+ch,0)))
    for slot in range(16,19):
        writes.extend(((4,0x80+slot,15),(4,0x83+slot,15)))
    for slot in range(16,19):
        writes.extend(((4,0x40+slot,63),(4,0x43+slot,63)))
    return tuple(updated), tuple(writes)


def simulate(events, patches, channels, clock, global_tick, shared_seed,
             controls, percussion_levels, percussion_counters,
             percussion_volume_byte, percussion_offset, rhythm_control,
             irq_limit=60000):
    """Controls apply AFTER IRQ service (foreground regains control).

    controls: ordered (irq,'repeat',0/1) or (irq,'fade',nonzero byte).
    Stop returns immediately after authentic833/858(nullcallback)/124c. In this
    observed opening lifetime fade must stop before disabled FF: reject instead
    of inventing general end/callback semantics. No arbitrary cut fallback.
    """
    controls=tuple(controls)
    if (not controls or any(not 0<=q<=irq_limit or op not in ('repeat','fade')
                           for q,op,v in controls) or
            list(controls)!=sorted(controls,key=lambda x:x[0])):
        raise ValueError('ordered bounded explicit controls required')
    for _,op,v in controls:
        if (op=='repeat' and v not in (0,1)) or (op=='fade' and not 1<=v<=255):
            raise ValueError('unsupported control operand')
    # Validate the exact accepted repeat grammar before running any controls.
    stream.simulate_repeat_once(events,patches,channels,clock,global_tick,shared_seed,0)
    targets=tuple(next(i+1 for i,e in enumerate(es) if e['opcode']==254) for es in events)
    trace=[]; consumed=[]; services=[]; control_log=[]
    fade=FadeState(); repeat=1; ci=0; p=s=0
    while clock.irq<irq_limit:
        # IRQ0 foreground controls, if supplied.
        while ci<len(controls) and controls[ci][0]==clock.irq:
            q,op,v=controls[ci]; ci+=1
            if op=='repeat': repeat=v
            else: fade=request(fade,v)  # ALSO5d9=0: required null callback below.
            control_log.append({'irq':q,'control':op,'value':v,'fade':fade.__dict__})
        clock,service=stream.accumulate_irq(clock)
        if not service: continue
        for phase in stream.drain_order(clock.music_pending,clock.secondary_pending):
            stopped=False
            if phase=='primary':
                p+=1
                if not repeat and any(c.remaining==1 and c.cursor<len(es) and es[c.cursor]['opcode']==255
                                      for c,es in zip(channels[:4],events)):
                    raise ValueError('disabled FF reached before fade stop; general end not modeled')
                channels,writes,tokens,tempos=stream.primary_step(channels,events,patches,fade.volume,targets)
                consumed.extend({'irq':clock.irq,'tick':p,'channel':ch,'offset':off,'opcode':op}
                                for ch,off,op in tokens)
                for tempo in tempos:
                    inc=stream.tempo_increment(tempo)
                    if inc is not None: clock=replace(clock,increment=inc,music_phase=0)
            else:
                s+=1; f=step(fade); fade=f.state; writes=()
                if f.stop_requested:
                    channels,writes=stop_requests(channels,rhythm_control)
                    #833 clears5d7/5d2/5d5;858 with null488 returnsAL=5d9=0,
                    #does not call2a2.124c increments globaltick, skipsmodulation.
                    fade=replace(fade,duration=0,volume=0)
                    global_tick=(global_tick+1)&65535; stopped=True
                else:
                    if f.volume_changed:
                        changed=list(channels); volume_writes=[]
                        for ch in range(4):
                            changed[ch],local=stream.apply_volume(channels[ch],channels[ch].volume,ch,fade.volume)
                            volume_writes.extend((ch,a,v) for a,v in local)
                        channels=tuple(changed)
                        volume_writes.extend((4,a,v) for a,v in percussion_volume(
                            percussion_volume_byte,percussion_offset,fade.volume,percussion_levels,percussion_counters))
                        writes=tuple(volume_writes)
                    r=secondary_step(tuple(c.secondary for c in channels),global_tick,shared_seed)
                    channels=tuple(replace(c,secondary=sc) for c,sc in zip(channels,r.channels))
                    global_tick,shared_seed=r.global_tick,r.shared_seed
                    writes+=r.writes
            services.append({'irq':clock.irq,'phase':phase,'primaryTick':p,'secondaryTick':s,'writes':len(writes)})
            trace.extend({'irq':clock.irq,'phase':phase,'primaryTick':p,'secondaryTick':s,
                          'channel':ch,'register':a,'value':v} for ch,a,v in writes)
            if stopped:
                return {'writes':trace,'services':services,'consumed':consumed,'controls':control_log,
                        'stopIRQ':clock.irq,'clock':clock,'channels':channels,'globalTick':global_tick,
                        'sharedSeed':shared_seed,'fade':fade}
        clock=replace(clock,music_pending=0,secondary_pending=0)
    raise ValueError('IRQ bound exhausted without authentic fade stop')


def self_test():
    base=stream.StreamChannel(stream.SecondaryChannel(),0,0,0,255,1,0,0)
    channels,writes=stop_requests((base,)*6,0)
    assert len(writes)==43
    assert tuple((a,v) for _,a,v in writes[:6])==((0xa0,0),(0xb0,0),(0x80,15),(0x83,15),(0x40,63),(0x43,63))
    assert writes[24]==(4,0xbd,32) and writes[-1]==(4,0x55,63)
    assert all(c.secondary.pitch_cache==0 for c in channels[:4])
    #AH2 must retain phase/progress/volume on cleanup duration change.
    f=FadeState(40,3,21,70); assert request(f,20)==FadeState(20,3,21,70)
    assert step(request(f,20)).stop_requested
    print('PASS lifetime stop/control:43ordered requests;4melodic resets;AH2 retainedstate stop')

if __name__=='__main__': self_test()
