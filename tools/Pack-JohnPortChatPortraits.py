"""Pack ONLY already-authorized local44/96 portrait outputs; no originals read."""
from pathlib import Path
import hashlib
import struct

root = Path('Builds/PortEntryEvidence')
items = [(85, 'ChatFace44/portrait44.indices', 'c567983246ef4e5567e6e7fc3ac15f29671deb479679c67d0b721054c9947bfe'),
         (96, 'ChatFace96Corrected/actor96.indices', '44f9654cc67fe8b2c32f8ca1ad08415584af80e5461c608c95d6daf02d40147e')]
bank = bytearray(b'S2CHATF1')
for actor, path, identity in items:
    pixels = (root / path).read_bytes()
    assert len(pixels) == 5120 and max(pixels) <= 7
    assert hashlib.sha256(pixels).hexdigest() == identity
    bank += struct.pack('<H', actor) + pixels
out = Path('Assets/StreamingAssets/OriginalCity/john-port-chat-portraits.bytes')
assert len(bank) == 10252
out.write_bytes(bank)
assert out.read_bytes() == bank
print('PASS two bounded port chat portraits/10252B/SHA=' + hashlib.sha256(bank).hexdigest() + '; local inputs ONLY, no runtime conversation acceptance')
