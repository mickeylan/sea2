"""Exact bounded source seals only; no chat/sleep gameplay acceptance."""
from pathlib import Path
import hashlib
ROOT=Path('Builds/PortEntryEvidence')
def load(name,sha):
 b=(ROOT/name).read_bytes();assert hashlib.sha256(b).hexdigest()==sha,name;return b
def exact(b,base,pc,raw):
 v=bytes.fromhex(raw);assert b[pc-base:pc-base+len(v)]==v,hex(pc)
face=load('chat-generated-face7bb5.bin','1ed79b354526d9c5711be16dd03ee3b9c14c9ef97a32e76766c2918c415acccb')
exact(face,0x7bb5,0x7c95,'558bec83ec02568bd82ae4b104d3e805000a50')
exact(face,0x7bb5,0x7be2,'8b5efe0ee891ff')
parts=load('chat-face-source7b0a.bin','088d812fb1ba6030fc91a0e549a563ce378b53af538a0c7bb9f28db060a720da')
exact(parts,0x7b0a,0x7b86,'8b5e06a1da039a0e75ea0f')
reset=load('sleep-daily-reset71ad.bin','92c00f0ad0dd883ebb9bb100b150ceaaaef469d933c0cfc15b9b7014331c9f2f')
exact(reset,0x71ad,0x71ad,'803eae0cff7511')
exact(reset,0x71ad,0x71c6,'803eae0cff7523')
exact(reset,0x71ad,0x71f0,'803eae0cff750d')
activity=load('sleep-city-activitybc67.bin','cc180cf4d90ce334941c4b54c9558eadbe96b3f6f2deade6e0fe3956a20fbc18')
exact(activity,0xbc67,0xbc91,'0ee832fe')
end=load('sleep-city-day-end9877.bin','14d4de03dd8c59a7112a97e830976367d294aa880721fb44da895dffafbf9f6c')
exact(end,0x9877,0x9877,'c606ad0c00f606b00c807405c606ad0c18')
exact(end,0x9877,0x9887,'8026b30c7fc606b00c00fe06182e')
maintenance=load('sleep-day-maintenance9732.bin','48aff65a287aa1d3af3bbefd4751c90054123063c44e2249e4f378093ba45fcd')
exact(maintenance,0x9732,0x976d,'b805009ac44d00002bc2c0e804')
exact(maintenance,0x9732,0x97ed,'b03f9ae8590000')
exact(maintenance,0x9732,0x982e,'8bc60ee839ff46')
exact(maintenance,0x9732,0x9840,'83fe647288')
load('sleep-city-houra171.bin','5855a0cfae1ef35454c743a0c1b6c2d2aa2a8cb3db428156ef56949c741c06af')
print('PASS exact tavern continuation source domains/generatedfaceuses3DA-library/day-endCB0clear-CAD24/100port-RNGmaintenance/hourweather; static evidence ONLY: no KAO access, no sleep/date/RNG shortcut or playable-service claim')
