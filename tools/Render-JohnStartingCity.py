"""Static source composition of John's initial city, not an original screenshot.
Fixed original resources only. No executable execution or save access.
C80 sprite state is conditional on the recovered first-draw state; no invented event/UI text.
"""
from pathlib import Path
import hashlib, struct, json, zlib, importlib.util

def load(name):
    spec=importlib.util.spec_from_file_location(name,Path(__file__).with_name(name+'.py'))
    mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod);return mod
ports=load('Export-OriginalPorts')
ls=load('Extract-OriginalOpening')
root=Path('F:/test/DHH2')
out=Path('Builds/OriginalPortEvidence')
identities={
 'MAIN.EXE':'16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806',
 'CHAR.LZW':'f1d606475e653e87d5a3ddaf05523a1f59a1c70d16e5a4a3d6c6d513c6c4a537',
 'GRAPH.DAT':'bbb0762c1452e56d40aebdcc9c03763159b6146b5aecdb904dbeaad9555b720a',
 'DATA1.LZW':'00e9bcbeff65a5978d26c902715d1fc29b0a3f073c45153080e22267376f2572',
 **ports.IDENTITIES}
def need(ok,msg):
    if not ok:raise ValueError(msg)
def digest(b):return hashlib.sha256(b).hexdigest()
def record(b,i):
    c,n,p=struct.unpack_from('>III',b,272+12*i)
    need(0<c and p+c<=len(b),'FAT bounds')
    return ls.decode_ls(b[p:p+c],n,b[16:272])[0]
def packed(data):
    w,h=struct.unpack_from('<HH',data);need((w,h)==(640,400),'city GRAPH dimensions')
    p=4;groups={};pixels=bytearray(w*h)
    def byte():
        nonlocal p
        need(p<len(data),'packed truncation');v=data[p];p+=1;return v
    for y in range(h):
        col=0
        while col<w//4:
            cmd=byte();pattern=None
            if cmd&128:
                count=(cmd&15)+1
                distance=((cmd&48)+16)*10 if cmd&64 else ((cmd>>4)&3)+1
            else:
                count=((cmd>>4)&7)+1;pattern=((cmd&15)<<8)|byte()
            need(col+count<=w//4,'packed row overflow')
            for _ in range(count):
                at=y*160+col
                if pattern is None:
                    need(at-distance in groups,'packed reference');v=groups[at-distance]
                else:v=pattern
                groups[at]=v
                for x in range(4):
                    pixels[y*w+4*col+x]=sum(((v>>(plane*4+3-x))&1)<<plane for plane in range(4))
                col+=1
    return pixels,p

def tile_indices(raw):
    need(len(raw)==128,'planar tile size')
    return bytes(sum(((raw[p*32+y*2+x//8]>>(7-x%8))&1)<<p for p in range(4))
                 for y in range(16) for x in range(16))
def put(canvas,raw,x,y):
    need(0<=x<=624 and 0<=y<=464,'tile screen bounds')
    pix=tile_indices(raw)
    for row in range(16):canvas[(y+row)*640+x:(y+row)*640+x+16]=pix[row*16:row*16+16]
def png(rgb):
    def chunk(k,b):return struct.pack('>I',len(b))+k+b+struct.pack('>I',zlib.crc32(k+b)&0xffffffff)
    scan=b''.join(b'\0'+rgb[y*640*3:(y+1)*640*3] for y in range(480))
    return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',640,480,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(scan))+chunk(b'IEND',b'')
def main():
    files={n:(root/n).read_bytes() for n in identities}
    for n,b in files.items():need(digest(b)==identities[n],'identity '+n)
    maps=ports.records(files['PORTMAP.LZW'],101);chips=ports.records(files['PORTCHIP.LZW'],14)
    template=record(files['DATA1.LZW'],15)
    need(digest(template)=='2c138dd25cff81c44d2c65cf14b841f0cded670e9b240a6a6a704d12c568d43c','template identity')
    fleet=template[0x612+0x2c];city=template[0x21d2+133*fleet+0x26]
    need((fleet,city)==(0,0),'John starting fleet/port')
    family=files['CHIP_NO.DAT'][city];terrain=maps[city];tiles=chips[2*family]
    x,y=files['ZA_DAT.DAT'][city*24+6:city*24+8]
    vx=max(0,min(72,x-12));vy=max(0,min(72,y-13));px=x-vx;py=y-vy+1
    need((vx,vy,px,py)==(42,54,12,14),'arrival formula')
    background,consumed=packed(files['GRAPH.DAT'][0x68b3:])
    # Independent crosscheck against existing source-transcribed packed decoder.
    old=load('Extract-OriginalBackground')
    w,h,expected,_=old.decode_graph(files['GRAPH.DAT'][0x68b3:0x68b3+consumed],encoding='packed')
    need(bytes(background)==expected,'existing packed decoder comparison')
    # GRAPH writer F35 adds0C80 at80bytes/scanline: physical Y40 once.
    # Terrain below retains its separate original physical Y48 coordinates.
    canvas=bytearray(640*480);canvas[640*40:640*440]=background
    for row in range(24):
        for col in range(24):
            t=terrain[(vy+row)*96+vx+col]
            put(canvas,tiles[t*128:(t+1)*128],96+16*col,48+16*row)
    john=record(files['CHAR.LZW'],0)
    need(digest(john)=='af3c46fbafa6ddce1e09e5c31c268159c06bedcd446023fb5a84b73e6a9db3bf','John sprite record')
    # Four 16x16 blocks: 128B plane-major data + shared 32B mask per block.
    for block,(dx,dy) in enumerate(((0,0),(1,0),(0,1),(1,1))):
        t=terrain[(vy+py+dy)*96+vx+px+dx];base=tiles[t*128:(t+1)*128]
        at=0xc80+block*160;data=john[at:at+128];mask=john[at+128:at+160]
        need(len(mask)==32,'sprite block bounds')
        mixed=bytes((base[i]&mask[i%32])|data[i] for i in range(128))
        put(canvas,mixed,96+16*(px+dx),48+16*(py+dy))
    rawpal=files['MAIN.EXE'][0x3d350+0xa50c:0x3d350+0xa50c+48]
    need(len(rawpal)==48 and max(rawpal)<=15,'source palette2 bounds')
    # Original DAC nibble*4 -> six-bit channel, not nibble*17.
    palette=bytes((v*4*255+31)//63 for i in range(0,48,3) for v in (rawpal[i+1],rawpal[i+2],rawpal[i]))
    rgb=bytes(palette[3*c+k] for c in canvas for k in range(3))
    out.mkdir(parents=True,exist_ok=True)
    (out/'john-start-city.png').write_bytes(png(rgb))
    bank=b'S2JCITY1'+bytes(canvas)+palette
    (out/'john-start-city.bytes').write_bytes(bank)
    # Portable source data for the bounded modern walking adapter. No inferred
    # facility names, runtime stats, animation frames or initialization fields.
    walking=(b'S2JCW001'+terrain+files['ZA_DAT.DAT'][city*24:(city+1)*24]
             +chips[2*family+1]+tiles+john[0xc80:0xc80+640])
    need(len(walking)==40612,'walking bank bounds')
    (out/'john-city-walking.bytes').write_bytes(walking)
    report=dict(sources=identities,city=city,family=family,viewport=[vx,vy],playerCell=[x,y+1],
      walkingBankSha256=digest(walking),walkingBankBytes=len(walking),
      spriteBase=0xc80,backgroundOffset=0x68b3,backgroundConsumed=consumed,paletteTable=2,
      bankSha256=digest(bank),indicesSha256=digest(canvas),rgbSha256=digest(rgb),
      limits=['Static source composition, not original execution or complete playable route',
      'C80 state conditional on recovered first-draw call order',
      'No guessed status text or first event; uncomposed outer VRAM rows zero-initialized'])
    (out/'john-start-city.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
    # Plane significance, MSB order, mask reuse and exact resource dimensions.
    for p in range(4):
        test=bytearray(128);test[p*32:p*32+32]=bytes([255])*32
        need(tile_indices(test)==bytes([1<<p])*256,'plane significance')
    need(len(canvas)==307200 and max(canvas)<16 and len(bank)==307256,'output bounds')
    need(terrain[68*96+54]==22,'source player tile22')
    print('PASS John city static composition: 576 tiles,4 masked sprite blocks,all 256000 GRAPH pixels compared existing decoder,4 plane tests; SHA '+digest(bank))
if __name__=='__main__':main()
