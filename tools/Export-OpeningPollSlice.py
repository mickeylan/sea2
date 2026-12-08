"""Source-authenticated diagnostic control sidecar through all12 OPEN callbacks and conditional foreground cleanup.

Not a full-opening poll map. Successful zero-time release/flush calls and no
input assumed. Records ordered timer/palette/control operations, unlike visual
exports. Busy-loop poll intervals are conditional eligibility, NOT OS key timing.
"""
import argparse
import json
import struct
from pathlib import Path
from OpeningSceneTiming import Timeline, Countdown, PALETTES, palette_366_step
from OpeningSkipTiming import CODE, CODE_SHA, require
import hashlib

CALLS=((0x55ef,0x52a2),(0x52a8,0x51d5),(0x52b1,0x4f0d),
       (0x52bc,0x51d5),(0x52c5,0x4f0d),
       (0x51db,0x2e57),(0x51e0,0x3a56),(0x51e5,0x5059),
       (0x51ed,0x4a46),(0x51f2,0x5082),(0x51fa,0x50e4),(0x51ff,0x1a6d),
       (0x4fb0,0x4a5d),(0x564b,0x51d5),(0x564f,0x52cd),
       (0x52d3,0x51d5),(0x52dc,0x4f0d),(0x56ac,0x4fd9),
       (0x4fde,0x4fbc),(0x4fce,0x4f0d),(0x4fc7,0x4a5d),
       (0x56b3,0x51d5),(0x56b7,0x52e4),(0x52ea,0x4f0d),
       (0x57b2,0x52a2),(0x57b9,0x51d5),(0x57bd,0x52e4),(0x57c9,0x51d5),
       (0x57d2,0x4a36),(0x57da,0x4a46),(0x5861,0x510d),(0x586b,0x510d),
       (0x5115,0x5082),(0x5121,0x50e4),(0x5126,0x1a6d),(0x4a3b,0x1a60),
       (0x5875,0x4a46),(0x58c0,0x4dc8),(0x58c9,0x4dc8),
       (0x58d4,0x4f0d),(0x58d8,0x510d),
       (0x58e6,0x4a46),(0x593d,0x510d),(0x5946,0x4f0d),
       (0x5952,0x4a46),(0x5984,0x510d),(0x598e,0x4a46),(0x59b3,0x510d),
       (0x59c1,0x4a46),(0x5a81,0x510d),(0x5a8a,0x4f0d),
       (0x5a98,0x4a46),(0x5b1a,0x510d),(0x5b2e,0x4a46),(0x5bad,0x510d),
       (0x5bbe,0x4a46),(0x5ce2,0x510d),(0x5ced,0x516d),
       (0x5177,0x2e57),(0x517c,0x3a56),(0x5181,0x5059),
       (0x518b,0x4a46),(0x5190,0x5082),(0x519c,0x50e4),(0x51a1,0x1a6d),(0x51ad,0x4f0d),
       (0x6081,0x4a46),(0x60b7,0x510d),(0x60c2,0x516d),(0x615c,0x5131),
       (0x616a,0x4a46),(0x61c9,0x510d),(0x620e,0x5131),(0x621c,0x4a46),
       (0x6249,0x510d),(0x6254,0x516d),(0x625c,0x4a46),(0x62da,0x510d),
       (0x62e4,0x4a46),(0x632b,0x510d),(0x6339,0x4f0d),
       (0x513a,0x2e57),(0x513f,0x3a56),(0x5144,0x5059),(0x514c,0x4a46),
       (0x5151,0x5082),(0x515d,0x50e4),(0x5162,0x1a6d),
       (0x635b,0x4a46),(0x645d,0x4f0d),(0x6465,0x510d),(0x6472,0x4a46),
       (0x6567,0x4f0d),(0x656b,0x510d),(0x657f,0x4a46),(0x6606,0x510d),
       (0x6620,0x53a9),(0x6628,0x4a46),(0x6631,0x4f0d),(0x66ed,0x510d),
       (0x6707,0x53a9),(0x6711,0x4a46),(0x679d,0x510d),
       (0x53ef,0x5131),(0x53fd,0x4a46),(0x5434,0x510d),
       (0x545e,0x5131),(0x5472,0x4a46),(0x54aa,0x510d),
       (0x54d2,0x5131),(0x54e3,0x4a46),(0x5521,0x510d),
       (0x67bc,0x4a46),(0x680c,0x510d),(0x6810,0x552c),(0x6818,0x4a46),
       (0x6821,0x4f0d),(0x6891,0x510d),(0x68a9,0x4a46),(0x6923,0x510d),
       (0x6936,0x4a46),(0x69be,0x510d),(0x69d5,0x4a46),(0x6a4f,0x510d),
       (0x6a64,0x4a46),(0x6aaf,0x4f0d),(0x6ab7,0x510d),(0x6ad1,0x53a9),
       (0x6ad9,0x4a46),(0x6b91,0x510d),(0x6bab,0x53a9),(0x6bb5,0x4a46),
       (0x6c46,0x510d),(0x5532,0x5131),(0x553b,0x4f0d),(0x5544,0xa10))
ANCHORS={0x52a2:'eb07b80400',0x52ab:'8d1ea602',0x52b8:'b83c00',
         0x52bf:'8d1ed602',0x51f5:'3c1b75040ee8e7fe',
         0x4fab:'b80100900ee8aafa',0x5647:'b87800',0x56af:'b87800',
         0x57b5:'b87800',0x57c5:'b83c00',0x52cf:'b80400',
         0x52d6:'8d1e0603',0x52e4:'8d1e0603',0x4fd9:'8d1ef600',
         0x4fc2:'b80100',0x2e57:'b40dcd21cb',0x57d5:'b80400',
         0x5118:'3c0d74043c207504',0x4a36:'2bc050900e',0x5864:'c70666030000',
         0x5870:'b80500',0x58b5:'83fe5a7314',0x58ba:'8d1eb601',
         0x58c3:'8d1eb601',0x58ce:'8d1ee601',0x58db:'4683fe6a728f',
         0x58e1:'b80400',0x5940:'8d1e1602',0x594d:'b83c00',0x5989:'b80400',
         0x59bc:'b83800',0x5a84:'8d1e7602',0x5a93:'b80200',0x5b29:'b80200',
         0x59b6:'4683fe0572cd',0x5b1d:'4683fe057303',0x5bb0:'4683fe0e7303',
         0x5bb9:'b80700',0x5ce5:'b804008d1e4602',0x5cf0:'5e5fcb',
         0x5193:'3c0d74043c207504',0x5154:'3c0d74043c207504',
         0x607c:'b87800',0x60ba:'b804008d1e3603',0x6158:'b80400',
         0x615f:'4683fe0872b6',0x6165:'b8b400',0x620a:'b80400',
         0x6211:'4683fe0872cb',0x6217:'b80c00',0x624c:'b808008d1e2601',
         0x6257:'b87800',0x62df:'b80800',0x632e:'83fe4072098d1e0603',
         0x633c:'4683fe50729d',0x634d:'cb',
         0x53eb:'b80100',0x53f3:'83fe047cda',0x53f8:'b80100',
         0x545a:'b80100',0x5464:'837efe047cd2',0x546d:'b80100',
         0x54ce:'b80100',0x54d8:'837efe047cd4',0x54de:'b80200',
         0x6356:'b83c00',0x655b:'837efe0c7c098d1e5601',
         0x6571:'837efe197d03',0x657a:'b81400',0x6623:'b87800',
         0x662b:'8d1ef600',0x67a1:'83fe5a7d03',0x5529:'ca0400',
         0x67b7:'b83c00',0x6813:'b83c00',0x681b:'8d1e5601',
         0x68a4:'b80200',0x6927:'83fe197303',0x6931:'b80200',
         0x69c6:'83fe0c7303',0x69d0:'b80400',0x6a57:'83fe047303',
         0x6a5f:'b80400',0x6ad4:'b87800',0x6bb0:'b80200',
         0x6c4a:'83fe5a7303',0x6c57:'cb',0x552c:'eb07b80400',0x5535:'8d1e0603'}

# Source callsites for cb5..8; operations omit only zero-time drawing/resource calls.
# a=request, w=510d, p=4f0d convergence, b=552c, x=53a9.
def aw(n,a,w):return [('a',n,a),('w',w)]
def loop(n,a,w,counts):return [op for amount in counts for op in aw(amount if n is None else n,a,w)]
LATE_RECIPES={
 5:aw(75,0x6c65,0x6cb5)+[('b',0x6cb9),('a',60,0x6cc1),('p',0x156,0x6cca),('w',0x6d3a)]
   +loop(4,0x6d52,0x6e04,range(26))+[('a',4,0x6e15),('p',0xf6,0x6e63),('w',0x6e6b),('x',0x6e85)]
   +aw(120,0x6e8d,0x6f45)+[('x',0x6f5f)]+loop(2,0x6f69,0x6ffa,range(90)),
 6:aw(75,0x7019,0x7069)+[('b',0x706d),('a',60,0x7075),('p',0x156,0x707e),('w',0x70ee)]
   +loop(3,0x7106,0x71b8,range(19))+loop(None,0x71d7,0x723b,[2*abs((i>>2)-1)+1 for i in range(25)])
   +[('a',4,0x7249),('p',0xf6,0x7297),('w',0x729f),('x',0x72b9)]
   +aw(120,0x72c1,0x7379)+[('x',0x7393)]+loop(2,0x739d,0x742e,range(90)),
 7:aw(75,0x744d,0x749d)+[('b',0x74a1),('a',60,0x74a9),('p',0x156,0x74b2),('w',0x7522)]
   +loop(2,0x753a,0x75b4,range(25))+loop(2,0x75c7,0x7679,range(31))
   +[('a',4,0x768a),('p',0xf6,0x76d8),('w',0x76e0),('x',0x76fa)]
   +aw(120,0x7702,0x77ba)+[('x',0x77d4)]+loop(2,0x77de,0x786f,range(90)),
 8:aw(75,0x788e,0x78fd)+[('b',0x7901),('a',60,0x7909),('p',0xf6,0x7912),('w',0x7948)]
   +loop(2,0x7952,0x7a64,range(42))+[('x',0x7a87)]+aw(80,0x7a8f,0x7b5a)+loop(2,0x7b64,0x7c6c,range(90)),
 9:aw(75,0x7c8b,0x7d3f)+[('b',0x7d43),('a',60,0x7d4b),('p',0x186,0x7d54),('w',0x7d8d)]
   +loop(4,0x7d97,0x7e06,range(16))+[('x',0x7e26)]+loop(3,0x7e30,0x7e76,range(40))+aw(60,0x7e84,0x7ea7),
 10:aw(420,0x7ebd,0x7f28)+[('b',0x7f2c),('a',60,0x7f34),('p',0xf6,0x7f3d),('w',0x7ffe)]
   +loop(2,0x802a,0x80a8,range(8))+loop(2,0x80bb,0x812f,range(32))
   +aw(2,0x8140,0x8144)+aw(2,0x814c,0x8168)+[('x',0x8182)]+aw(2,0x818a,0x81d4)
   +loop(2,0x81de,0x8265,range(90))+aw(120,0x8276,0x8354)+[('x',0x836e),('x',0x8388)]+aw(60,0x8390,0x83fb)}
for recipe in LATE_RECIPES.values():
    for op in recipe:
        kind,site=op[0],op[-1]
        CALLS+=((site,{'a':0x4a46,'w':0x510d,'p':0x4f0d,'b':0x552c,'x':0x53a9}[kind]),)
        if kind=='a' and site!=0x71d7:ANCHORS[site-5]='b8'+struct.pack('<H',op[1]).hex()+'900e'
        elif kind=='p':ANCHORS[site-6]='8d1e'+struct.pack('<H',op[1]).hex()+'900e'
ANCHORS.update({0x6e08:'83fe1a',0x6ffe:'83fe5a',0x71bc:'83fe13',0x723f:'83fe19',
  0x7432:'83fe5a',0x75b8:'83fe19',0x767d:'83fe1f',0x7873:'83fe5a',0x7a68:'83fe2a',0x7c70:'83fe5a',
  0x71c6:'8bc6d1e8d1e848900ee834d5d1e040',0x4706:'9933c22bc2cb',
  0x700b:'cb',0x743f:'cb',0x7880:'cb',0x7c7d:'cb',
  0x7e0a:'83fe107283',0x7e7a:'83fe2872ac',0x7eaf:'cb',
  0x80ac:'83fe08',0x8133:'83fe207303',0x8269:'83fe5a7303',0x8403:'cb'})

CALLS+=((0x8407,0x552c),(0x840f,0x4a46),(0x8418,0x5131),(0x8421,0x4f0d),
 (0x8450,0x5131),(0x8459,0x4f0d),(0x8461,0x510d),(0x8469,0x4a46),
 (0x84d3,0x510d),(0x84dd,0x4a46),(0x8524,0x510d),(0x8532,0x4f0d),
 (0x8540,0x4a46),(0x855f,0x510d),(0x8567,0x4a46),(0x85a3,0x510d),
 (0x85ff,0x5131),(0x860c,0x4be4),(0x8613,0x5131),(0x8657,0x5131),
 (0x8664,0x4c0b),(0x866e,0x4a5d),(0x8677,0x4f0d),(0x8949,0x4fe2),
 (0x4fe7,0x4fbc),(0x896f,0x4c0b))
ANCHORS.update({0x840a:'b83c00',0x8414:'b80400',0x841b:'8d1e0603',
 0x844c:'b80400',0x8453:'8d1e2601',0x8464:'b83c00',0x84d8:'b80a00',
 0x8527:'83fe3072098d1e3603',0x8536:'83fe40729d',0x853b:'b80800',
 0x8562:'b87800',0x85fb:'b80200',0x8603:'83fe0872a0',0x8608:'2ac0',
 0x860f:'b82c01',0x8653:'b80200',0x865b:'83fe0872cc',0x8660:'b028',
 0x8669:'b80400',0x8671:'8d1e0603',0x8680:'cb',0x4fe2:'8d1e0603',
 0x4fea:'cb',0x896b:'b014'})

def validate(code,identity=True):
    if identity:require(hashlib.sha256(code).hexdigest()==CODE_SHA,'fixed local code identity')
    for site,target in CALLS:
        at=site-0x200
        require(code[at]==0xe8 and site+3+struct.unpack_from('<h',code,at+1)[0]==target,'source call%x'%site)
    for site,text in ANCHORS.items():
        raw=bytes.fromhex(text);require(code[site-0x200:site-0x200+len(raw)]==raw,'source anchor%x'%site)

def render(full=False,cb1_entry=False,cb1_scroll=False,cb1_full=False,cb2=False,cb3=False,cb4=False,through=4):
    t=Timeline(Countdown(),bytes(48));records=[];root=0x55ef;invocation=0
    def emit(kind,site,**extra):
        records.append(dict(order=len(records),irq=t.irq_offset,kind=kind,site=site,rootCallSite=root,
            f1=t.timer.value,phase=t.timer.phase,palette=list(t.palette),**extra))
    def palette_step(target,site):
        changed=t.palette!=PALETTES[target]
        t.palette=bytes(a+(a<b)-(a>b) for a,b in zip(t.palette,PALETTES[target]))
        emit('palette-step',site,target=target,changed=changed)
        t.A(1);emit('request',0x4fb0,amount=1,callee=0x4a5d)
        emit('non-input-wait-begin',0x4a64)
        t.W();emit('non-input-wait-end',0x4a64)
        return changed
    def escape_wait(amount,caller):
        nonlocal invocation
        invocation+=1
        emit('helper-entry',caller,helper=0x51d5,invocation=invocation)
        for site,target,kind in ((0x51db,0x2e57,'opaque-dos-disk-reset-call'),
                                 (0x51e0,0x3a56,'opaque-keyboard-drain-call'),
                                 (0x51e5,0x5059,'opaque-input-release-call')):
            emit(kind,site,target=target)
        t.A(amount);emit('request',0x51ed,amount=amount)
        emit('poll-interval-begin',0x51f2,helper=0x51d5,acceptedAl=[27],rejectedSkipAl=[13,32])
        t.W()
        # Poll precedes F1 zero-test, so final zero snapshot is eligible too.
        emit('poll-interval-end',0x51f2,helper=0x51d5,acceptedAl=[27],rejectedSkipAl=[13,32])
    def logo():
        emit('slice-entry',0x52a2)
        while palette_step(0x2a6,0x52b1):escape_wait(4,0x52a8)
        escape_wait(60,0x52bc)
        while palette_step(0x2d6,0x52c5):pass
        emit('slice-return',0x52cc)
    logo()
    if full:
        root=0x564b;escape_wait(120,0x564b)
        root=0x564f
        while palette_step(0x306,0x52dc):escape_wait(4,0x52d3)
        root=0x56ac
        while palette_step(0x0f6,0x4fce):
            t.A(1);emit('request',0x4fc7,amount=1,callee=0x4a5d)
            emit('non-input-wait-begin',0x4a64)
            t.W();emit('non-input-wait-end',0x4a64)
        root=0x56b3;escape_wait(120,0x56b3)
        root=0x56b7
        while palette_step(0x306,0x52ea):pass
        root=0x57b2;logo()
        root=0x57b9;escape_wait(120,0x57b9)
        root=0x57bd
        while palette_step(0x306,0x52ea):pass
        root=0x57c9;escape_wait(60,0x57c9)
        emit('callback-return',0x57cd)
    if cb1_entry:
        require(full,'cb1 entry requires complete cb0 prefix')
        root=0x57d2;t.timer=Countdown();emit('timer-reset',0x57d2,callee=0x4a36)
        root=0x57da;t.A(4);emit('request',0x57da,amount=4)
        for caller in (0x5861,0x586b):
            root=caller;invocation+=1
            emit('helper-entry',caller,helper=0x510d,invocation=invocation)
            emit('poll-interval-begin',0x5115,helper=0x510d,acceptedAl=[13,32],rejectedSkipAl=[27])
            t.W()
            emit('poll-interval-end',0x5115,helper=0x510d,acceptedAl=[13,32],rejectedSkipAl=[27])
        emit('slice-return',0x586e)
    if cb1_scroll:
        require(cb1_entry,'scroll requires cb1-entry')
        cycle=0
        for frame in range(106):
            root=0x5875;t.A(5);emit('request',0x5875,amount=5,frame=frame)
            if frame<90:
                for site in (0x58c0,0x58c9):
                    root=site;before=cycle
                    t.palette,cycle=palette_366_step(t.palette,PALETTES[0x1b6],cycle)
                    emit('palette-366-step',site,target=0x1b6,cycle=before,frame=frame)
            else:
                root=0x58d4;palette_step(0x1e6,0x58d4)
            root=0x58d8;invocation+=1
            emit('helper-entry',0x58d8,helper=0x510d,invocation=invocation,frame=frame)
            emit('poll-interval-begin',0x5115,helper=0x510d,acceptedAl=[13,32],frame=frame)
            t.W()
            emit('poll-interval-end',0x5115,helper=0x510d,acceptedAl=[13,32],frame=frame)
        emit('slice-return',0x58e1)
    if cb1_full:
        require(cb1_scroll,'fullcb1 requires scroll')
        def request(amount,site):
            nonlocal root
            root=site;t.A(amount);emit('request',site,amount=amount)
        def wait(site):
            nonlocal root,invocation
            root=site;invocation+=1
            emit('helper-entry',site,helper=0x510d,invocation=invocation)
            emit('poll-interval-begin',0x5115,helper=0x510d,acceptedAl=[13,32])
            t.W();emit('poll-interval-end',0x5115,helper=0x510d,acceptedAl=[13,32])
        request(4,0x58e6);wait(0x593d)
        root=0x5946
        while palette_step(0x216,0x5946):pass
        request(60,0x5952);wait(0x5984)
        for _ in range(5):request(4,0x598e);wait(0x59b3)
        request(56,0x59c1);wait(0x5a81)
        root=0x5a8a
        while palette_step(0x276,0x5a8a):pass
        for _ in range(5):request(2,0x5a98);wait(0x5b1a)
        for _ in range(13):request(2,0x5b2e);wait(0x5bad)
        request(7,0x5bbe);wait(0x5ce2)
        root=0x5ced;invocation+=1
        emit('helper-entry',0x5ced,helper=0x516d,invocation=invocation)
        for site,target,kind in ((0x5177,0x2e57,'opaque-dos-disk-reset-call'),
                                 (0x517c,0x3a56,'opaque-keyboard-drain-call'),
                                 (0x5181,0x5059,'opaque-input-release-call')):
            emit(kind,site,target=target)
        while palette_step(0x246,0x51ad):
            t.A(4);emit('request',0x518b,amount=4)
            emit('poll-interval-begin',0x5190,helper=0x516d,acceptedAl=[13,32])
            t.W();emit('poll-interval-end',0x5190,helper=0x516d,acceptedAl=[13,32])
        emit('callback-return',0x5cf2)
    if cb2:
        require(cb1_full,'cb2 requires fullcb1')
        def prepared(amount,site,target=None):
            nonlocal root,invocation
            root=site;invocation+=1;helper=0x5131 if target is None else 0x516d
            emit('helper-entry',site,helper=helper,invocation=invocation)
            prep=(0x513a,0x513f,0x5144) if target is None else (0x5177,0x517c,0x5181)
            for addr,callee,kind in zip(prep,(0x2e57,0x3a56,0x5059),
                ('opaque-dos-disk-reset-call','opaque-keyboard-drain-call','opaque-input-release-call')):
                emit(kind,addr,target=callee)
            def body():
                addr=0x514c if target is None else 0x518b
                t.A(amount);emit('request',addr,amount=amount)
                addr=0x5151 if target is None else 0x5190
                emit('poll-interval-begin',addr,helper=helper,acceptedAl=[13,32])
                t.W();emit('poll-interval-end',addr,helper=helper,acceptedAl=[13,32])
            if target is None:body()
            else:
                while palette_step(target,0x51ad):body()
        request(120,0x6081);wait(0x60b7);prepared(4,0x60c2,0x336)
        for _ in range(8):prepared(4,0x615c)
        request(180,0x616a);wait(0x61c9)
        for _ in range(8):prepared(4,0x620e)
        request(12,0x621c);wait(0x6249);prepared(8,0x6254,0x126)
        request(120,0x625c);wait(0x62da)
        for frame in range(80):
            request(8,0x62e4);wait(0x632b)
            if frame>=64:
                root=0x6339;palette_step(0x306,0x6339)
        emit('callback-return',0x634d)
    if cb3:
        require(cb2,'cb3 requires cb2')
        def converge(target,site):
            nonlocal root
            root=site
            while palette_step(target,site):pass
        def transition(site):
            nonlocal root
            root=site;emit('transition-entry',site,callee=0x53a9)
            for h,a,w,n in ((0x53ef,0x53fd,0x5434,1),(0x545e,0x5472,0x54aa,1),(0x54d2,0x54e3,0x5521,2)):
                for _ in range(4):prepared(1,h)
                request(n,a);wait(w)
            root=site;emit('transition-return',0x5529)
        request(60,0x635b);converge(0xf6,0x645d);wait(0x6465)
        for frame in range(25):
            request(2,0x6472)
            if frame>=12:
                root=0x6567;palette_step(0x156,0x6567)
            wait(0x656b)
        request(20,0x657f);wait(0x6606);transition(0x6620)
        request(120,0x6628);converge(0xf6,0x6631);wait(0x66ed);transition(0x6707)
        for _ in range(90):request(2,0x6711);wait(0x679d)
        emit('callback-return',0x67ae)
    if cb4:
        require(cb3,'cb4 requires cb3')
        request(60,0x67bc);wait(0x680c)
        root=0x6810;emit('slice-entry',0x552c)
        while True:
            root=0x6810
            if not palette_step(0x306,0x553b):break
            prepared(4,0x5532)
        root=0x6810;emit('opaque-display-clear-call',0x5544,target=0xa10)
        emit('slice-return',0x5547)
        request(60,0x6818);converge(0x156,0x6821);wait(0x6891)
        for frames,amount,a,w in ((25,2,0x68a9,0x6923),(12,2,0x6936,0x69be),(4,4,0x69d5,0x6a4f)):
            for _ in range(frames):request(amount,a);wait(w)
        request(4,0x6a64);converge(0xf6,0x6aaf);wait(0x6ab7);transition(0x6ad1)
        request(120,0x6ad9);wait(0x6b91);transition(0x6bab)
        for _ in range(90):request(2,0x6bb5);wait(0x6c46)
        emit('callback-return',0x6c57)
    if through>4:
        require(cb4 and through in range(5,12),'late callbacks require fullcb4 prefix')
        for callback in range(5,min(through,10)+1):
            for op in LATE_RECIPES[callback]:
                kind,site=op[0],op[-1]
                if kind=='a':request(op[1],site)
                elif kind=='w':wait(site)
                elif kind=='p':converge(op[1],site)
                elif kind=='x':transition(site)
                elif kind=='b':
                    root=site;emit('slice-entry',0x552c)
                    while True:
                        root=site
                        if not palette_step(0x306,0x553b):break
                        prepared(4,0x5532)
                    root=site;emit('opaque-display-clear-call',0x5544,target=0xa10)
                    emit('slice-return',0x5547)
                else:raise AssertionError('unknown source operation')
            emit('callback-return',{5:0x700b,6:0x743f,7:0x7880,8:0x7c7d,9:0x7eaf,10:0x8403}[callback])
            assert t.irq_offset=={5:24067,6:27811,7:31224,8:34124,9:36527,10:41746}[callback]
    if through==11:
        root=0x8407;emit('slice-entry',0x552c)
        while True:
            root=0x8407
            if not palette_step(0x306,0x553b):break
            prepared(4,0x5532)
        root=0x8407;emit('opaque-display-clear-call',0x5544,target=0xa10)
        request(60,0x840f)
        for target,site,h in ((0x306,0x8421,0x8418),(0x126,0x8459,0x8450)):
            while True:
                root=site
                if not palette_step(target,site):break
                prepared(4,h)
        wait(0x8461);request(60,0x8469);wait(0x84d3)
        for frame in range(64):
            request(10,0x84dd);wait(0x8524)
            if frame>=48:
                root=0x8532;palette_step(0x336,0x8532)
        request(8,0x8540);wait(0x855f);request(120,0x8567);wait(0x85a3)
        for _ in range(8):prepared(2,0x85ff)
        assert t.irq_offset==47006
        root=0x860c;emit('music-repeat-disable',0x860c)
        prepared(300,0x8613)
        for _ in range(8):prepared(2,0x8657)
        assert t.irq_offset==48536
        root=0x8664;emit('music-fade-request',0x8664,duration=40)
        while True:
            root=0x8677
            if not palette_step(0x306,0x8677):break
            request(4,0x866e);emit('non-input-wait-begin',0x4a66)
            t.W();emit('non-input-wait-end',0x4a66)
        emit('callback-return',0x8680)
        root=0x8949
        while palette_step(0x306,0x4fce):
            request(1,0x4fc7);emit('non-input-wait-begin',0x4a66)
            t.W();emit('non-input-wait-end',0x4a66)
        assert t.irq_offset==48921
        root=0x896f;emit('music-fade-request',0x896f,duration=20)
        emit('conditional-foreground-end',0x897c)
    return records

# Fixed little-endian runtime projection; every JSON record/optional field is
# retained. -1 means absent (distinct from zero/false). AL arrays use bits
# Enter=1, Space=2, Escape=4. No wall-clock or input is introduced here.
RUNTIME_KINDS=(
    'slice-entry','palette-step','request','non-input-wait-begin','non-input-wait-end',
    'helper-entry','opaque-dos-disk-reset-call','opaque-keyboard-drain-call',
    'opaque-input-release-call','poll-interval-begin','poll-interval-end','slice-return',
    'callback-return','timer-reset','palette-366-step','transition-entry',
    'transition-return','opaque-display-clear-call','music-repeat-disable',
    'music-fade-request','conditional-foreground-end')
RUNTIME_FIELDS=('order','irq','kind','site','rootCallSite','f1','phase','helper',
    'invocation','target','changed','amount','callee','frame','cycle','duration',
    'acceptedAl','rejectedSkipAl')

def runtime_sidecar(records):
    raw=bytearray(b'S2OPPOL1'+bytes.fromhex(CODE_SHA)+struct.pack('<I',len(records)))
    def mask(values):
        require(values in ([13,32],[27]),'runtime AL set')
        return sum({13:1,32:2,27:4}[v] for v in values)
    for record in records:
        require(set(record)<=set(RUNTIME_FIELDS)|{'palette'},'runtime field coverage')
        values=[]
        for field in RUNTIME_FIELDS:
            value=record.get(field,-1)
            if field=='kind':value=RUNTIME_KINDS.index(value)
            elif field in ('acceptedAl','rejectedSkipAl') and value!=-1:value=mask(value)
            values.append(int(value))
        raw+=struct.pack('<18i48B',*values,*record['palette'])
    # Exact round trip, including absent-vs-false/zero fields; no lossy poll map.
    decoded=[]
    for offset in range(44,len(raw),120):
        values=struct.unpack_from('<18i48B',raw,offset);record={}
        for field,value in zip(RUNTIME_FIELDS,values):
            if value==-1:continue
            if field=='kind':value=RUNTIME_KINDS[value]
            elif field=='changed':value=bool(value)
            elif field in ('acceptedAl','rejectedSkipAl'):
                value=[al for bit,al in ((1,13),(2,32),(4,27)) if value&bit]
            record[field]=value
        record['palette']=list(values[18:]);decoded.append(record)
    require(decoded==records,'runtime all-field round trip')
    return bytes(raw)

def test(records):
    # Independent IRQ tick oracle reconstructs palette-change count and waits.
    value=phase=irq=0
    def wait(amount):
        nonlocal value,phase,irq
        value=(value+amount)&65535;phase=0
        while value:
            irq+=1;phase+=53
            if phase>=256:phase-=256;value-=1
    changes=max(PALETTES[0x2a6]);delta=max(abs(a-b) for a,b in zip(PALETTES[0x2a6],PALETTES[0x2d6]))
    for _ in range(changes):wait(1);wait(4)
    wait(1);wait(60)
    for _ in range(delta+1):wait(1)
    assert records[-1]['irq']==irq and records[-1]['phase']==phase
    assert records[-1]['palette']==list(PALETTES[0x2d6])
    begins=[r for r in records if r['kind']=='poll-interval-begin']
    ends=[r for r in records if r['kind']=='poll-interval-end']
    assert len(begins)==len(ends)==changes+1
    assert all(r['acceptedAl']==[27] and r['rejectedSkipAl']==[13,32] for r in begins+ends)
    for begin,end in zip(begins,ends):
        assert begin['f1'] in (4,60) and end['f1']==0 and end['irq']>begin['irq']
        assert begin['palette']==end['palette']
    assert all(r['order']==i for i,r in enumerate(records))
    assert records[0]['irq']==0 and not any('acceptedAl' in r for r in records if r['kind'].startswith('non-input'))
    return len(begins)

def test_states(records):
    # Replay recorded request/wait semantics with literal per-IRQ arithmetic;
    # no Timeline/Countdown/ceiling helper, verify EVERY saved state.
    irq=value=phase=0;palette=[0]*48
    for order,r in enumerate(records):
        if r['kind']=='palette-step':
            target=list(PALETTES[r['target']]);changed=palette!=target
            for i in range(48):
                if palette[i]<target[i]:palette[i]+=1
                elif palette[i]>target[i]:palette[i]-=1
            assert r['changed']==changed
        elif r['kind']=='palette-366-step':
            target=PALETTES[r['target']]
            for i in range(r['cycle']%12,48,12):
                if palette[i]<target[i]:palette[i]+=1
                elif palette[i]>target[i]:palette[i]-=1
        elif r['kind']=='timer-reset':value=phase=0
        elif r['kind']=='request':value=(value+r['amount'])%65536;phase=0
        elif r['kind'] in ('non-input-wait-end','poll-interval-end'):
            while value:
                irq+=1;phase+=53
                if phase>=256:phase-=256;value-=1
        assert (r['order'],r['irq'],r['f1'],r['phase'],r['palette'])==(order,irq,value,phase,palette)
    return len(records)

if __name__=='__main__':
    code=CODE.read_bytes();validate(code);negatives=0
    for site in sorted(set(ANCHORS)|{s for s,_ in CALLS}):
        bad=bytearray(code);bad[site-0x200]^=1
        try:validate(bad,False)
        except ValueError:negatives+=1
        else:raise AssertionError('source mutation accepted')
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--cb0',action='store_true');parser.add_argument('--cb1-entry',action='store_true');parser.add_argument('--cb1-scroll',action='store_true');parser.add_argument('--cb1',action='store_true');parser.add_argument('--cb2',action='store_true');parser.add_argument('--cb3',action='store_true');parser.add_argument('--cb4',action='store_true');parser.add_argument('--through',type=int,choices=range(5,12));args=parser.parse_args()
    records=render();polls=test(records)
    scope='52a2'
    if args.cb0:
        records=render(True);scope='cb0'
        assert records[-1]['irq']==4225 and records[-1]['palette']==[0]*48
        assert all(r['order']==i for i,r in enumerate(records))
        begins=[r for r in records if r['kind']=='poll-interval-begin']
        ends=[r for r in records if r['kind']=='poll-interval-end']
        assert len(begins)==len(ends)==51
        for a,b in zip(begins,ends):
            assert a['acceptedAl']==b['acceptedAl']==[27] and b['irq']>a['irq']
            assert b['f1']==0 and a['palette']==b['palette']
        polls=len(begins)
    if args.cb1_entry:
        records=render(True,True);scope='cb1-entry'
        accepted=[r for r in records if r.get('acceptedAl')==[13,32]]
        assert [(r['irq'],r['f1']) for r in accepted]==[(4225,4),(4245,0),(4245,0),(4245,0)]
        assert records[-1]['irq']==4245 and records[-1]['palette']==[0]*48
        assert not any(r['kind'].startswith('opaque') for r in records[919:])
        polls=len([r for r in records if r['kind']=='poll-interval-begin'])
    if args.cb1_scroll:
        records=render(True,True,True);scope='cb1-scroll'
        assert records[-1]['irq']==4225+2734
        begins=[r for r in records if r['kind']=='poll-interval-begin' and 'frame' in r]
        assert len(begins)==106 and sum(r['f1']==5 for r in begins)==90 and sum(r['f1']==0 for r in begins)==16
        assert len([r for r in records if r['kind']=='palette-366-step'])==180
        polls=len([r for r in records if r['kind']=='poll-interval-begin'])
    if args.cb1:
        records=render(True,True,True,True);scope='cb1'
        assert records[-1]['irq']==8319 and records[-1]['site']==0x5cf2
        assert records[-1]['palette']==list(PALETTES[0x246])
        final=[r for r in records if r['kind']=='poll-interval-begin' and r.get('helper')==0x516d]
        assert len(final)==15 and all(r['f1']==4 for r in final)
        assert not any(r['site']>0x5cf2 for r in records)
        polls=len([r for r in records if r['kind']=='poll-interval-begin'])
    if args.cb2:
        records=render(True,True,True,True,True);scope='cb2'
        assert records[-1]['irq']==14972 and records[-1]['site']==0x634d
        assert records[-1]['palette']==list(PALETTES[0x306])
        begins=[r for r in records if r['kind']=='poll-interval-begin' and r['order']>=1887]
        assert sum(r['helper']==0x5131 for r in begins)==16
        assert sum(r['helper']==0x510d for r in begins)==84
        assert {r['helper'] for r in begins}=={0x510d,0x5131,0x516d}
        polls=len([r for r in records if r['kind']=='poll-interval-begin'])
    if args.cb3:
        records=render(True,True,True,True,True,True);scope='cb3'
        assert records[-1]['irq']==17464 and records[-1]['site']==0x67ae
        begins=[r for r in records if r['kind']=='poll-interval-begin' and r['order']>=2626]
        assert sum(r['helper']==0x5131 for r in begins)==24
        assert sum(r['helper']==0x510d for r in begins)==124
        assert all(r['f1']==0 for r in begins if r['rootCallSite'] in (0x6465,0x66ed))
        polls=len([r for r in records if r['kind']=='poll-interval-begin'])
    if args.cb4:
        records=render(True,True,True,True,True,True,True);scope='cb4'
        assert records[-1]['irq']==20694 and records[-1]['site']==0x6c57
        begins=[r for r in records if r['kind']=='poll-interval-begin' and r['order']>=3467]
        assert sum(r['helper']==0x5131 for r in begins)==39
        assert sum(r['helper']==0x510d for r in begins)==141
        assert all(r['f1']==0 for r in begins if r['rootCallSite'] in (0x6891,0x6ab7))
        polls=len([r for r in records if r['kind']=='poll-interval-begin'])
    if args.through is not None:
        records=render(True,True,True,True,True,True,True,args.through);scope='cb'+str(args.through)
        assert records[-1]['palette']==list(PALETTES[0x306 if args.through==11 else 0x186 if args.through==9 else 0xf6])
        transitions=[r for r in records if r['kind']=='transition-entry' and r['rootCallSite']>=0x6c58]
        assert len(transitions)=={5:2,6:4,7:6,8:7,9:8,10:11,11:11}[args.through]
        polls=len([r for r in records if r['kind']=='poll-interval-begin'])
        if args.through==11:
            assert len(records)==11069 and polls==1768
            controls=[(r['kind'],r['irq'],r.get('duration')) for r in records if r['kind'].startswith('music-')]
            assert controls==[('music-repeat-disable',47006,None),('music-fade-request',48536,40),('music-fade-request',48921,20)]
            assert not any(r['kind']=='poll-interval-begin' and r['irq']>=48536 for r in records)
            fade=[r for r in records if r['kind']=='palette-step' and r['site']==0x51ad and r['rootCallSite']==0x5ced]
            assert [r['irq'] for r in fade]==[7939+25*i for i in range(16)]
            assert records[-1]['irq']==48921 # NOT driverstop48934 or audible chip release
    verified_states=test_states(records)
    output=Path('Builds/OriginalUiEvidence/opening-poll-slice-%s.json'%scope)
    output.write_text(json.dumps(dict(format='sea2.opening.poll-slice.v1',scope=scope+' only',
        sourceSha256=CODE_SHA,records=records,sourceMutationNegatives=negatives,independentStateChecks=verified_states,
        limitations=['no OS timing;conditional busy-loop eligibility only','DOS disk-reset/keyboard-drain/input-release calls assumed successful zero-time',
        'input normalized AL already supplied','outside selected scope NOT covered','NOT runtime skip'],runtimeSkipComplete=False),indent=2)+'\n',encoding='utf-8')
    if args.through==11:
        runtime=runtime_sidecar(records)
        output.with_suffix('.bytes').write_bytes(runtime)
        print('PASS runtime projection:%d records exact all-field roundtrip/%d bytes/SHA256 %s'%(
            len(records),len(runtime),hashlib.sha256(runtime).hexdigest()))
    print('PASS source poll sidecar%s:%dordered records/%dpoll intervals/%dIRQ/%dsource mutation rejections;NOT runtime skip'%(scope,len(records),polls,records[-1]['irq'],negatives))
