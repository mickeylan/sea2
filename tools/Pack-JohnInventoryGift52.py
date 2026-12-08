"""Publish only the locally authenticated gift52 package; no original reads."""
from pathlib import Path
import hashlib
source=Path('Builds/PortEntryEvidence/InventoryGift52/gift52.bytes').read_bytes()
assert hashlib.sha256(source).hexdigest()=='bf3ba1334200357539e77a13b073e86bb54f9078b828b74c29751ce43d154630'
out=Path('Assets/StreamingAssets/OriginalCity/john-inventory-gift52.bytes')
if out.exists():assert out.read_bytes()==source,'Preserve differing existing production resource'
else:out.write_bytes(source)
assert out.read_bytes()==source
print('PASS exact local gift52 package published; differing existing bytes refused; no original reads')
