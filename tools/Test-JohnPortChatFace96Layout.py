"""Local-only independent 7BB5 call-stack/layout regression; no extraction.
Existing precomposed pixels are not an independent source composition oracle.
"""
import ast
import hashlib
from pathlib import Path

root = Path('Builds/PortEntryEvidence')
owner = (root / 'chat-generated-face7bb5.bin').read_bytes()
helper = (root / 'chat-face-source7b0a.bin').read_bytes()
assert hashlib.sha256(owner).hexdigest() == '1ed79b354526d9c5711be16dd03ee3b9c14c9ef97a32e76766c2918c415acccb'
assert hashlib.sha256(helper).hexdigest() == '088d812fb1ba6030fc91a0e549a563ce378b53af538a0c7bb9f28db060a720da'
# 7B79 consumes BP+6 as length/stride, BP+8 as destination. Last
# pushed argument is BP+6: second COPY pushes0318 THEN0468.
assert helper[0x7b83-0x7b0a:0x7b88-0x7b0a] == bytes.fromhex('f766062bd2')
assert helper[0x7b9c-0x7b0a:0x7ba2-0x7b0a] == bytes.fromhex('ff7606ff7608')
assert owner[0x7be0-0x7bb5:0x7be8-0x7bb5] == bytes.fromhex('b8180350b8680450')
tree = ast.parse(Path('tools/Extract-JohnPortChatFace96.py').read_text(encoding='utf-8'))
entry = next(n.value for n in ast.walk(tree) if isinstance(n, ast.Assign)
             and any(isinstance(t, ast.Name) and t.id == 'entries' for t in n.targets))
# Evaluate ONLY the bounded tuple expression, never import/run the extractor.
face, style = 0xdd04, 1
base = 0x476a2 + 0x60c0 * style
entries = eval(compile(ast.Expression(entry), '<local-layout>', 'eval'),
               {'__builtins__': {}}, dict(base=base, face=face))
expected = [(base + 4*792, 792, 0, 'copy'),
            (base + 0x18c0, 1128, 792, 'copy'),
            (base + 0x3c00 + 5*432, 432, 504, 'or'),
            (base + 0x4980, 576, 696, 'or'),
            (base + 0x5280 + 3*456, 456, 1080, 'or')]
assert entries == expected, '7BB5 second COPY must read1128 bytes into destination792; captured792→1128 is wrong'
assert all(0 <= d <= 1920-n for _, n, d, _ in entries)
assert sum(n for _, n, _, _ in entries) == 3384
assert entries[1][0] == 323618 and entries[1][0]+792 == 324410
assert entries[1][0]+entries[1][1] == 324746
print('PASS local 7BB5/7B79 sealed stack contract: five layout tuples/3384 required bytes; historical missing336 [324410,324746) exact bounds; this test reads local source only, no pixel or Player certification')
