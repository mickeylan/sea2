"""cb10 record10 backdrop, record3 sprite preloads and page7 final character."""
from pathlib import Path
import hashlib,struct
import OpeningSceneTiming as s
exe=Path('F:/test/DHH2/OPEN.EXE').read_bytes();assert hashlib.sha256(exe).hexdigest()==s.OPEN_SHA256
assert exe[0x80ac:0x80af]==bytes.fromhex('83fe08') and exe[0x8133:0x8136]==bytes.fromhex('83fe20')
class Timeline(s.Timeline):
    def __init__(self):super().__init__();self.palette=s.PALETTES[0x186];self.records=[]
    def emit(self,op,arg=0):self.records.append((self.irq_offset,op,arg,self.palette))
    def step(self,target):
        target=s.PALETTES[target] if isinstance(target,int) else target
        self.palette,changed=s.palette_step(self.palette,target);self.emit(0);self.T(1);return changed
    def transition(self,group):
        for plane in range(3):
            self.emit(7)
            for frame in range(4):self.emit(8,group*4+plane);self.T(1)
            self.A(1 if plane<2 else 2);self.emit(9,group*4+plane)
            if plane==2:self.emit(9,group*4+3)
            self.W()
t=Timeline();t.A(420);t.W();t.B();t.emit(1);t.A(60);t.P(0xf6);t.W()
for frame in range(8):t.A(2);t.emit(2,frame);t.W()
for frame in range(32):t.A(2);t.emit(3,frame);t.W()
t.T(2);t.A(2);t.emit(4);t.W();t.transition(0)
t.A(2);t.emit(5);t.W()
for frame in range(90):
    t.A(2)
    if frame<8:t.emit(6)
    di=(frame+40)%50
    if di<5:t.emit(10,2-abs(di-2))
    t.W()
t.T(120);t.transition(1);t.transition(2);t.T(60)
assert t.irq_offset==41746-36527==5219,t.irq_offset
bank=b'S2CBA001'+struct.pack('<II',len(t.records),t.irq_offset)+exe[0xa2b0+0xb6a:0xa2b0+0xb9a]
for irq,op,arg,pal in t.records:bank+=struct.pack('<IHH',irq,op,arg)+pal
Path('Builds/OriginalUiEvidence/opening-scene10-timeline.bytes').write_bytes(bank)
print('PASS cb10 schedule:%devents/%dIRQ/%dbytes/SHA=%s'%(len(t.records),t.irq_offset,len(bank),hashlib.sha256(bank).hexdigest()))
