"""cb8 record8/page5 static sequence; not presumed sixth character."""
from pathlib import Path
import hashlib,struct
import OpeningSceneTiming as s
exe=Path('F:/test/DHH2/OPEN.EXE').read_bytes();assert hashlib.sha256(exe).hexdigest()==s.OPEN_SHA256
assert exe[0x7a68:0x7a6b]==bytes.fromhex('83fe2a')
class Timeline(s.Timeline):
    def __init__(self):super().__init__();self.palette=s.PALETTES[0xf6];self.records=[]
    def emit(self,op,arg=0):self.records.append((self.irq_offset,op,arg,self.palette))
    def step(self,target):
        target=s.PALETTES[target] if isinstance(target,int) else target
        self.palette,changed=s.palette_step(self.palette,target);self.emit(0);self.T(1);return changed
    def transition(self):
        for plane in range(3):
            self.emit(7)
            for frame in range(4):self.emit(8,plane);self.T(1)
            self.A(1 if plane<2 else 2);self.emit(9,plane)
            if plane==2:self.emit(9,3)
            self.W()
t=Timeline();t.A(75);t.W();t.B();t.emit(1);t.A(60);t.P(0xf6);t.W()
for frame in range(42):t.A(2);t.emit(2,frame);t.W()
t.transition();t.A(80);t.W()
for frame in range(90):
    t.A(2)
    if frame<8:t.emit(6)
    for op,di in ((10,frame%50),(11,(frame+40)%60),(12,(frame+52)%55)):
        if di<5:t.emit(op,2-abs(di-2))
    t.W()
assert t.irq_offset==34124-31224,t.irq_offset
bank=b'S2CB8001'+struct.pack('<II',len(t.records),t.irq_offset)+exe[0xa2b0+0xb3a:0xa2b0+0xb4a]
for irq,op,arg,pal in t.records:bank+=struct.pack('<IHH',irq,op,arg)+pal
Path('Builds/OriginalUiEvidence/opening-scene8-timeline.bytes').write_bytes(bank)
print('PASS cb8 schedule:%devents/%dIRQ/%dbytes/SHA=%s'%(len(t.records),t.irq_offset,len(bank),hashlib.sha256(bank).hexdigest()))
