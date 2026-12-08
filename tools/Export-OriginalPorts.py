"""Fixed-file LS11 port resources; static decoding, never original execution.
No city names, John's starting location, palette, or sprite layout are inferred.
"""
from pathlib import Path
import hashlib,json,struct

ROOT=Path('F:/test/DHH2')
OUT=Path('Builds/OriginalPortEvidence')
IDENTITIES={
 'PORTMAP.LZW':'ed3161c45b038fbc715840e9798bc4a2d3c5615d036b27c8048e93c8c6b7c25d',
 'PORTCHIP.LZW':'e3c5253c12dc24d3e3d8fa8294d4160a116601ba67ebb4190e49c64cd37cc95b',
 'CHIP_NO.DAT':'0f76440952571894b10b07780a6a21426c2ebc0d1911dfb4ac823e22b0b1a516',
 'ZA_DAT.DAT':'6760ebc1cdb7356b3f6a66c67fed1a3e29eb3e357a9958ff698b4598774ad92a'}
def require(ok,message):
 if not ok:raise ValueError(message)
def sha(b):return hashlib.sha256(b).hexdigest()
def decode(src,size,dictionary):
 # Same LS11 variable integer/backreference grammar as existing portrait codec,
 # bounded here for actual port resource lengths (not a wider portrait bypass).
 require(0<size<=30720 and len(dictionary)==256 and len(set(dictionary))==256,'decode bounds')
 if len(src)==size:return bytes(src)
 bit=0
 def get():
  nonlocal bit
  require(bit<len(src)*8,'truncated bitstream')
  value=(src[bit//8]>>(7-bit%8))&1;bit+=1;return value
 def integer():
  prefix=0;n=0
  while True:
   v=get();prefix=prefix*2+v;n+=1
   require(n<=24,'overlong integer')
   if not v:break
  suffix=0
  for _ in range(n):suffix=suffix*2+get()
  return prefix+suffix
 out=bytearray()
 while len(out)<size:
  value=integer()
  if value<256:out.append(dictionary[value])
  else:
   distance=value-256;length=integer()+3
   require(0<distance<=len(out) and len(out)+length<=size,'backreference bounds')
   for _ in range(length):out.append(out[-distance])
 while bit<len(src)*8:require(get()==0,'nonzero padding')
 return bytes(out)
def records(data,count):
 require(data[:16]==b'LS11'+bytes(12),'LS11 header')
 entries=[struct.unpack_from('>III',data,272+12*i) for i in range(count)]
 require(data[272+12*count:276+12*count]==bytes(4),'FAT terminator')
 offset=276+12*count;decoded=[]
 for compressed,size,at in entries:
  require(at==offset and 0<compressed and at+compressed<=len(data),'FAT contiguous bounds')
  decoded.append(decode(data[at:at+compressed],size,data[16:272]));offset+=compressed
 require(offset==len(data),'trailing resource bytes')
 return decoded

def main():
 files={n:(ROOT/n).read_bytes() for n in IDENTITIES}
 for n,b in files.items():require(sha(b)==IDENTITIES[n],'source identity '+n)
 maps=records(files['PORTMAP.LZW'],101);chips=records(files['PORTCHIP.LZW'],14)
 require(all(len(m)==9216 and max(m)<240 for m in maps),'101 bounded maps')
 require(all(len(chips[i])==(30720 if i%2==0 else 4) for i in range(14)),'seven tile families and parameter records')
 families=files['CHIP_NO.DAT'];layouts=files['ZA_DAT.DAT']
 require(len(families)==100 and max(families)<7 and len(layouts)==101*24,'mapping/layout bounds')
 # Preserve compressed-decoded four-plane payload as bytes. No guessed plane
 # stride, palette, pixel conversion, city names or initial positions here.
 bank=b'S2PORT01'+b''.join(maps)+families+layouts+b''.join(chips)
 OUT.mkdir(parents=True,exist_ok=True)
 (OUT/'ports.bytes').write_bytes(bank)
 report=dict(format='S2PORT01',sha256=sha(bank),bytes=len(bank),sources=IDENTITIES,
  maps=[dict(id=i,sha256=sha(m),family=families[i] if i<100 else None,
    entrances=list(layouts[i*24:(i+1)*24])) for i,m in enumerate(maps)],
  tileFamilies=[dict(id=i,decodedSha256=sha(chips[2*i]),parameters=list(chips[2*i+1])) for i in range(7)],
  limits=['John start city/coordinates NOT authenticated','map100 has no CHIP_NO family entry',
   'tile pixel addressing/palette/sprites/UI NOT authenticated; no production promotion'])
 (OUT/'manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
 # Independent compatibility check with the existing bounded portrait decoder:
 # small compressed parameter records fit its original bound without changes.
 import importlib.util
 spec=importlib.util.spec_from_file_location('portraits',Path(__file__).with_name('Extract-OriginalPortraits.py'))
 old=importlib.util.module_from_spec(spec);spec.loader.exec_module(old)
 data=files['PORTCHIP.LZW']
 for i in range(1,14,2):
  c,s,o=struct.unpack_from('>III',data,272+12*i)
  require(old.decode(data[o:o+c],s,data[16:272])==chips[i],'independent existing codec parameters')
 for src,size in [(b'',1),(b'\xff',2),(b'\0',30721)]:
  try:decode(src,size,bytes(range(256)))
  except ValueError:pass
  else:raise AssertionError('malformed resource accepted')
 print('PASS fixed port resources:101x96x96 maps/100 family mappings/101x12 entrance pairs/7x30720 tile payloads/7 parameter crosschecks/3 negative cases;bankSHA='+sha(bank))
if __name__=='__main__':main()
