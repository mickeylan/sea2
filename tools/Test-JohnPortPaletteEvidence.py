"""Bounded original city completed-convergence proof, not preblack init/timing."""
from pathlib import Path
import hashlib
P=Path('Builds/PortEntryEvidence')
def bank(name,sha):
 b=(P/name).read_bytes();assert hashlib.sha256(b).hexdigest()==sha,name;return b
def exact(b,base,pc,raw):
 v=bytes.fromhex(raw);assert b[pc-base:pc-base+len(v)]==v,hex(pc)
root=bank('init-city-root.bin','cb3086521ea184b66f3fceb8fe3dac8d777f6015a5ad6b532c0651195d86526f')
exact(root,0x8c53,0x8c5b,'803eea03007408')
exact(root,0x8c53,0x8d34,'e8bb0c')
exact(root,0x8c53,0x8d8a,'9ace98ea0f')
exact(root,0x8c53,0x8da0,'e8450c')
assert root[0x8da7-0x8c53]==0xcb
router=bank('init-display-router.bin','4cee8ad8d373e991f2a3a5db1b3642bd7b0b2ca25fc2af71b32ad92a085811fa')
exact(router,0x737f,0x737f,'803eae0cff75069a1f850000cb9a538c0000cb')
transition=bank('init-career-transition.bin','7da0ab2197ea0c9d1b24d33c5776c9451d8697896581738fd73aa9a7cad44c08')
exact(transition,0x76a6,0x76af,'b801000ee84cfc')
exact(transition,0x76a6,0x76c0,'0ee8bbfc')
core=bank('init-palette-load-core.bin','91301768b559bc21cf988494b9972d772b8946d6886c964747b6dcd4c113291d')
exact(core,0x98fe,0x9900,'be368c2bd28bfb')
exact(core,0x98fe,0x9924,'bed6bc')
exact(core,0x98fe,0x99d2,'803eea0300750b8b5efe0ee838ff0bc075f5')
exact(core,0x98fe,0x99e8,'8d1e368c0ee8deffcb')
selector=bank('init-palette-city-select.bin','f15a8a0189eed18a6c53085fc26af407d89053562abea4541f48a32972e6401f')
exact(selector,0x98ba,0x98ba,'a03505b10c2ae4f6f1')
exact(selector,0x98ba,0x990e,'9afe980000cb')
exchange=bank('native-palette-exchange99f2.bin','2a7225329bb7adf841360823734ffe7c272c268f97ff08e8365dcbb6b9729e0a')
exact(exchange,0x99f2,0x99f8,'8d5ed0b830002ad2900ee834b2')
exact(exchange,0x99f2,0x9a05,'8d5ed00ee8c2ff')
displayParameters=bank('native-city-device9376.bin','868321fceb642ca5342757c76afdaac2018860601d50dbdacc829cf79698f854')
exact(displayParameters,0x9376,0x9376,'a3faba8916fcbacb')
print('PASS original737F->8C53 black99F2/targetFEA98CE/explicit8DA0-99E8-99CE-completed convergence/currentBCD6=target8C36 under03EA0; exact originalbyte-addressdomains NOT first-fade initialization or wallclock proof')
