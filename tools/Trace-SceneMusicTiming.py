"""Conditional first-FF IRQ schedule, not live scene timing or OPL/audio.
Requires Trace-SceneMusicStructure.py. Assumes zero phase/pending, initialized
remaining=1, enabled/nonbusy/zero-cost dispatch; sweeps BIOS countdown1..16.
Each channel stops at FIRST FF even if the original repeats. No PCM emitted.
"""
from pathlib import Path
import hashlib,json
import OpeningMusicTiming as timing
p=Path('Builds/SceneMusicStatic');source=json.loads((p/'structure-audit.json').read_text())
driver=Path('F:/test/DHH2/FMDRV.COM').read_bytes()
assert hashlib.sha256(driver).hexdigest()=='eec697595070ee6aae0fdd520e27e4e5849f5123584e1c3a99171f4b845418fe'
# Select-entry sets AL120 then CALL7FB; this is not an opening-only assumption.
assert driver[0x310-256:0x316-256].hex()=='b078e8e604f8'
tracks=[];checks=0
for track in source['tracks']:
 channels=[c for c in track['channels'] if not c.get('absent',False)]
 scenarios=[]
 for bios in range(1,17):
  result=timing.simulate([c['events'] for c in channels],bios_remaining=bios)
  for i,c in enumerate(channels):
   # Independent cumulative byte countdown oracle. Zero duration wraps to256.
   tick=1;expected=[]
   for event in c['events']:
    expected.append((tick,event['offset'],event['opcode']))
    if event['kind']=='note-token':tick+=event['duration'] or 256
   actual=[(e['tick'],e['offset'],e['opcode']) for e in result['trace'] if e['channel']==i and e['kind']!='gate-close']
   assert actual==expected
   assert result['channels'][i]['firstFF']['tick']==tick
   assert result['channels'][i]['notes']==c['notes'];checks+=1
  scenarios.append({k:v for k,v in result.items() if k!='trace'})
 tracks.append(dict(driver_resource_id=track['driver_resource_id'],scenarios=scenarios))
assert checks==304
report=dict(kind='CONDITIONAL-FIRST-FF-NOT-live-scene-NOT-audio',assumptions=__doc__,tracks=tracks,independent_channel_schedules=checks)
(p/'timing-audit.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print('PASS scene CONDITIONAL timing 5resources/80BIOSphase-scenarios/304independent-countdown-schedules; firstFFinstrumented/no repeat/OPL/PCM/live-scene claims')
