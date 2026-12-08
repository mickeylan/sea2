"""cb4 original second-character source schedule, no original execution."""
from pathlib import Path
import struct,hashlib
import OpeningSceneTiming as s
exe=Path('F:/test/DHH2/OPEN.EXE').read_bytes();assert hashlib.sha256(exe).hexdigest()==s.OPEN_SHA256
assert exe[0x6927:0x692a]==bytes.fromhex('83fe19')
assert exe[0x69c6:0x69c9]==bytes.fromhex('83fe0c')
assert exe[0x6a57:0x6a5a]==bytes.fromhex('83fe04')
class Timeline(s.Timeline):
    def __init__(self):super().__init__();self.palette=s.PALETTES[0xf6];self.records=[]
    def emit(self,op,arg=0):self.records.append((self.irq_offset,op,arg,self.palette))
    def step(self,target):
        target=s.PALETTES[target] if isinstance(target,int) else target
        self.palette,changed=s.palette_step(self.palette,target);self.emit(0);self.T(1);return changed
    def transition(self,picture):
        for plane in range(3):
            self.emit(7)
            for frame in range(4):self.emit(8,picture*4+plane);self.T(1)
            self.A(1 if plane<2 else 2);self.emit(9,picture*4+plane)
            if plane==2:self.emit(9,picture*4+3)
            self.W()
t=Timeline();t.A(60);t.W();t.B();t.emit(1);t.A(60);t.P(0x156);t.W()
for frame in range(25):t.A(2);t.emit(2,frame);t.W()
for frame in range(12):t.A(2);t.emit(3,frame);t.W()
for frame in range(4):t.A(4);t.emit(4,frame);t.W()
t.A(4);t.emit(5);t.P(0xf6);t.W();t.transition(3);t.A(120);t.W();t.transition(4)
for frame in range(90):
    t.A(2)
    if frame<8:t.emit(6)
    d=(frame+40)%50
    if d<5:t.emit(10,2-abs(d-2))
    t.W()
assert t.irq_offset==20694-17464,t.irq_offset
bank=b'S2CB4001'+struct.pack('<II',len(t.records),t.irq_offset)+exe[0xa2b0+0x942:0xa2b0+0x972]
for irq,op,arg,pal in t.records:bank+=struct.pack('<IHH',irq,op,arg)+pal
Path('Builds/OriginalUiEvidence/opening-character1-timeline.bytes').write_bytes(bank)
print('PASS cb4 schedule:%devents/%dIRQ/%dbytes/SHA=%s'%(len(t.records),t.irq_offset,len(bank),hashlib.sha256(bank).hexdigest()))
