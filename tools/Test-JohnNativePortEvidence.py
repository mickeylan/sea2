"""Local sealed native slot3 owner evidence; not native business acceptance."""
from pathlib import Path
import hashlib,json,struct
root=Path('Builds/PortEntryEvidence')
def load(name,sha):
    b=(root/name).read_bytes()
    assert hashlib.sha256(b).hexdigest()==sha,name
    return b
def exact(b,base,pc,raw):
    v=bytes.fromhex(raw)
    assert b[pc-base:pc-base+len(v)]==v,hex(pc)
b=load('slot3-callback8993-8c86.bin','9610e3b37452e3971f92e35607d5c21b4ddae6eef08d88da1c222c382925dfcf')
for pc,raw in (
    (0x89c3,'803e350512'), (0x89ca,'803e350536'),
    (0x89d4,'b803009ac44d0000'), (0x8a79,'9a432fea0f'),
    (0x8aa2,'807f2b1e'), (0x8b8f,'b80900'),
    (0x8c08,'833ee60d00'), (0x8c0f,'833e5c0d00'),
    (0x8c22,'9a78b5ea0f'), (0x8c2b,'c7064ca10400'),
    (0x8c31,'9aea2dea0f'), (0x8c3a,'800e4ca103'),
    (0x8c43,'b83c00ba6800b3039aceb5ea0f'),
    (0x8c5f,'8b8796b08b9798b0'),
):exact(b,0x8993,pc,raw)
roster=load('slot3-roster-fea2f43.bin','58934a07577a9fe9dd8afb2e2fda9953ba7a2698e8aba7b3fbc95cb2c10edf3d')
exact(roster,0x2f43,0x2f5d,'a0b51238441b')
exact(roster,0x2f43,0x2f84,'8a841b2e')
exact(roster,0x2f43,0x2f99,'807f2e02')
selector=load('slot3-helper-00005c38.bin','f275794795a99de1e99bd795290e0b5eee3ab29a324922592c74862f7849fe6c')
exact(selector,0x5c38,0x5c3c,'b01ef666fe05d452')
exact(selector,0x5c38,0x5c60,'b009f666fe0306d4c2052b00')
load('slot3-helper-feab578.bin','374e9967d88ec5b4e44f01b62d8c669a04136b956c624a8d0f48971c41e43b8b')
load('slot3-helper-fea2dea.bin','6dc9cdc41710cfab3ddfcf0893ea5d4060e1558226a0c24b46c255ed802bb9f7')
for name,sha in (
 ('slot3-menu9-row0-7cd3.bin','fe6e70fb4ab10c3c8ec251effbde1b7280a5cb453b2b91ab6c656ec9d33bcd8c'),
 ('slot3-menu9-row1-80a1.bin','9bc02aebe53215a946b8f5540eb78505b6216892c0b6cf5f70c1e7523c6db008'),
 ('slot3-menu9-row2-871b.bin','2827d7046e7273f1feeecb836c561b6bba85804912958328eb2253d39b16b9b2'),
):load(name,sha)
capacity=load('slot3-capacity-5d36.bin','49ff5f8d368e69eeec58cbf112282192402a24389e1588bfad6c5e72179b18c3')+load('slot3-capacity-tail5d80.bin','4b70d34e7ed16b300b00957ceed0a28cb7577bdb4f0aae1258538582762f9eb3')
exact(capacity,0x5d36,0x5d4c,'8b4402b90a0099f7f9')
exact(capacity,0x5d36,0x5d5d,'8b0499f7f903f8')
exact(capacity,0x5d36,0x5d6f,'807816ff7405d1e303780c')
exact(capacity,0x5d36,0x5d7d,'807eff0572e78bc75e5f8be55dcb')
resourceSelector=load('slot3-resource-selector-fea4684.bin','298c7a6208e6f3b302f9443e9c6c393db7d15743a4f724b8715d92220ea37156')
exact(resourceSelector,0x4684,0x4691,'8a46f82ae4a358a1')
exact(resourceSelector,0x4684,0x46c0,'8a46fa0ee866fd')
exact(resourceSelector,0x4684,0x46d9,'c7064ca10000c70662a10000')
departure=load('slot3-row0-tail7b00.bin','ab595f25d2101aed592943cc8db0b638b11c00cb123e7f06c09f9614d01614e6')
exact(departure,0x7b00,0x7c88,'b801009ae5e3ea0f')
exact(departure,0x7b00,0x7cbc,'c606af0cffb80100')
training=load('slot3-training-refusal87fb.bin','fd0a16b840391c08d85da1555b15857a53757d146c5b3756645ded85ed065d16')
exact(training,0x87fb,0x8824,'c6871b2eff88bf392e')
exact(training,0x87fb,0x8837,'c6472e00c6472cffa0ae0c88472d')
header=load('slot3-header7a30.bin','ed185ae6d6a260f7f6b385406c0b384ab3a50dbc1c7956ef620fff74530db09a')
exact(header,0x7a30,0x7a63,'8d1ea4af9a9c4b0000')
style=load('native-frame-style8b3b.bin','b23534cb35d48f03da4990b7003b9e6cf652c5df5f8dfe8ef2e61896db603cc9')
assert style==bytes.fromhex('1b43301b423700')
speaker=load('port-speaker-9010.bin','8d8d226917e6cbc2fcc10f392a8a20ed5b698f21576a32246dbc8bea58506d0c')
exact(speaker,0x9010,0x9066,'8a46fc0ee899ee8b46fc')
storageTable=load('native-menu8-callbacks-b07e.bin','5430330bc0244bf93dd459708123f95c8e4a0bad181d33f40329eb2178e6914e')
assert list(struct.iter_unpack('<HH',storageTable))==[(0x833e,0x1fd9),(0x847d,0x1fd9),(0x85bf,0x1fd9)]
swap=load('native-ship-mutation0659.bin','b8f4b1b01bc2a137a8ab657a02dfc864480d8637b7dedf6f8a14d145e10cb3b7')
exact(swap,0x659,0x693,'807eff0972e2')
exact(swap,0x659,0x6cc,'807eff1e72e2')
assert swap[-1]==0xcb
compact=load('native-ship-refresh06d8.bin','dd0016800a27b7758063b0b70dd4c152e97101ea2f6c9ae9e80f38f58c9c8ebb')+load('native-ship-refresh-tail0780.bin','af7d921bbd193685d94f2650d3325a7532624e41c9db47c95a9e391f150cabc8')
assert compact[0x78a-0x6d8]==0xcb
shipDisplay=load('native-ship-helper-b1a0.bin','01ba8405db5d0fb5055c06dadc48debaa9833025b91b1742477be0513b7f1866')+load('native-ship-helper-b2a0-tail.bin','3edac8443a39fff0265fbe8005dd0217104a9d403c85bce4a6c6d71c526133d5')
exact(shipDisplay,0xb1a0,0xb37d,'c7061e8a1800')
assert shipDisplay[-1]==0xcb
shipPicture=load('native-ship-helper-b389.bin','fe472f1809051818442a90e7b494d94fa113144f15ca60406acaa504962dd366')
exact(shipPicture,0xb389,0xb392,'807c1d007472807c1d0b736c')
assert shipPicture[0xb40c-0xb389]==0xcb
inventoryBound=load('native-inventory-bound4d7c.bin','fabf1be3979ff932b29b2225bc7b70229b136de0cb8da8242be53b2a2e22b5c0')
exact(inventoryBound,0x4d7c,0x4d7c,'8bc83bca76028bca8bc1cb')
delay=load('native-palette-delay16a8.bin','3208594919843f060d2adca5ac43c076097ae5bf87623c38aac27901d0781d6e')
exact(delay,0x16a8,0x16a8,'558bec8b5e06b801f1cd665dcb')
exact(delay,0x16a8,0x16b5,'b800f1cd6693cb')
owner2=load('slot3-menu9-row2-871b.bin','2827d7046e7273f1feeecb836c561b6bba85804912958328eb2253d39b16b9b2')
exact(owner2,0x871b,0x8799,'b83c00ba4000b3039ac444ea0f')
storagePalette=load('native-storage-palette-a730.bin','e3876288f49f64b804d31a6f4ec3f7b44b0c2fc7263de9d7c872e5041227f9df')
assert len(storagePalette)==48 and max(storagePalette)<=15
paletteSetup=load('native-palette-reset9888.bin','f14750ff5f88487cc2a6e6b3a11daab0b8e53e1c1a5d9ad584272ae74b426eb7')
assert paletteSetup[0x98f6-0x9888]==0xcb
exact(paletteSetup,0x9888,0x98f8,'900ee88d7ccb')
attributeSetup=load('native-palette-device158a.bin','6d1092c853709a036052eea439a677bf29937c8712811e840e63858f79938599')
exact(attributeSetup,0x158a,0x158a,'2bdbb91000b80010cd10fec7fec3e2f5cb')
load('native-palette-exchange99f2.bin','2a7225329bb7adf841360823734ffe7c272c268f97ff08e8365dcbb6b9729e0a')
# FMDRV static COM memory offsets only; original driver is never executed.
irq=load('native-driver-irq01d0.bin','6ce4d769c243c34cbfabf28a9587cd1a0bd74da3555a94bd3cd82426c8aff96c')
exact(irq,0x1d0,0x200,'8006230135730b833e2601007404ff0e2601')
exact(irq,0x1d0,0x212,'fe0e2101750cc606210110')
exact(irq,0x1d0,0x228,'803ee505007513')
exact(irq,0x1d0,0x238,'803e2801007403')
f1=load('native-driver-install013e.bin','29cf1908e06847c74394d5a45aa9175e2de2d04546fc6cf06845d369aa2e86fa')
exact(f1,0x13e,0x167,'80fcf1751a84c075072e8b1e2601eb1ffa2e891e26012ec606230100fb')
pit=load('native-driver-f1129b.bin','296cd7d404472b4a111ad6a7a41c03ac09ab604a5a8b370ba3f031c8b964a1f3')
exact(pit,0x129b,0x12b4,'b036e643eb00b000e640eb00b010e640')
waitPoll=load('native-wait-poll5a1b.bin','8d777efbd75adf1abce38f38b27407e7f0c4ee69aa95942d304cace8fcd987ee')
exact(waitPoll,0x5a1b,0x5a1f,'b80600f766fe0ee8aeff')
waitKey=load('native-wait-key59d7.bin','1e6f2fd6ebb8509882ef8b7063a44af3ecaf5f8216d74efb29626522eb9b3ad8')
exact(waitKey,0x59d7,0x59fb,'3c0d74113c1b740d3c307409')
exact(waitKey,0x59d7,0x5a10,'b80100eb022bc0')
j=json.loads((root/'slot3-menu9-callbacks.json').read_text())
table=bytes.fromhex(j['callbackHex'])
assert [struct.unpack_from('<HH',table,i*4) for i in range(3)]==[(0x7cd3,0x1fd9),(0x80a1,0x1fd9),(0x871b,0x1fd9)]
menu=bytes.fromhex(j['rawHex'])
assert menu==bytes.fromhex('0603939920209c8d00a3cf2020a155009ef22020a27800')
assert hashlib.sha256(menu).hexdigest()=='8f9b238439ffb53e2077634f958f034b3f7dd1dbfa0d7263bba15260df4842c5'
print('PASS native slot3 owner/menu9-three-real-farpointers/conditionalRNG-before-roster/V63only-suppresses-welcome/capital-assignment4/ships-OR3/physicalselector68/true5C38-52D4-and5C58-C2D4; bounded static seals ONLY not native service acceptance')
