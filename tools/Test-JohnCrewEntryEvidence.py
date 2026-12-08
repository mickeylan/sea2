"""Local bounded crew-entry proof only; no original/resource/save access."""
from pathlib import Path
import hashlib
import struct

P = Path('Builds/PortEntryEvidence')
CASES = {
    'crew-menu-af8c': (24, '6f1b92d51d8e98896fc0e1f93752bf444b79f7e96459b2f55baa8afe36ba6908'),
    'crew-entry-2591f': (251, 'dba38ecf9709aae0acc5f22dad45a9c29ff6b257430b0b56a23b543d51b1555c'),
    'crew-admission-25485': (1178, '763e563fa84986f9eb783cb60fbbf9b475d7f5fd8b8407cb1c67e2e83984583b'),
    'crew-capacity-25425': (96, '5bb4616a228926982ea3fa101760743a54ee924d9b7973cc9bce4bb9bb692baa'),
    'crew-table7-10ee': (10, '1e53dd756c8eb664ecf80b797a28d24a4803f7a3ba820bb164f544953d087245'),
    'crew-table7-a1f4': (4, 'dae97088dbf164e723852b967f37e73ef2562e10a2e4e4919dfa8120ce69997b'),
    'crew-table7-row4cbc': (101, '29902be12fa3db47b6c4fd2e6fb4145dfa80a6e0599880892226b3dd04350e43'),
    'crew-format-helper4d5f': (23, '9c91596ac88f10bda90b6c3c78095a7a27a1497f3e86d8e1e42bc452e879bf68'),
}
files = {}
checks = 0
for name, (length, digest) in CASES.items():
    raw = (P / (name + '.bin')).read_bytes()
    assert len(raw) == length, name + ' length'
    assert hashlib.sha256(raw).hexdigest() == digest, name + ' hash'
    files[name] = raw
    checks += 2
for row, image in enumerate((0x2591F, 0x259CE, 0x25F16, 0x268FF, 0x27337, 0x27491)):
    ip, cs = struct.unpack_from('<HH', files['crew-menu-af8c'], row * 4)
    assert cs == 0x1FD9 and 16 * cs + ip == image
    checks += 1
entry = files['crew-entry-2591f']
admission = files['crew-admission-25485']
capacity = files['crew-capacity-25425']
for start, end in ((0x5B8F, 0x5C3E), (0x5C3E, 0x5C8A)):
    assert entry[start - 0x5B8F:start - 0x5B8F + 3] == bytes.fromhex('558bec')
    assert entry[end - 0x5B8F - 1] == 0xCB
    checks += 2
for start, end in ((0x56F5, 0x5785), (0x57D8, 0x595B), (0x595B, 0x5A46), (0x5A46, 0x5B8F)):
    assert admission[start - 0x56F5:start - 0x56F5 + 3] == bytes.fromhex('558bec')
    assert admission[end - 0x56F5 - 1] == 0xCB
    checks += 2
assert capacity[:3] == bytes.fromhex('558bec') and capacity[-1] == 0xCB
# Near calls have original16-bit IP bases, not image addresses.
for ip, target in ((0x5B9B, 0x56F5), (0x5BA6, 0x57D8), (0x5BB3, 0x5A46)):
    at = ip - 0x5B8F
    assert entry[at] == 0xE8 and (ip + 3 + struct.unpack_from('<h', entry, at + 1)[0]) & 0xFFFF == target
    checks += 1
for ip, raw in ((0x56B9, '8a450824303c10'), (0x56CC, '8b47122b05'),
                (0x56DA, '0bc07405c746fc0100')):
    b = bytes.fromhex(raw)
    assert capacity[ip - 0x5695:ip - 0x5695 + len(b)] == b
    checks += 1
for ip, ident in ((0x5716, 0x1D), (0x5741, 0x1E), (0x5752, 0x1F),
                  (0x5766, 0x20), (0x585C, 0x21), (0x587D, 0x79),
                  (0x588A, 0x7A), (0x58FA, 0x22), (0x5907, 0x7C),
                  (0x5913, 0x7D), (0x593F, 0x7B), (0x5A86, 0x23),
                  (0x5AEE, 0x359), (0x5B30, 0x35A)):
    assert admission[ip - 0x56F5:ip - 0x56F5 + 3] == b'\xb8' + struct.pack('<H', ident)
    checks += 1
assert admission[0x5AA1 - 0x56F5:0x5AA1 - 0x56F5 + 3] == bytes.fromhex('b88700')
assert struct.unpack('<5H', files['crew-table7-10ee']) == (50, 112, 26, 10, 0)
assert struct.unpack('<HH', files['crew-table7-a1f4']) == (0x4CBC, 0xFEA)
row = files['crew-table7-row4cbc']
assert row[:3] == bytes.fromhex('558bec') and row[-1] == 0xCB
for ip, raw in ((0x4CCC, '031ed4c283c32b'), (0x4CFF, '837efe11'),
                (0x4D05, 'ff75128b5efcff37b8bda1'), (0x4D19, 'b81a00')):
    b = bytes.fromhex(raw)
    assert row[ip - 0x4CBC:ip - 0x4CBC + len(b)] == b
    checks += 1
print('PASS crew bounded source', checks + 5,
      'hash/length/AF8C6targets/complete4owners+2entries/call-targets/capacity-nonzero/14actualMSGrefs/AX87/type7-config-pointer-row-name17-crew-capacity26; NOT connected UI or Player')
