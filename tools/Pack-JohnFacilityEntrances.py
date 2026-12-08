"""Pack John's facility entrance resources from explicitly bounded static sources.

GRAPH.DAT and 1/2.PAT are hash-pinned authorized static inputs. SNR1.MES is
never read wholesale: only each requested pointer and at most 256 bytes through
its terminating NUL are read. Portraits come from already-authenticated local
banks; KAO.LZW is not accessed.
"""
from pathlib import Path
import hashlib, json, struct

ROOT = Path(__file__).resolve().parent.parent
ORIGINAL = Path("F:/test/DHH2")
OUT = ROOT / "Assets/StreamingAssets/OriginalCity/john-facility-entrances.bytes"
MANIFEST = ROOT / "Assets/StreamingAssets/OriginalCity/john-facility-entrances.manifest.json"
MAGIC = b"S2JFENT1"
GRAPH_SHA = "bbb0762c1452e56d40aebdcc9c03763159b6146b5aecdb904dbeaad9555b720a"
PAT_SHA = {"1.PAT":"c3c82e8b49a831619f0a27289f19e54b5b3f9fc301ca91b13924777a5fd9f00c",
           "2.PAT":"4629ba691c7ef9d2c7f4bc56c633f81286f9837cd8e8608e31b80fdb75853c22"}
MESSAGE_IDS = tuple(range(0x37,0x40)) + (0x57,0x58) + tuple(range(0x7d,0x80)) + (0x85,0x86) + tuple(range(0xb3,0xbd))
DEFAULT_N = bytes.fromhex("99fba994")       # authenticated default John name
DEFAULT_S = bytes.fromhex("97cda474a580") # authenticated default $s value
LOCAL_BANKS = {
 "john-slot7-ui.bytes":"f2f9daee7c6865a4eceb78080db4a77482d7b2fb30c20c011043ba492da16bd9",
 "john-slot1-event09.bytes":"614eafc97a2f1f5350a3b9ee0bf022156e38dfb6720aca81d036047e29e7fb55"}

def require(v,m):
 if not v: raise ValueError(m)
def sha(b): return hashlib.sha256(b).hexdigest()

def graph_decode(data):
 """Exact-consumption decoder; unsupported/malformed commands are rejected."""
 require(len(data)>=20,"truncated GRAPH record")
 w,h=struct.unpack_from("<HH",data);require(0<w<=640 and w%4==0 and 0<h<=400,"GRAPH dimensions")
 dictionary=struct.unpack_from("<8H",data,4);pos=20;groups={};pixels=bytearray(w*h)
 def byte():
  nonlocal pos
  require(pos<len(data),"truncated GRAPH command");v=data[pos];pos+=1;return v
 for y in range(h):
  col=0
  while col<w//4:
   command=byte();pattern=None
   if command&0x80:
    length=(command&15)+1;vertical=bool(command&0x40);distance=((command&0x30)+16)*10 if vertical else ((command>>4)&3)+1
   else:
    length=(command&7)+1;kind=command&0x78;distance=0
    if kind==0: pattern=0
    elif kind>=0x40: pattern=dictionary[(kind>>3)&7]
    elif kind==0x38: pattern=(byte()<<8)|byte()
    else:
     value=byte();lo=value&15;hi=value>>4
     pattern={0x08:value,0x10:lo|(hi<<8),0x18:lo|(hi<<12),0x20:value<<4,0x28:(lo<<4)|(hi<<12),0x30:value<<8}.get(kind)
     require(pattern is not None,"unsupported GRAPH literal")
   require(col+length<=w//4,"GRAPH command crosses row")
   for _ in range(length):
    address=y*160+col
    if pattern is None: require(address-distance in groups,"GRAPH copy from unwritten group");value=groups[address-distance]
    else: value=pattern
    groups[address]=value
    for x in range(4): pixels[y*w+col*4+x]=sum(1<<p for p in range(4) if value&(1<<(p*4+3-x)))
    col+=1
 require(pos==len(data),"unconsumed GRAPH stream")
 return w,h,bytes(pixels)

def pat_slot(code):
 hi,lo=code>>8,code&255
 if hi==0x82 and 0xa0<=lo<=0xf3:return ((lo+0x60)&255)+0xeb
 require(hi==0x81 or (0x92<=hi<=0xaf and code<=0xaf68),"unsupported PAT code %04x"%code)
 if 0x30<=lo<=0x39:t=lo-0x30+1
 elif 0x41<=lo<=0x5a:t=lo-0x41+11
 elif 0x61<=lo<=0x7a:t=lo-0x61+37
 elif 0x80<=lo<=0xfd:t=lo-0x80+63
 else:raise ValueError("unsupported PAT code %04x"%code)
 return t if hi==0x81 else (hi-0x92)*188+590+t

def text_codes(raw):
 codes=set();i=0
 while i<len(raw):
  if raw[i]==10:i+=1;continue
  if raw[i]==36:
   require(i+1<len(raw) and raw[i+1] in (110,115),"unsupported message control");i+=2;continue
  require(raw[i]>=0x81 and i+1<len(raw),"unsupported message byte")
  code=(raw[i]<<8)|raw[i+1];pat_slot(code);codes.add(code);i+=2
 return codes

def bounded_messages():
 records=[]
 with (ORIGINAL/"SNR1.MES").open("rb") as f:
  for ident in MESSAGE_IDS:
   f.seek(ident*4);pointer=f.read(4);require(len(pointer)==4,"MES pointer EOF")
   offset=struct.unpack(">I",pointer)[0];f.seek(offset);raw=bytearray()
   for _ in range(256):
    b=f.read(1);require(b,"MES record EOF")
    if b==b"\0":break
    raw+=b
   else:raise ValueError("MES record %04x lacks NUL within 256 bytes"%ident)
   records.append((ident,pointer,offset,bytes(raw)))
 return records

def local_portraits():
 base=ROOT/"Assets/StreamingAssets/OriginalCity";data={}
 for name,digest in LOCAL_BANKS.items():
  p=base/name;require(p.is_file() and not p.is_symlink(),"missing/linked local portrait bank")
  data[name]=p.read_bytes();require(sha(data[name])==digest,"local portrait bank identity")
 ui=data["john-slot7-ui.bytes"];require(ui[:8]==b"S2JSUI01","slot7 bank magic")
 # UI layout: magic, two 24-byte templates, GRAPH13 pixels, portraits 0/18/31.
 uat=8+48+136*112;faces={0:ui[uat:uat+5120],31:ui[uat+2*5120:uat+3*5120]}
 ev=data["john-slot1-event09.bytes"];require(ev[:9]==b"S2JEVENT9","event9 bank magic")
 body=struct.unpack_from("<H",ev,9)[0];eat=11+body+136*112
 faces[97]=ev[eat:eat+5120];faces[98]=ev[eat+5120:eat+10240]
 for ident,p in faces.items():require(len(p)==5120 and max(p)<8,"portrait %d invalid"%ident)
 return faces

def build():
 graph=(ORIGINAL/"GRAPH.DAT").read_bytes();require(sha(graph)==GRAPH_SHA,"GRAPH.DAT identity")
 pats={n:(ORIGINAL/n).read_bytes() for n in PAT_SHA}
 for n,b in pats.items():require(sha(b)==PAT_SHA[n],n+" identity")
 pictures=[];graph_manifest=[]
 for slot in range(11):
  ident=0x14 if slot==10 else slot+6;entry=graph[ident*4:ident*4+8];require(len(entry)==8,"GRAPH directory bounds")
  start,end=struct.unpack(">II",entry);require(0<=start<end<=len(graph),"GRAPH record range")
  raw=graph[start:end];w,h,pixels=graph_decode(raw);require((w,h)==(136,112),"GRAPH %02x dimensions"%ident)
  pictures.append((slot,pixels));graph_manifest.append({"slot":slot,"graphId":ident,"directoryOffset":ident*4,"start":start,"endExclusive":end,"rawSha256":sha(raw),"pixelsSha256":sha(pixels)})
 messages=bounded_messages();codes=set()
 for _,_,_,raw in messages:codes.update(text_codes(raw))
 codes.update(text_codes(DEFAULT_N));codes.update(text_codes(DEFAULT_S))
 glyphs=[]
 for code in sorted(codes):
  slot=pat_slot(code);offset=28*(slot-1)+8*((slot-1)//18);variants={}
  for name,b in pats.items():
   g=b[offset:offset+28];require(len(g)==28,"PAT glyph bounds");variants[name]=sha(g)
  glyphs.append((code,pats["1.PAT"][offset:offset+28],slot,offset,variants))
 faces=local_portraits()
 bank=MAGIC+struct.pack("<H",len(pictures))+b"".join(struct.pack("<H",s)+p for s,p in pictures)
 bank+=struct.pack("<H",len(messages))+b"".join(struct.pack("<HH",i,len(r))+r for i,_,_,r in messages)
 bank+=struct.pack("<H",len(glyphs))+b"".join(struct.pack("<H",c)+g for c,g,_,_,_ in glyphs)
 bank+=struct.pack("<H",len(faces))+b"".join(struct.pack("<H",i)+faces[i] for i in sorted(faces))
 manifest={"schema":"john-facility-entrances-static-v1","magic":"S2JFENT1","layout":"magic[8], u16 pictureCount, repeated(u16 slot,15232 pixels), u16 messageCount, repeated(u16 id,u16 length,raw without NUL), u16 glyphCount, repeated(u16 code,28-byte 1.PAT glyph), u16 portraitCount, repeated(u16 id,5120 pixels)","graphSource":{"sha256":GRAPH_SHA,"records":graph_manifest},"messages":[{"id":i,"pointerHex":p.hex(),"pointerTableRange":[i*4,i*4+4],"sourceOffset":o,"endExclusiveIncludingNul":o+len(r)+1,"rawHex":r.hex(),"nulTerminatorHex":"00","rawWithoutNulSha256":sha(r),"rawIncludingNulSha256":sha(r+b"\0"),"length":len(r)} for i,p,o,r in messages],"glyphs":[{"code":"%04x"%c,"slot":s,"patOffset":o,"onePatSha256":v["1.PAT"],"twoPatSha256":v["2.PAT"]} for c,g,s,o,v in glyphs],"glyphSources":{"1.PAT":PAT_SHA["1.PAT"],"2.PAT":PAT_SHA["2.PAT"],"packedVariant":"1.PAT","defaults":{"$n":DEFAULT_N.hex(),"$s":DEFAULT_S.hex()}},"portraits":[{"id":i,"source":"authenticated local bank","sha256":sha(faces[i])} for i in sorted(faces)],"localBankInputs":[{"path":"Assets/StreamingAssets/OriginalCity/"+n,"sha256":h} for n,h in LOCAL_BANKS.items()],"limits":["Message controls are opaque LF, $n, and $s only; any other ASCII/control is rejected","PAT accepts only the proven Shift-JIS-like ranges implemented by pat_slot; unsupported codes reject","GRAPH requires exact stream consumption, valid dimensions/copies/row bounds; malformed or unsupported records reject rather than guess","No MAIN font or BIOS glyphs; no KAO.LZW access; no scripts embedded"],"bank":{"bytes":len(bank),"sha256":sha(bank),"pictureCount":len(pictures),"messageCount":len(messages),"glyphCount":len(glyphs),"portraitCount":len(faces)}}
 return bank,manifest

def main():
 bank,manifest=build();OUT.write_bytes(bank);MANIFEST.write_text(json.dumps(manifest,indent=2)+"\n",encoding="utf-8")
 again,again_manifest=build();require(again==bank and again_manifest["bank"]==manifest["bank"],"non-reproducible build")
 require(OUT.read_bytes()==bank and sha(bank)==manifest["bank"]["sha256"],"output verification")
 print("PASS pictures=%d messages=%d glyphs=%d portraits=%d bytes=%d SHA=%s"%(manifest["bank"]["pictureCount"],manifest["bank"]["messageCount"],manifest["bank"]["glyphCount"],manifest["bank"]["portraitCount"],len(bank),sha(bank)))
if __name__=="__main__":main()
