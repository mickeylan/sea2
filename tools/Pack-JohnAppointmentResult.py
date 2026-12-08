"""Publish only already-retained authenticated result fragments; never read originals."""
from pathlib import Path
import hashlib
for src,dst,sha in [('AppointmentResult/result.bytes','john-appointment-result.bytes','afb2b5a5ab5fba38ad04b51e41ba46f7cc01abe9b34c12ddc2009115529f1a1c'),('AppointmentResultNames/names.bytes','john-appointment-result-names.bytes','36405e70bea8780a4a7dbf67d781fad73df625e8a945fe54aa2885033492802c')]:
 b=(Path('Builds/PortEntryEvidence')/src).read_bytes();assert hashlib.sha256(b).hexdigest()==sha
 p=Path('Assets/StreamingAssets/OriginalCity')/dst
 if p.exists():assert p.read_bytes()==b,'Never overwrite differing production bytes'
 else:p.write_bytes(b)
 print('PASS exact retained publication '+dst+' SHA='+sha)
