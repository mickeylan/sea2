"""Bounded source interpreter proof for the supported initial entrances only.
No original resource access, no runtime-state injection or general VM claim.
"""
from pathlib import Path
import hashlib

ROOT = Path('Builds/PortEntryEvidence')
SEGMENTS = [
    (Path('Builds/OrdinarySlot1GateEvidence/john-slot1-full.bin'), 0x296, '2a5b8c960638b81160e7d0b1de6447ac8ff36218e9d4fd1e395b7ef72a6ebea9'),
    (ROOT/'SNR1-DAT-entrance-0x3fe.bin', 0x3fe, 'dbc4f9121763c54c0ffcaa5ebc8d7fd1f17308f61c4267078b0fe440399ea070'),
    (ROOT/'SNR1-slot10-414-591.bin', 0x414, 'c2c9ef760f65477a23708eae20edaba27aa441b429a29eaae0c82f362803dbaf'),
    (ROOT/'SNR1-DAT-entrances-591-5f0.bin', 0x591, '2abe40dd3650f315fd822c26d3e84c0f166dbd871ef6e4c428a94d1245fa9d18'),
    (ROOT/'SNR1-slot9-7ae-7f9.bin', 0x7ae, '2bf320b0f0ae469d8e90c20dbfbab209800c8fb018ef26ff7a408f406d7452b6'),
]
code = {}
for path, base, sha in SEGMENTS:
    raw = path.read_bytes()
    assert hashlib.sha256(raw).hexdigest() == sha, path
    code.update((base+i, value) for i,value in enumerate(raw))
assert (ROOT/'SNR1-slot3-initial-terminal77a.bin').read_bytes() == b'\xf2'
code[0x77a] = 0xf2


def run(entry, flags):
    pc = entry
    trace = []
    msg = None
    result = 1
    for _ in range(128):
        op = code[pc]
        pc += 1
        if op in (0xac, 0xad):
            bit = code[pc]
            target = (code[pc+1]*256+code[pc+2])+0x32
            pc += 3
            test = bool(flags & (1 << bit))
            if test == (op == 0xac):
                pc = target
        elif op == 0x2c:
            bit, value = code[pc], code[pc+1]
            pc += 2
            assert value in (0,1)
            flags = (flags & ~(1 << bit)) | (value << bit)
        elif op in (0xc0, 0xca):
            trace.append((op,code[pc]))
            pc += 1
        elif op in (0xcc, 0xc8):
            value = code[pc]*256+code[pc+1]
            pc += 2
            if op == 0xc8:
                msg = value
            trace.append((op,value))
        elif op == 0xc7:
            trace.append(('wait',msg,flags))
        elif op == 0xc4:
            trace.append(('close',))
        elif op == 0x0c:
            assert code[pc] == 63 and code[pc+1] == 0 and code[pc+2] == 1
            trace.append(('V63',1))
            pc += 3
        elif op == 0xf8:
            result = 0
        elif op == 0xf2:
            return trace,flags,result
        else:
            raise AssertionError('Unclosed source opcode %02X at%X' % (op,pc-1))
    raise AssertionError('Bounded script budget')


count = 0
for entry in (0x296,0x3fe,0x414,0x591,0x5d6,0x7ae):
    for low in (0,0x10):
        a,af,ar = run(entry,low)
        b,bf,br = run(entry,low|0x80)
        # Slot10 intentionally observes7: first5A..5E versus repeat59.
        if entry == 0x414:
            assert [x[1] for x in a if x[0]==0xc8] == list(range(0x5a,0x5f))
            assert [x[1] for x in b if x[0]==0xc8] == [0x59]
            assert all(x[2] & 0x80 == 0 for x in a if x[0]=='wait')
            assert af == bf == low|0x80 and ar == br == 0
        else:
            assert [(x[:2] if x[0]=='wait' else x) for x in a] == [(x[:2] if x[0]=='wait' else x) for x in b]
            # Facility3 branches directly to77A/F2 with initial AX1;
            # it has NO F8 on this path, unlike the other initial entries.
            assert af|0x80 == bf and ar == br == (1 if entry == 0x5d6 else 0)
        count += 1
for flags in (0x2b,0x3b,0xab,0xbb):
    trace,after,result = run(0x3fe,flags)
    assert [x[1] for x in trace if x[0]==0xc8] == [0x58]
    assert after == flags and result == 0
    count += 1
print('PASS initial flag7 source16 paired/routes: facilities1/2/3/5/9 ignore80 on supported initial00/10; slot10 first5A..5E sets80 onlyafterlastwait/repeat59; postship5 retains2B/3B/AB/BB; actual BE branch+0x32/F8thenF2; bounded evidence not fullVM/Player')
