"""cb2 no-input conditional source schedule; not runtime execution."""
from pathlib import Path
import struct
import hashlib
import OpeningSceneTiming as s
exe=Path('F:/test/DHH2/OPEN.EXE').read_bytes()
assert hashlib.sha256(exe).hexdigest()=='5a4da16f21bd1c32f9fb738fd3f1d025629631af81092dfa53061434140b56fc'
assert exe[0x613d:0x613f]==bytes.fromhex('2bc0') # text sourceoffset0
assert exe[0x61ee:0x61f1]==bytes.fromhex('b8002d') # restore sourceoffset2d00
assert exe[0x6301:0x6307]==bytes.fromhex('f7c601007423') # odd-only shift
class Timeline(s.Timeline):
    def __init__(self):
        super().__init__();self.palette=s.PALETTES[0x246];self.records=[]
    def emit(self,op,arg=0):self.records.append((self.irq_offset,op,arg,self.palette))
    def step(self,target):
        target=s.PALETTES[target] if isinstance(target,int) else target
        self.palette,changed=s.palette_step(self.palette,target);self.emit(0);self.T(1);return changed
t=Timeline();t.emit(0);t.T(120);t.F(0x336,4);t.emit(1);t.emit(3)
for frame in range(8):t.emit(2);t.T(4)
t.T(180);t.emit(3)
for frame in range(8):t.emit(4);t.T(4)
# 6249 polls/drains A12 BEFORE6254's first palette step (not absorbed by it).
assert exe[0x6249:0x624c]==bytes.fromhex('e8c1ee')
assert exe[0x6254:0x6257]==bytes.fromhex('e816ef')
t.A(12);t.emit(5);t.W();t.F(0x126,8);t.T(120)
assert next(irq for irq,op,arg,p in t.records if op==5)==2150
assert next(irq for irq,op,arg,p in t.records if irq>=2150 and op==0)==2208
for frame in range(80):
    t.A(8)
    if frame&1:t.emit(6,(frame&0xfe)<<1)
    t.W()
    if frame>=64:t.step(0x306)
assert t.irq_offset==14972-8319
bank=b'S2CB2001'+struct.pack('<II',len(t.records),t.irq_offset)
for irq,op,arg,palette in t.records:bank+=struct.pack('<IHH',irq,op,arg)+palette
path=Path('Builds/OriginalUiEvidence/opening-era-page-timeline.bytes');path.write_bytes(bank)
print('PASS cb2 source schedule:%devents/%dIRQ/SHA=%s'%(len(t.records),t.irq_offset,hashlib.sha256(bank).hexdigest()))
