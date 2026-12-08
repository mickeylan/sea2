"""Build the ordinary slot-1 visual bank from checked-in evidence only."""
import hashlib
import json
from pathlib import Path
import struct

ROOT = Path(__file__).resolve().parent.parent
EVIDENCE = ROOT / "Builds/OrdinarySlot1GreetingEvidence"
OUT = ROOT / "Assets/StreamingAssets/OriginalCity/john-ordinary-slot1.bytes"
OUT_MANIFEST = ROOT / "Assets/StreamingAssets/OriginalCity/john-ordinary-slot1.manifest.json"
INPUTS = {
    "GRAPH7.indices": "2489123a423f2c0c05dfd32c2b02442923abe0c5cf722000a64028f688a8467f",
    "MSG0012.raw": "0ed95bf6ecb0e3129761d4dbe19f5d9af89807a8a6a6b24434ce56cc6394c725",
    "manifest.json": "3e059577d8bf5ed6bea612c0de0182d2f6e3e06a6780912b989ee57ee070cc3b",
}
GREETING = bytes.fromhex("9b9796ea9cd700")
MAGIC = b"S2JOS1V1"

def sha(data):
    return hashlib.sha256(data).hexdigest()

def require(value, message):
    if not value:
        raise ValueError(message)

def glyph_codes(raw):
    result=[]; i=0
    while i < len(raw):
        b=raw[i]
        if b == 0: break
        if b in (10,): i+=1; continue
        require(0x81 <= b <= 0xaf and i+1 < len(raw) and raw[i+1] != 0, "unsupported text byte")
        code=(b<<8)|raw[i+1]
        if code not in result: result.append(code)
        i+=2
    return sorted(result)

def build():
    data={}
    for name,digest in INPUTS.items():
        path=EVIDENCE/name
        require(path.is_file() and not path.is_symlink(), "missing or linked local evidence: "+name)
        data[name]=path.read_bytes()
        require(sha(data[name]) == digest, "local evidence identity: "+name)
    picture=data["GRAPH7.indices"]
    message=data["MSG0012.raw"]
    require(len(picture)==136*112, "GRAPH7 dimensions")
    require(message.count(b"%s")==1 and message[-1:]==b"\0", "MSG12 format")
    formatted=message.replace(b"%s",GREETING[:-1],1)
    require(formatted.count(b"%s")==0 and formatted.count(GREETING[:-1])==1, "greeting substitution")
    evidence=json.loads(data["manifest.json"].decode("utf-8"))
    by_code={int(g["codeHex"],16):g for g in evidence["glyphs"]}
    codes=glyph_codes(formatted)
    chunks=[]
    for code in codes:
        require(code in by_code, "missing local 1.PAT glyph %04x"%code)
        variant=by_code[code]["variants"]["1.PAT"]
        glyph=bytes.fromhex(variant["rawHex"])
        require(len(glyph)==28 and sha(glyph)==variant["sha256"], "glyph identity %04x"%code)
        chunks.append(struct.pack("<H",code)+glyph)
    bank=MAGIC+struct.pack("<HHH",136,112,len(formatted))+picture+formatted+struct.pack("<H",len(codes))+b"".join(chunks)
    manifest={"schema":"john-ordinary-slot1-visual-v1","scope":"visual prerequisite only; not facility admission",
      "localEvidenceInputs":[{"path":"Builds/OrdinarySlot1GreetingEvidence/"+n,"sha256":INPUTS[n]} for n in INPUTS],
      "picture":{"x":104,"y":56,"width":136,"height":112,"sha256":sha(picture)},
      "message":{"id":12,"formattedRawHex":formatted.hex(),"sha256":sha(formatted),"substitutionRawHex":GREETING.hex(),"newlinePitchPixels":24,"acknowledgement":False},
      "glyphSource":"original 1.PAT glyph bytes transcribed in local evidence manifest","glyphCodes":["%04x"%c for c in codes],
      "bank":{"bytes":len(bank),"sha256":sha(bank)}}
    return bank,manifest

def main():
    bank,manifest=build()
    OUT.write_bytes(bank)
    OUT_MANIFEST.write_text(json.dumps(manifest,indent=2)+"\n",encoding="utf-8")
    check,again=build()
    require(check==OUT.read_bytes(),"output roundtrip")
    require(again["bank"]==manifest["bank"],"manifest roundtrip")
    print("PASS local-only ordinary slot1 bank %d bytes %d glyphs"%(len(bank),len(manifest["glyphCodes"])))

if __name__ == "__main__": main()
