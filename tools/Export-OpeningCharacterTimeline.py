"""Source-bounded cb3 schedule. Never executes original program."""
from pathlib import Path
import struct, hashlib
import OpeningSceneTiming as s
exe=Path('F:/test/DHH2/OPEN.EXE').read_bytes()
assert hashlib.sha256(exe).hexdigest()==s.OPEN_SHA256
assert exe[0x6403:0x6408]==bytes.fromhex('4683fe057c')
assert exe[0x37b:0x37f]==bytes.fromhex('0ee899ff') # successful32e resets VGA
assert exe[0x6518:0x6521]==bytes.fromhex('b8200050b804005057')
tables=exe[s.DS_FILE_BASE+0x8f6:s.DS_FILE_BASE+0x93c]
slots=exe[s.DS_FILE_BASE+0x8c4:s.DS_FILE_BASE+0x8c4+50]
class Timeline(s.Timeline):
    def __init__(self):
        super().__init__();self.palette=s.PALETTES[0x306];self.records=[]
    def emit(self,op,arg=0):self.records.append((self.irq_offset,op,arg,self.palette))
    def step(self,target):
        target=s.PALETTES[target] if isinstance(target,int) else target
        self.palette,changed=s.palette_step(self.palette,target);self.emit(0);self.T(1);return changed
    def transition(self,picture):
        for plane in range(3):
            self.emit(7,plane)
            for frame in range(4):self.emit(8,picture*4+plane);self.T(1)
            self.A(1 if plane<2 else 2);self.emit(9,picture*4+plane)
            if plane==2:self.emit(9,picture*4+3)
            self.W()
t=Timeline();t.emit(1);t.A(60);t.P(0xf6);t.W()
for frame in range(25):
    t.A(2);t.emit(2,frame)
    if frame>=12:t.step(0x156)
    t.W()
t.A(20);t.emit(3);t.W();t.transition(6)
t.A(120);t.P(0xf6);t.W();t.transition(7)
for frame in range(90):
    t.A(2)
    if frame<8:t.emit(4)
    di=(frame+40)%50
    if di<5:t.emit(5,2-abs(di-2))
    t.W()
assert t.irq_offset==17464-14972,t.irq_offset
bank=b'S2CB3001'+struct.pack('<II',len(t.records),t.irq_offset)+tables+slots
for irq,op,arg,pal in t.records:bank+=struct.pack('<IHH',irq,op,arg)+pal
p=Path('Builds/OriginalUiEvidence/opening-character0-timeline.bytes');p.write_bytes(bank)
print('PASS cb3 schedule: %devents/%dIRQ/%dbytes/SHA=%s'%(len(t.records),t.irq_offset,len(bank),hashlib.sha256(bank).hexdigest()))
