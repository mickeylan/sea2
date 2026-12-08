"""Local-only bounded source seals for MENU0F row2; never reads originals.
Not an x86 execution oracle, rendered business, or normal Player certification.
"""
from pathlib import Path
import hashlib

ROOT = Path('Builds/PortEntryEvidence')
WINDOWS = (
    ('crew-row2-25f16', 0x6186, 234, '10160fb07651cec85221d1cfd2721acd011ffe9af711dbd758c3b5acb6a98508'),
    ('crew-row2-event6009', 0x6009, 381, 'd3bc9d4cc3855598384f444cda404dc51d85d170f5be6e74651f382ccbc277c9'),
    ('crew-row2-downstream5d09', 0x5d09, 768, '7f80b4e29fa7d74847f2c236b83bc84cf4b18eeb0cb450c3d95bf4051e84dbd8'),
    ('crew-row2-porthint5c8a', 0x5c8a, 127, '4054c98577760729d20616835e3f0175e8b357b0d62e79d110d842c1fbc74fe2'),
)
checks = 0

def require(value, message):
    global checks
    checks += 1
    assert value, message


def main():
    source = {}
    for name, address, length, sha in WINDOWS:
        raw = (ROOT / (name + '.bin')).read_bytes()
        require(len(raw) == length, name + ' exact extent')
        require(hashlib.sha256(raw).hexdigest() == sha, name + ' identity')
        require(raw[:3] == bytes.fromhex('558bec'), name + ' aligned prologue')
        require(raw[-1] == 0xcb, name + ' ends complete RETF')
        source[address] = raw

    def at(base, ip, expected):
        want = bytes.fromhex(expected)
        require(source[base][ip-base:ip-base+len(want)] == want, hex(ip) + ' source opcode')

    # Row2 is regional drink purchase, NOT crew dismissal. MSG13 arguments
    # are regional drink-name pointer and unit-price, then numeric592A.
    at(0x6186, 0x619d, '8a87be07')
    at(0x6186, 0x61b8, 'ffb7a207b8130050')
    at(0x6186, 0x61d6, '9aee370000')  # signed32 remainder37EE, not division
    at(0x6186, 0x6203, '99f7f9')      # signed quantity-price IDIV
    at(0x6186, 0x6208, 'b832009a7c4d0000')
    at(0x6186, 0x6213, '2bc0999a2a590000')
    at(0x6186, 0x621d, '0bff7449')    # zero jumps626A, no payment/event/RNG
    at(0x6186, 0x6245, 'a0e8ae2ae403d0b86400')
    at(0x6186, 0x6256, 'a2e8ae')
    at(0x6186, 0x6260, '0ee821f5')    # direct5785 charge before6009
    at(0x6186, 0x6266, '0ee89ffd')

    # Distinct segment: 1FD9:5C8A is port hint, not0000:5C8A type selector.
    at(0x6009, 0x6061, '9a157e0000')  # generated random portrait owner
    at(0x6009, 0x60b3, '9a0b49ea0f')  # intro ACK before flags/RNG routing
    at(0x6009, 0x6114, '0bc0740c')    # zero skips to6124; NEVER chooses hint
    at(0x6009, 0x6118, '807c0303740e807c03077408')
    at(0x6009, 0x6124, 'fe46ff83c620ebda')
    at(0x6009, 0x617b, '9a6d790000')
    at(0x5d09, 0x5d7f, '0ee807ff')    # porthint5C8A
    at(0x5c8a, 0x5cb5, '0ee86bf9')    # coordinate formatting5624
    require('if(draw==0)continue;' in Path('Assets/Scripts/JohnFacility1EventFlow.cs').read_text(encoding='utf-8'), 'production zero-draw skip fixed')
    print(f'PASS row2 drink {checks} local hash/extent/aligned-call/opcode checks; 6114 zero-rand3 skips item; NOT resource access, x86 execution or connected Player business')

if __name__ == '__main__':
    main()
