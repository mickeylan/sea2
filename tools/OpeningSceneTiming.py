"""Deterministic no-input OPEN opening countdown/palette timeline.

This is a zero-CPU/I/O script, not an executable runner.  It models the shared
FMDRV F1 countdown, palette RAM at DS:0e82, and the twelve callbacks under the
explicit assumptions in :func:`render_timeline`.  Addresses are OPEN file
addresses; palette constants are the authenticated bytes at DS_FILE_BASE+offset.
"""
from dataclasses import dataclass, field

EVIDENCE_SOURCES = (
    "Builds/OriginalUiEvidence/opening-control-static-disassembly.txt",
    "Builds/OriginalUiEvidence/opening-timing-helper-static-disassembly.txt",
)
OPEN_PATH = r"F:/test/DHH2/OPEN.EXE"
OPEN_SHA256 = "5a4da16f21bd1c32f9fb738fd3f1d025629631af81092dfa53061434140b56fc"
DS_FILE_BASE = 0xA2B0
SCENES = tuple((i, a, 0xAE4A + 4*i) for i, a in enumerate(
    (0x5548,0x57CE,0x607A,0x634E,0x67AF,0x6C58,0x700C,0x7440,0x7881,0x7C7E,0x7EB0,0x8404)))
CONTROL_SITES = (("initial",0x55EB),("music_start",0x55EB),("disable",0x860C),
                 ("fade40",0x8664),("fade20",0x896F),("exit",0x8980))
# Three4-iteration loops + twoA1/W + finalA2/W =15requests,16counts.
WAIT_53A9_REQUESTS = (1,)*14 + (2,)

# Exact 48-byte source-image tables.  Keeping these here makes this module pure.
_HEX = {
0x0f6:"0000000d0004000d040c0f0406000a0f000a000f0a0d0f0e000000000000000000000000000000000000000000000000",
0x126:"0000000b0104010c020006030300060f090c070e0a0f0f0f000000000000000000000000000000000000000000000000",
0x156:"0000000d0004000d040c0f0406000a0f000a000f0a0d0f0e0d0f0e000000000000000000000000000000000000000000",
0x186:"000000080005040a030309050509090f000a080d090d0f0e000000000000000000000000000000000000000000000000",
0x1b6:"0000000000000600000700010a00020f03060f050b0f0b0e000000000000000000000000000000000000000000000000",
0x1e6:"0000000f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f000000000000000000000000000000000000000000000000",
0x216:"0000000f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f000000000000000000000000000000000000000000000000",
0x246:"000000000800000900010c04010e07030f0a080f0e0f0f0f000000000800000000000000000000000000000000000000",
0x276:"0000000f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0000000000000600000700010a00020d00040f000a0f0f0f",
0x2a6:"000000000000000b000000000000000000000f0f0f000000000000000000000000000000000000000000000000000000",
0x2d6:"000000000000000b000000000000000000000f0f0f0f0f0f000000000000000000000000000000000000000000000000",
0x306:"00"*48,
0x336:"0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0000000f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f",
}
PALETTES = {k: bytes.fromhex(v) for k,v in _HEX.items()}

def _require(x,m):
    if not x: raise ValueError(m)

@dataclass
class Countdown:
    value:int=0; phase:int=0
    def __post_init__(self): _require(0<=self.value<=65535 and 0<=self.phase<=255,"countdown state")
    def add_request(self,n):
        _require(0<=n<=65535,"word request"); self.value=(self.value+n)&65535; self.phase=0
    def irq(self,n=1):
        _require(n>=0,"IRQ count"); q,self.phase=divmod(self.phase+53*n,256); self.value=max(0,self.value-q)
    def until_zero(self): return 0 if not self.value else (256*self.value-self.phase+52)//53

@dataclass
class Timeline:
    timer:Countdown=field(default_factory=Countdown); palette:bytes=bytes(48); irq_offset:int=0
    events:dict=field(default_factory=dict); scene_entries:list=field(default_factory=list)
    def request(self,n): self.timer.add_request(n)
    def advance(self,n): self.timer.irq(n); self.irq_offset+=n
    def wait_pending(self): n=self.timer.until_zero(); self.advance(n); return n
    def A(self,n): self.request(n)
    def W(self): self.wait_pending()
    def T(self,n): self.A(n); self.W()
    def step(self,target):
        target=PALETTES[target] if isinstance(target,int) else bytes(target)
        changed=self.palette!=target
        self.palette=bytes(a+(a<b)-(a>b) for a,b in zip(self.palette,target))
        self.T(1)                         # 4f0d always waits one, including final
        return changed
    def P(self,target,extra=0):
        for _ in range(17):
            if not self.step(target): return
            if extra: self.T(extra)
        raise AssertionError("palette failed to converge: %03x" % target)
    def F(self,target,n): self.P(target,n)
    def B(self): self.P(0x306,4)         # 552c, then clear (zero timing)
    def X(self):
        for n in WAIT_53A9_REQUESTS: self.T(n)

def palette_step(current,target):
    current,target=bytes(current),bytes(target); _require(len(current)==len(target)==48,"48 components")
    return bytes(a+(a<b)-(a>b) for a,b in zip(current,target)), current!=target

def palette_366_step(current,target,cycle):
    current,target=bytearray(current),bytes(target); _require(len(current)==len(target)==48 and 0<=cycle<=65535,"palette cycle")
    for i in range(cycle%12,48,12): current[i]+=(current[i]<target[i])-(current[i]>target[i])
    return bytes(current),(cycle+1)&65535

def _aw(t,n,count=1):
    for _ in range(count): t.A(n); t.W()

def render_timeline(initial_countdown=0, initial_phase=0, initial_palette=None):
    """Render all callbacks and return Timeline.

    Conditions: no input; helpers take zero CPU/I/O time; IRQs occur only while
    polling F1; callback0 origin is the 55eb music request; DS:0e82 is zero there
    (5548's 4fe2 has converged it).  A caller may supply another 48-nibble palette.
    """
    p=bytes(48) if initial_palette is None else bytes(initial_palette)
    _require(len(p)==48 and all(x<=15 for x in p),"initial palette")
    t=Timeline(Countdown(initial_countdown,initial_phase),p)
    t.events.update(initial=0,music_start=0)
    for scene,addr,_ in SCENES:
        t.scene_entries.append((scene,addr,t.irq_offset))
        if scene==0:
            # 55ef/564b/564f; 56ac/56b3/56b7; 57b2/57b9/57bd/57c9.
            t.P(0x2a6,4); t.T(60); t.P(0x2d6); t.T(120); t.P(0x306,4)
            t.P(0x0f6,1); t.T(120); t.P(0x306)
            t.P(0x2a6,4); t.T(60); t.P(0x2d6); t.T(120); t.P(0x306); t.T(60)
        elif scene==1:
            # 57d2 resets F1 to zero; 5864 resets366, not once per frame.
            t.timer.value=0; t.timer.phase=0; _aw(t,4)
            cycle=0
            for i in range(106):
                t.A(5)
                if i<90:
                    for _ in range(2):
                        t.palette,cycle=palette_366_step(t.palette,PALETTES[0x1b6],cycle)
                else:
                    t.step(0x1e6)  # 58d4 before58d8W; absorbs pending A5.
                t.W()
            _aw(t,4); t.P(0x216); _aw(t,60); _aw(t,4,5); _aw(t,56); t.P(0x276); _aw(t,2,5); _aw(t,2,13); _aw(t,7); t.F(0x246,4)
        elif scene==2:
            _aw(t,120); t.F(0x336,4); [t.T(4) for _ in range(8)]; _aw(t,180); [t.T(4) for _ in range(8)]; _aw(t,12); t.F(0x126,8); _aw(t,120)
            for i in range(80): t.A(8); t.W(); (t.step(0x306) if i>=64 else None)
        elif scene==3:
            t.A(60); t.P(0x0f6); t.W();
            for i in range(25): t.A(2); (t.step(0x156) if i>=12 else None); t.W()
            _aw(t,20); t.X(); t.A(120); t.P(0x0f6); t.W(); t.X(); _aw(t,2,90)
        elif scene in (4,5,6,7):
            _aw(t,60 if scene==4 else 75); t.B(); t.A(60); t.P(0x156); t.W()
            if scene==4: _aw(t,2,25); _aw(t,2,12); _aw(t,4,4)
            if scene==5: _aw(t,4,26)
            if scene==6:
                _aw(t,3,19)
                for si in range(25): t.T(2*abs((si>>2)-1)+1)
            if scene==7: _aw(t,2,25); _aw(t,2,31)
            t.A(4); t.P(0x0f6); t.W(); t.X(); _aw(t,120); t.X(); _aw(t,2,90)
        elif scene==8:
            _aw(t,75); t.B(); t.A(60); t.P(0x0f6); t.W(); _aw(t,2,42); t.X(); _aw(t,80); _aw(t,2,90)
        elif scene==9:
            _aw(t,75); t.B(); t.A(60); t.P(0x186); t.W(); _aw(t,4,16); t.X(); _aw(t,3,40); _aw(t,60)
        elif scene==10:
            _aw(t,420); t.B(); t.A(60); t.P(0x0f6); t.W(); _aw(t,2,8); _aw(t,2,32); _aw(t,2,2); t.X(); _aw(t,2); _aw(t,2,90); _aw(t,120); t.X(); t.X(); _aw(t,60)
        else:
            t.B(); t.A(60); t.P(0x306,4); t.P(0x126,4); t.W(); _aw(t,60)
            for i in range(64): t.A(10); t.W(); (t.step(0x336) if i>=48 else None)
            _aw(t,8); _aw(t,120); [t.T(2) for _ in range(8)]; t.events["disable"]=t.irq_offset; t.T(300); [t.T(2) for _ in range(8)]; t.events["fade40"]=t.irq_offset; t.P(0x306,4)
            #8949 calls4fe2 EVEN after final scene already reached black:
            #one unchanged4f0d still requests/waits1 before896f AH2(20).
            t.P(0x306,1); t.events["fade20"]=t.irq_offset; t.events["exit"]=t.irq_offset
    return t

def known_event_offsets(**conditions): return render_timeline(**conditions).events

def self_test():
    c=Countdown(1); assert c.until_zero()==5; c.irq(5); assert c.value==0
    p,n=palette_366_step(bytes(48),bytes([15])*48,0); assert n==1 and p[0]==1 and p[12]==1
    assert all(len(p)==48 and max(p)<=15 for p in PALETTES.values())
    assert len(WAIT_53A9_REQUESTS)==15 and sum(WAIT_53A9_REQUESTS)==16
    # Independent single-IRQ oracle, including saturation and phase retention.
    for value in (0,1,4,60,65535):
        for phase in range(256):
            c=Countdown(value,phase); v=value; p=phase
            for _ in range(32):
                p+=53
                if p>=256: p-=256; v=max(0,v-1)
                c.irq(); assert (c.value,c.phase)==(v,p)
    # 4f0d firstwait absorbs pending A60, NOT60 plus a separate wait1.
    overlap=Timeline(Countdown()); overlap.A(60); overlap.P(0x306)
    assert overlap.irq_offset==295 and overlap.timer.value==0
    for maximum in range(16):
        t=Timeline(palette=bytes([maximum])*48); t.P(0x306,4)
        assert t.irq_offset==maximum*25+5
    a=render_timeline(); assert set(a.events)=={x[0] for x in CONTROL_SITES}; assert a.events["disable"]<a.events["fade40"]<=a.events["fade20"]==a.events["exit"]
    assert a.scene_entries[1][2]==4225  # independent existing full preview IRQ budget
    b=render_timeline(); assert a.events==b.events and len(a.scene_entries)==12
    print("PASS opening scene timing: events",a.events,"scene entries",[x[2] for x in a.scene_entries])
if __name__=="__main__": self_test()
