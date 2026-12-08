"""Bounded first-pass D2 melodic structural audit; NOT timing/OPL/PCM/audio."""
from pathlib import Path
import hashlib,json,struct
import OpeningMusicStructure as model
root=Path('F:/test/DHH2');data=(root/'D2.MML').read_bytes();driver=(root/'FMDRV.COM').read_bytes()
assert hashlib.sha256(data).hexdigest()=='dbf29098e4b5c0e3130a8ce367465b20e8d370247b565e4c0752148078403dae'
assert hashlib.sha256(driver).hexdigest()=='eec697595070ee6aae0fdd520e27e4e5849f5123584e1c3a99171f4b845418fe'
assert struct.unpack_from('<21H',driver,0xa44)==model.HANDLERS
assert driver[0xa9c:0xaba].hex()=='2bdb3cd07210433cdf760b433ced76064302d880ebeed1e3ff97440b0bf6'
assert driver[0x2a2-256:0x2aa-256].hex()=='8ad880eb017301c3'
# Scan only the22 directory entries addressed by MAIN's observed mapping maximum.
# A next known stream start is a conservative read bound, not proof of asset size.
starts=[];records={}
for resource in range(1,23):
 entry=(resource-1)*10;words=struct.unpack_from('<5H',data,entry)
 offsets=[entry+x if x else None for x in words]
 assert all(x is None or 220<=x<len(data) for x in offsets)
 starts.extend(x for x in offsets if x is not None);records[resource]=offsets
starts=sorted(set(starts));out=Path('Builds/SceneMusicStatic');out.mkdir(parents=True,exist_ok=True)
tracks=[]
note_golden={18:[46,27,36,47],2:[113,77,76,38],11:[88,40,89,190],16:[192,117,109,0],20:[144,141,153,60]}
patch_golden={18:[660,726,946],2:[572],11:[418,572,594,638],16:[440],20:[308,506,638,726]}
negative_truncations=0
for resource in [18,2,11,16,20]:
 offsets=records[resource];assert offsets[4] is None,'Percussion structural parser not covered'
 channels=[]
 for index,start in enumerate(offsets[:4]):
  if start is None:
   channels.append(dict(channel=index,absent=True));continue
  upper=next((x for x in starts if x>start),len(data))
  result=model.walk(data,start,upper)
  assert result.notes==note_golden[resource][index]
  assert result.end_offset<=upper and data[result.end_offset-1]==255
  try:
   model.walk(data,start,result.end_offset-1)
  except ValueError:
   negative_truncations+=1
  else:
   raise AssertionError('Missing terminalFF was silently accepted')
  controls=sorted(set(e['opcode'] for e in result.events if e['kind']=='control'))
  assert set(controls)<=set([0xf0,0xf2,0xf4,0xf8,0xfe,0xff]),'New control needs review' 
  channels.append(dict(channel=index,start=start,engineering_upper=upper,end=result.end_offset,notes=result.notes,event_count=len(result.events),event_sha256=result.event_sha256,repeat_pointer=result.repeat_pointer,successor_if_enabled=result.successor_if_enabled,controls=controls,events=result.events))
 tracks.append(dict(driver_resource_id=resource,channels=channels))
for track in tracks:
 targets=sorted(set(e['relative_target'] for c in track['channels'] for e in c.get('events',[]) if 'relative_target' in e))
 assert targets==patch_golden[track['driver_resource_id']]
 track['patch_metadata']=[dict(offset=at,raw22=data[at:at+22].hex(),sha256=hashlib.sha256(data[at:at+22]).hexdigest()) for at in targets]
assert negative_truncations==19
report=dict(negative_truncations=negative_truncations,kind='STRUCTURE-ONLY-first-pass-NOT-audio',source_sha256=hashlib.sha256(data).hexdigest(),tracks=tracks)
(out/'structure-audit.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print('PASS D2structure 5resources/'+str(sum(not c.get('absent',False) for t in tracks for c in t['channels']))+'melodicstreams/'+str(sum(c.get('notes',0) for t in tracks for c in t['channels']))+'note-tokens/firstFFclosed/boundednextstream; NO timing/patch/OPL/audio claims')
