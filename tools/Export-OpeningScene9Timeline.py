"""cb9 source-locked schedule and DS:b4a table; renewed user read-only authorization."""
from pathlib import Path
import hashlib,struct
import OpeningSceneTiming as s
code=Path('Logs/ui-static/opening-code.bin').read_bytes()
assert hashlib.sha256(code).hexdigest()=='13eed0d7e529181b64f848c0ff8cfe9f50d4808afae1c062980dd60aee2cd747'
def anchor(address,expected):
    expected=bytes.fromhex(expected)
    assert code[address-0x200:address-0x200+len(expected)]==expected
anchor(0x7d9c,'8bb84a0b') # DS:b4a[2*si], not an inferred frame cycle
anchor(0x7e0a,'83fe10')
anchor(0x7e7a,'83fe28')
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
t=Timeline();t.A(75);t.W();t.B();t.emit(1);t.A(60);t.P(0x186);t.W()
for frame in range(16):t.A(4);t.emit(2,frame);t.W()
t.transition()
for frame in range(40):
    t.A(3)
    if frame<8:t.emit(6)
    t.W()
t.A(60);t.W()
entries=s.render_timeline().scene_entries
assert t.irq_offset==entries[10][2]-entries[9][2]==2403,t.irq_offset
assert sum(op==2 for _,op,_,_ in t.records)==16
assert sum(op==6 for _,op,_,_ in t.records)==8
assert sum(op==8 for _,op,_,_ in t.records)==12
exe=Path('F:/test/DHH2/OPEN.EXE').read_bytes()
assert hashlib.sha256(exe).hexdigest()==s.OPEN_SHA256
motion=exe[0xadfa:0xae1a]
assert len(motion)==32 and all((v&15)<5 and ((v>>4)&15) in (0,1,2,3,4,15) for v in struct.unpack('<16H',motion))
bank=b'S2CB9001'+struct.pack('<II',len(t.records),t.irq_offset)+motion
for irq,op,arg,pal in t.records:bank+=struct.pack('<IHH',irq,op,arg)+pal
Path('Builds/OriginalUiEvidence/opening-scene9-timeline.bytes').write_bytes(bank)
print('PASS cb9 source schedule:%devents/%dIRQ/%dbytes/SHA=%s; NOT Player completion'%(len(t.records),t.irq_offset,len(bank),hashlib.sha256(bank).hexdigest()))
