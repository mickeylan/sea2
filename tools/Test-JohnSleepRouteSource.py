"""Local retained source invariants, NOT playable sleep or daily acceptance."""
from pathlib import Path
import hashlib,struct,json
root=Path('Builds/PortEntryEvidence')
r=(root/'SleepRouteTable/routes.bin').read_bytes();count=(root/'SleepRouteCount/bd7e.bin').read_bytes()
assert hashlib.sha256(r).hexdigest()=='3696e9efe64b803e833ad6fd847296bdbc8adb7942fab5f8f839a255346a6a63'
assert count==bytes.fromhex('6e02') and len(r)==12288
n=struct.unpack('<H',count)[0];assert n==622 and n!=len(r)//16
for i in range(n):
 for neighbor in struct.unpack_from('<4H',r,16*i+4):assert neighbor==65535 or neighbor<n
m=json.loads((root/'SleepRouteCount/manifest.json').read_text());assert (m['entry'],m['compressed'],m['decoded'],m['count'])==(5,3,2,622)
b=Path('Builds/UserInteractionEvidence/local-application-start.bin').read_bytes();at=0x1627c-0x161a4
assert b[at:at+3]==bytes.fromhex('e83b50');target=0x1627f+struct.unpack_from('<h',b,at+1)[0]
assert target==0x1b2ba and target-16*0xfea==0xb41a
assert target-16*0xfea!=0xb2ba # Flat-image low word is NOT a segmented IP.
a=(root/'SleepRouteFinder/3616-aligned.bin').read_bytes()
assert len(a)==0x3a37-0x3516 and a[-6:]==bytes.fromhex('5e5f8be55dcb')
assert a[0x3a26-0x3516:0x3a31-0x3516]==bytes.fromhex('8b9ec8e480670dbfe925fb')
masks=(root/'SleepMovementBranches/ae30.bin').read_bytes();assert len(masks)==16
assert struct.unpack('<8H',masks)==(128,64,32,16,7,1537,520,1029) # Last4 are adjacent metadata, NOT4 extra route-slot masks.
assert a[0x3798-0x3516:0x37bb-0x3516]==bytes.fromhex('c786faf901008346fe0583befaf90075128b5efe8b86f0e43947017406399eeee47503')
assert (root/'PortDailyWeather/8494.bin').read_bytes()[:6]==bytes.fromhex('5e5f8be55dcb')
helper=(root/'PortDailyArrivalHelpers/5c0d.bin').read_bytes()
assert helper==bytes.fromhex('8b1e7cbd807f27007403fe4f278b1e7cbd8a47272ae4cb')
# 5FEF dispatches whole5C24/5D2F/5EB8 callbacks, not just5C0D.
# Each continues economic work when countdown0/1 yields zero. Refusing
# these unimplemented continuations is a limit, never a native timer gate.
for start,call,condition,expected in [(0x5c24,0x5c2c,0x5c30,'0bc07403e9f200'),(0x5d2f,0x5d37,0x5d3b,'0bc07403e97001'),(0x5eb8,0x5ec0,0x5ec4,'0bc07403e91501')]:
 owner=(root/('PortDailyArrivalOwners/%04x.bin'%start)).read_bytes()
 assert owner[call-start]==0x0e and owner[call-start+1]==0xe8
 assert call+4+struct.unpack_from('<h',owner,call-start+2)[0]==0x5c0d
 assert owner[condition-start:condition-start+7]==bytes.fromhex(expected)
# Initial64 active fleets naturally use status0. A838/ABD9 route to
# pure returns, while A605 status0..2 also returns for ALL70 index values.
edges=0
for i in range(n):
 for e,v in enumerate(struct.unpack_from('<4H',r,16*i+4)):
  if v==65535:continue
  reciprocal=struct.unpack_from('<4H',r,16*v+4);assert i in reciprocal
  assert r[16*i+12+e]==r[16*v+12+reciprocal.index(i)];edges+=1
assert edges==1430
# Activity duration: B81A retains rand3+2 in localFB across callback,
# BAC6 passes that return through BC67. Sleep sets bit80, never date+1.
activity=(root/'SleepActivityReturn/bac6.bin').read_bytes()
assert len(activity)==0xbc67-0xbac6 and activity[-6:]==bytes.fromhex('5e5f8be55dcb')
assert activity[0xbbe3-0xbac6:0xbbed-0xbac6]==bytes.fromhex('e834fc8846fe0ac07460')
assert activity[0xbc5e-0xbac6:0xbc61-0xbac6]==bytes.fromhex('8a46fe')
entry=(root/'facility-dispatch-b81a.bin').read_bytes()
assert entry[0xb8d2-0xb81a:0xb8df-0xb81a]==bytes.fromhex('b803009ac44d000004028846fb')
assert entry[0xba1f-0xb81a:0xba28-0xb81a]==bytes.fromhex('8a46fb5e5f8be55dcb')
sleep=(root/'SleepActivityReturn/8eb8.bin').read_bytes()
assert sleep[:11]==bytes.fromhex('800eb00c809af2990000cb')
# B41A publishes its persistent local cursor, guards72, then CAD!=0
# jumps directly to A171. CAD0 ALONE tests modulo12; old model inverted it.
cycle=(root/'city-entry-window.bin').read_bytes();base=0xb303
assert cycle[0xb44a-base:0xb450-base]==bytes.fromhex('a0ad0c8846ff')
assert cycle[0xb452-base:0xb471-base]==bytes.fromhex('8a46ffa235053c487365803ead0c00750ab10c2ae4f6f10ae475040ee800ed')
assert cycle[0xb390-base:0xb394-base]==bytes.fromhex('00063505')
assert cycle[0xb3a8-base:0xb3b6-base]==bytes.fromhex('f606b00c807407c606350548eb28')
assert cycle[0xb3de-base:0xb3e4-base]==bytes.fromhex('c606aaa401cb')
# FEA9914 is NOT0000:9918. At tick24, uninverted source loadsA50C,
# returns1 (B34E publishes A4AA); no RNG or calendar write is present.
palette=(root/'PortCyclePaletteEntry/9914.bin').read_bytes()
assert len(palette)==176
assert palette[:0x9957-0x9914]==bytes.fromhex('803ed6c20074032bc0cba035052ae43d3c00742277f12c0c740a2c0c740c2c18740eebe38d1edca4eb108d1e0ca5eb0a8d1e3ca5eb048d1eaca49afe980000b80100cb')
assert cycle[0xb343-base:0xb351-base]==bytes.fromhex('f606b30c0f751a0ee8c6e5a2aaa4')
# Monthly return is a five-owner sequence BEFORE CAC0, not date+1.
month=(root/'PortMonthReturn/9155.bin').read_bytes();assert len(month)==384
assert month[:0x9176-0x9155]==bytes.fromhex('803eea030075190ee8a8e80ee825e90ee8e0e90ee8d1fa0ee8d4ffc606ac0c00cb')
for call,destination in [(0x915d,0x7a08),(0x9161,0x7a89),(0x9165,0x7b48),(0x9169,0x8c3d),(0x916d,0x9144)]:
 assert month[call-0x9155]==0xe8
 assert call+3+struct.unpack_from('<h',month,call-0x9155+1)[0]==destination
# Real last wildcard ACK dispatches MENU4: its owner draws once BEFORE
# the menu, distinct from the retained outer duration and later weather.
menu4=(root/'facility-owner-slot4.bin').read_bytes()
assert menu4[0x8fa4-0x8f84:0x8fb2-0x8f84]==bytes.fromhex('b8ff3f9ac44d000080ccc0a3c6bd')
print('PASS local MENU4 8FA4-8FAF exactrand3FFF-ORC000-BDC6-before-selector; not a duration or weather draw')
print('PASS local sleep622-not768/2488 boundedrefs/1430 reciprocal symmetric directededges/flat1B2BA→FEA:B41A/full3516RET+bit40clear/3798-immediate-exit/4route-masks+adjacentmetadata/8067-portepilogue/5C0D countdown/B81A-same-rand3-plus2-BAC6-return/sleepCB080; NOT daily simulation or natural expiry')
