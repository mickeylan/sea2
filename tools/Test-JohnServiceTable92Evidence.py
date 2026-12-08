"""Local-only resource/source closure; never opens originals or creates candidates."""
from pathlib import Path
import hashlib,json,struct
root=Path('Builds/PortEntryEvidence')
def manifest(folder):
    records=json.loads((root/folder/'manifest.json').read_text())
    for r in records:
        raw=bytes.fromhex(r['rawHex'])
        assert hashlib.sha256(raw).hexdigest()==r['sha256']
    return {r['name']:r for r in records}
m=manifest('ServiceTable92Metadata');q=manifest('ServiceTable92Menus')
assert m['table92-row-callback']['address']==0xa220
assert struct.unpack('<HH',bytes.fromhex(m['table92-row-callback']['rawHex']))==(0x4e4d,0xfea)
assert struct.unpack('<5H',bytes.fromhex(m['table92-config-retained-only']['rawHex']))==(62,112,14,10,0)
assert m['service-category-pointers']['address']==0x952
p=struct.unpack('<8H',bytes.fromhex(m['service-category-pointers']['rawHex']))
for i,at in enumerate(p):
    r=m['service-category-'+str(i)];assert r['address']==at
    assert bytes.fromhex(r['rawHex'])==bytes.fromhex(('9cc1ad8b','92c792a8','99c5acca','a09997eb','a9dba3f7','976597eb','94dba0d2','92c792a8')[i])
raw=(root/'ServiceTable92Renderer/row4e4d.bin').read_bytes()
assert len(raw)==256
# Complete31? Source callback42 bytes: entry through RETF4E77 inclusive.
expected=bytes.fromhex('558bec81ecb200508d9e4eff8b864cff9af366092e8d9e4eff9a9c4b00008d9e4eff9a504d00008be55dcb')
assert len(expected)==43 and raw[:43]==expected
assert q['menu22-pointer']['rawHex']=='05290539'
assert q['menu22-quality-record']['rawHex']=='020582c30082c20082c10082c0002a00'
assert q['menu2f-pointer']['rawHex']=='069c0790'
assert q['table92-title18']['offset']==1909 and q['table92-title18']['rawHex']=='a0f49ea197eb947400'
quality=bytes.fromhex(q['menu22-quality-record']['rawHex'])[2:].split(b'\0')[:-1]
for value in range(101):assert quality[value//25]==(b'\x82\xc3',b'\x82\xc2',b'\x82\xc1',b'\x82\xc0',b'*')[value//25]
print('PASS local TABLE92 exact farcallback43B/config5words/eightcategories/fiveMENU22strings/101 quality indexes0..100/title18; NOT >100 domain, candidate admission/COLONY/artwork/scrolling or actualPlayer')
