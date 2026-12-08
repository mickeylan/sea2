"""Required entry5 is2B BD7E route count, not full archive export."""
from pathlib import Path
import struct,json,hashlib,importlib.util
root=Path('Builds/PortEntryEvidence');out=root/'SleepRouteCount';assert not out.exists()
a,n,at=struct.unpack('>III',(root/'SleepRouteCountHeader/entry5.bin').read_bytes());assert (a,n,at)==(3,2,27141)
with Path('F:/test/DHH2/DATA1.LZW').open('rb') as f:f.seek(at);b=f.read(a)
assert len(b)==3
spec=importlib.util.spec_from_file_location('codec',Path(__file__).with_name('Export-OriginalPorts.py'));codec=importlib.util.module_from_spec(spec);spec.loader.exec_module(codec);value=codec.decode(b,n,(root/'SleepRouteHeader/dictionary.bin').read_bytes());count=struct.unpack('<H',value)[0];assert 0<count<=768
out.mkdir();(out/'bd7e.bin').write_bytes(value);(out/'manifest.json').write_text(json.dumps(dict(entry=5,compressed=3,decoded=2,offset=at,count=count,payloadSHA=hashlib.sha256(b).hexdigest(),decodedSHA=hashlib.sha256(value).hexdigest()),indent=2)+'\n');print('PASS requiredentry5 threecompressedbytes→BD7E='+str(count)+'; no unrelated records/save execution')
