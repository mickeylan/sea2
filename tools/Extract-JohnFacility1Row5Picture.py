"""7701 source GRAPH1B only, independent local decoders; no original execution."""
from pathlib import Path
import struct,json,hashlib
from collections import Counter
from importlib.util import spec_from_file_location,module_from_spec
s=spec_from_file_location('projection','tools/Pack-JohnCrewHireProjection.py');m=module_from_spec(s);s.loader.exec_module(m)
out=Path('Builds/PortEntryEvidence/Facility1Row5Picture');assert not out.exists()
with Path('F:/test/DHH2/GRAPH.DAT').open('rb') as f:
 f.seek(0x1b*4);p=f.read(8);assert len(p)==8
 start,end=struct.unpack('>II',p);assert 0<start<end and end-start<200000
 f.seek(start);raw=f.read(end-start);assert len(raw)==end-start
first=m.decoder('tools/Pack-JohnFacilityEntrances.py','graph_decode',dict(struct=struct,require=m.need))
second=m.decoder('tools/Extract-OriginalBackground.py','decode_graph',dict(struct=struct,require=m.need,Counter=Counter))
w,h,pixels=first(raw);iw,ih,independent,stats=second(raw,'dictionary');assert (w,h,pixels)==(iw,ih,independent)
assert w<=640 and h<=400 and max(pixels)<16
out.mkdir();(out/'graph1b.bin').write_bytes(raw);(out/'indices.bin').write_bytes(pixels)
r=dict(id=27,offset=start,compressedBytes=len(raw),rawSha256=m.sha(raw),width=w,height=h,pixels=len(pixels),indicesSha256=m.sha(pixels),independentDecoder=stats)
(out/'manifest.json').write_text(json.dumps(r,indent=2)+'\n');print(json.dumps(r))
