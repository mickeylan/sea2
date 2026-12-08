"""Seal original MENU0D/0E/0F callers; no original execution/resource access."""
from pathlib import Path
import hashlib
p=Path('Builds/PortEntryEvidence/facility1-menu-callers7569-7a30.bin')
b=p.read_bytes()
assert hashlib.sha256(b).hexdigest()=='43893b33a7789c7af9f74cb1fa2956cbbc461724f0862f7c217150065b7ba9f1'
for pc, raw in (
 (0x756d,'b83c00ba6800b3039aceb5ea0f'),
 (0x75af,'b80e00'),
 (0x767c,'b83c00ba68008a5efe9aceb5ea0f'),
 (0x7799,'b8010050b83c00ba6800b3029ac444ea0f'),
 (0x7990,'b80f00'),
 (0x79c9,'b83c00ba6800b3069aceb5ea0f'),
):
 raw=bytes.fromhex(raw)
 assert b[pc-0x7569:pc-0x7569+len(raw)]==raw,hex(pc)
load=Path('Builds/PortEntryEvidence/facility1-menu0d-load74b0-7569.bin').read_bytes()
assert hashlib.sha256(load).hexdigest()=='983a097faa30cb04be1834df02ed249cf4d448ee752a4ba4dea8acf65f9d2a0c'
assert load[0x7546-0x74b0:0x7555-0x74b0]==bytes.fromhex('b80d008d9ef8fe8d56f89aaa57092e')
# Same ordinary8F03 owner for MESSAGE96 quotes and country prompts:
# DX8 frame through7358, DX10h text through443C; physical bank is not ctor-specific.
dialogue=Path('Builds/PortEntryEvidence/dialogue-simple.bin').read_bytes()
assert hashlib.sha256(dialogue).hexdigest()=='2ee0a5eadc9bc09e5620eba9cb5b73705959013ff1f1a726964f60a89db07493'
assert dialogue[0x8f12-0x8f03:0x8f1e-0x8f03]==bytes.fromhex('b81e00ba08008bd80ee83ae4')
assert dialogue[0x8f24-0x8f03:0x8f32-0x8f03]==bytes.fromhex('b82000a3208aba1000900ee80ab5')
# Exact FEA:47FC, not a same-offset artifact from a different code segment.
choice=Path('Builds/PortEntryEvidence/quote-choice-fea47fc.bin').read_bytes()
assert hashlib.sha256(choice).hexdigest()=='6deefc1d32e13cef6b6e797ef559a990d8e9d59f361a6b6d0fc5981a83915be8'
assert choice[0x4853-0x47fc:0x486a-0x47fc]==bytes.fromhex('a11a8a3906208a7505a11c8aeb06a11c8a0518008946fa')
# Existing chain source seals7358->8A6->12E->0164 and physical+40 are
# additionally checked by Test-SpecialFacilityCallbackEvidence.py.
print('PASS original MENU0D/0E/0F caller AX3C/DX68 to B5CE or44C4; all physical top104+40=144/text160, including compressed services; static source not runtime timing')
