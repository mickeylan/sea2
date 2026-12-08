"""Publish exact retained daily inputs only; no original access. Runtime route bytes mutable."""
from pathlib import Path
import hashlib,struct
root=Path('Builds/PortEntryEvidence')
items=[('SleepRouteTable/routes.bin',12288,'3696e9efe64b803e833ad6fd847296bdbc8adb7942fab5f8f839a255346a6a63'),('SleepRouteCount/bd7e.bin',2,'58596e381936793351de4c3fe9fbe8845cca8dc2d5506216336f145f349e9145'),('SleepMovementBranches/ae30.bin',16,None),('PortDailyWeather/season03to08.bin',450,'0abb0a47218564d209a0e341343c59b177525035b64bc94f54ba7378b0b07880'),('PortDailyWeather/second.bin',450,'3ecad010f59f3909c4e52a053af4682a3dde0f2d2438f9a70c57f20c5f72653f')]
parts=[]
for name,n,sha in items:
 b=(root/name).read_bytes();assert len(b)==n
 if sha:assert hashlib.sha256(b).hexdigest()==sha
 else:assert struct.unpack('<8H',b)==(128,64,32,16,7,1537,520,1029)
 parts.append(b)
assert struct.unpack('<H',parts[1])[0]==622
bank=b'JPD1'+b''.join(parts)
p=Path('Assets/StreamingAssets/OriginalCity/john-port-daily-inputs.bytes')
if p.exists():assert p.read_bytes()==bank,'Never overwrite differing production bytes'
else:p.write_bytes(bank)
assert len(bank)==13210
print('PASS exact retained daily input publication13210B SHA='+hashlib.sha256(bank).hexdigest()+'; route mutable at runtime; NOT daily integration')
