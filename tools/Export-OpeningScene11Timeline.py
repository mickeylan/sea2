"""cb11 closing sequence, including conditional foreground cleanup and driver stop horizon."""
from pathlib import Path
import hashlib,struct
import OpeningSceneTiming as s
exe=Path('F:/test/DHH2/OPEN.EXE').read_bytes();assert hashlib.sha256(exe).hexdigest()==s.OPEN_SHA256
assert exe[0x8536:0x8539]==bytes.fromhex('83fe40')
class Timeline(s.Timeline):
    def __init__(self):super().__init__();self.palette=s.PALETTES[0xf6];self.records=[]
    def emit(self,op,arg=0):self.records.append((self.irq_offset,op,arg,self.palette))
    def step(self,target):
        target=s.PALETTES[target] if isinstance(target,int) else target
        self.palette,changed=s.palette_step(self.palette,target);self.emit(0);self.T(1);return changed
# cb10 exits with f6 palette. The first fade clears raw only after convergence.
t=Timeline();t.B();t.emit(1);t.A(60);t.P(0x306,4);t.emit(2);t.P(0x126,4);t.W()
t.A(60);t.emit(3);t.W()
for frame in range(64):
    t.A(10)
    if frame&1:t.emit(4,frame)
    t.W()
    if frame>=48:t.step(0x336)
t.A(8);t.emit(5);t.W();t.A(120);t.emit(6);t.W()
for frame in range(8):t.emit(7);t.T(2)
assert t.irq_offset==47006-41746
t.T(300)
for frame in range(8):t.emit(8);t.T(2)
assert t.irq_offset==48536-41746
t.P(0x306,4);t.P(0x306,1)
assert t.irq_offset==48921-41746
t.advance(13);t.emit(9) # Driver-internal stop only, not original process lifetime proof.
assert t.irq_offset==7188
bank=b'S2CBB001'+struct.pack('<II',len(t.records),t.irq_offset)
for irq,op,arg,pal in t.records:bank+=struct.pack('<IHH',irq,op,arg)+pal
Path('Builds/OriginalUiEvidence/opening-scene11-timeline.bytes').write_bytes(bank)
print('PASS cb11 schedule:%devents/%dIRQ/%dbytes/SHA=%s'%(len(t.records),t.irq_offset,len(bank),hashlib.sha256(bank).hexdigest()))
