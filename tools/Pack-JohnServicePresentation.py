"""Publish only authenticated required row4 supplement/header from retained local evidence."""
from pathlib import Path
import hashlib
root=Path('Builds/PortEntryEvidence');dest=Path('Assets/StreamingAssets/OriginalCity')
for source,name,sha in [('ServicePresentation/message138.bytes','john-service-message138.bytes','2304dbf54c7864d50a03601185461b09ecee0a6818a0d3c7b922271c81273199'),('ServiceHeader/header8b6a.bin','john-service-header.bytes','859329501d8f83ec3e3dd9da1e3ef62d4e3f35de7c50f21f2408b9fdff05a58c')]:
 raw=(root/source).read_bytes();assert hashlib.sha256(raw).hexdigest()==sha
 target=dest/name
 if target.exists():assert target.read_bytes()==raw,'Refuse different existing production bytes'
 else:target.write_bytes(raw)
 assert target.read_bytes()==raw
print('PASS row4 message138/header production exact2identities; no original reads; resource publication NOT connected business')
