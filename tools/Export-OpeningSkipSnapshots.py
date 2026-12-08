"""Source-backed cb0..11 poll -> Python cleanup fixtures for independent C# checks.

No OS input, original execution, saves or audio. Fresh local source validation;
not a runtime skip implementation or a full-opening poll coverage claim.
"""
import importlib.util
import json
from pathlib import Path
import OpeningSkipTiming as skip

spec=importlib.util.spec_from_file_location('polls',Path(__file__).with_name('Export-OpeningPollSlice.py'))
polls=importlib.util.module_from_spec(spec);spec.loader.exec_module(polls)

def export():
    code=skip.CODE.read_bytes();skip.validate_code(code);polls.validate(code)
    records=polls.render(True,True,True,True,True,True,True,11);assert polls.test_states(records)==11069
    fixtures=[]
    for record in records:
        if record['kind']!='poll-interval-begin':continue
        assert record['acceptedAl'] in ([13,32],[27])
        for al in record['acceptedAl']:
            snap=skip.PollSnapshot(record['helper'],al,record['irq'],record['f1'],record['phase'],bytes(record['palette']))
            expected=skip.cleanup(snap)
            assert expected['accepted'] and not expected['runtimeSkipComplete']
            fixtures.append(dict(helper=snap.helper,al=al,irq=snap.irq,countdown=snap.countdown,
                phase=snap.phase,palette=list(snap.palette),foregroundEndIRQ=expected['endIRQ'],
                finalPhase=expected['finalPhase'],finalCountdown=expected['finalCountdown'],
                fadeRequests=[e['irq'] for e in expected['events'] if e['operation']=='AH2']))
    assert len(fixtures)==3485 and {r['helper'] for r in fixtures}=={0x510d,0x5131,0x516d,0x51d5}
    old=[r for r in fixtures if r['al'] in (13,32)]
    assert len(old)==3434 and sum(r['irq']<8319 for r in old)==300
    assert old[0]['irq']==4225 and old[0]['foregroundEndIRQ']==4255
    assert sum(r['al']==27 for r in fixtures)==51
    out=Path('Builds/OriginalUiEvidence/opening-skip-source-snapshots.json')
    out.write_text(json.dumps(dict(scope='all1768 cb0..11 poll-begin snapshots,Enter Space and Escape',
        sourceSha256=skip.CODE_SHA,fixtures=fixtures,runtimeSkipComplete=False),indent=2)+'\n',encoding='utf-8')
    print('PASS source cleanup fixtures:1768authentic cb0..11 polls/3485snapshots(3434EnterSpace+51Escape);NOT runtime skip')
    return out
if __name__=='__main__':export()
