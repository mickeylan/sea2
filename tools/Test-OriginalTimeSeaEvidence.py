"""Validate arithmetic on ALREADY RETURNED source packet; no original file reads.
Not independent source identity verification. Provenance: REA default reply
session-msg-25728f2107644725d974fce5ef72c3081816fadc0d314fef365e9449e01a2dba.
"""
from pathlib import Path
import json
branches=[(0x1601a,'751c',0x16038),(0x16026,'7510',0x16038),(0x16044,'e8bcff',0x16003),(0x16049,'740d',0x16058),(0xfe3a,'eb4f',0xfe8b),(0xfe56,'7cec',0xfe44),(0xfe62,'eb18',0xfe7c),(0xfe6f,'e846ff',0xfdb8),(0xfe74,'7421',0xfe97),(0xfe7f,'7ce3',0xfe64),(0xfe85,'7cd3',0xfe5a),(0xfe90,'72aa',0xfe3c),(0x319f2,'e833fd',0x31728),(0x31a0d,'e818fd',0x31728),(0x31a28,'e8fdfc',0x31728),(0x319f7,'7442',0x31a3b),(0x31a12,'7427',0x31a3b),(0x31a2d,'740c',0x31a3b)]
# Branches use their own16bit code segment, not a flat signed address guess.
for at,raw,wanted in branches:
 b=bytes.fromhex(raw);segment=0xfea0 if 0x16000<=at<0x16100 else 0x2e090 if at>=0x30000 else 0
 got=segment+((at-segment+len(b)+int.from_bytes(b[1:],'little',signed=True))&65535)
 assert got==wanted,(hex(at),hex(got),hex(wanted))
 assert (segment+((at-segment+len(b)+int.from_bytes(bytes([b[1]^1])+b[2:],'little',signed=True))&65535))!=wanted
# CMP DX,1; SBB AX,AX; INC AX returns0 for remainder0; prior prose was inverted.
for remainder in range(400):
 ax=((0xffff if remainder<1 else 0)+1)&65535
 assert ax==int(remainder!=0)
for index in range(256):
 year=1500+index
 source_return=0 if year%4 else 0 if year%100 else int(year%400!=0)
 assert source_return==int(index in (0,200))
# The three direction call sites test AX and JE to the same continuation:
# zero means no need for further probe. h+1 then -2 gives original h-1.
for h in range(8):assert (((h+1)&7)-2)&7==(h+7)&7
report=dict(kind='RETURNED-PACKET-arithmetic-NOT-fresh-original-validation',main_source_sha256='16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806',branches=[dict(image=hex(a),raw=b,target=hex(t)) for a,b,t in branches],leap_raw='83fa011bc040',scheduler_entry_raw='5756eb4f',scheduler_tick_raw='fe063505803e35053f72aac606fb9b01',probe_raw=['8bc6fec0250700','8bc62c02250700'])
p=Path('Builds/TimeSeaStatic');p.mkdir(parents=True,exist_ok=True);(p/'returned-packet-audit.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print('PASS returned packet18relativebranches+18mutationnegatives/400SBBleapremainders/256years/8probeorders; NO fresh original read or identity verification')
