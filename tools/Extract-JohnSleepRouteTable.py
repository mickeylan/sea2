"""Only DATA1 entry4 (C96 original route owner), not unrelated archive records."""
from pathlib import Path
import hashlib,json,struct,importlib.util
header=Path('Builds/PortEntryEvidence/SleepRouteHeader');out=Path('Builds/PortEntryEvidence/SleepRouteTable');assert not out.exists()
a,size,at=struct.unpack('>III',(header/'entry4.bin').read_bytes());assert (a,size,at)==(8977,12288,18164)
with Path('F:/test/DHH2/DATA1.LZW').open('rb') as f:f.seek(at);payload=f.read(a)
assert len(payload)==a
spec=importlib.util.spec_from_file_location('codec',Path(__file__).with_name('Export-OriginalPorts.py'));codec=importlib.util.module_from_spec(spec);spec.loader.exec_module(codec)
# Existing port codec already admits12288B (portrait codec intentionally caps1920).
assert codec.decode(bytes([0]),1,bytes(range(256)))==bytes([0])
decoded=codec.decode(payload,size,(header/'dictionary.bin').read_bytes());assert len(decoded)==12288
out.mkdir();(out/'routes.bin').write_bytes(decoded);(out/'manifest.json').write_text(json.dumps(dict(archive='DATA1.LZW',entry=4,offset=at,bytes=a,decoded=size,payloadSHA=hashlib.sha256(payload).hexdigest(),decodedSHA=hashlib.sha256(decoded).hexdigest(),source='MAIN6819..6827 C96/FEA4432 route dereference'),indent=2)+'\n')
print('PASS required route-owner entry4 only8977B→12288B/existing30720-bound-LS11codec/SHA='+hashlib.sha256(decoded).hexdigest()+'; no unrelated archive records/save/execution')
