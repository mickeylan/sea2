#!/usr/bin/env python3
"""Reproducibly pack authenticated structure-audit events into compact score banks."""
import argparse, hashlib, json, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
AUDIT = ROOT / "Builds/SceneMusicStatic/structure-audit.json"
OUT = ROOT / "Assets/StreamingAssets/OriginalCity"
LABELS = {18: "title-music-score.bytes", 2: "scene-music-2.bytes",
          11: "scene-music-11.bytes", 20: "scene-music-20.bytes",
          16: "scene-music-16.bytes"}

def event_bytes(event):
    if event["kind"] == "note-token":
        return struct.pack("<BBBBH", 0, event["raw_pitch"], event["duration"], event["gate"], 0)
    op = event["opcode"]
    value = event.get("relative_target", int(event.get("operands") or "0", 16))
    return struct.pack("<BBBBH", 1, op, 0, 0, value)

def pack(track):
    resource = track["driver_resource_id"]
    signature = b"SEA2SC18" if resource == 18 else b"SEA2SC2\0"
    patches = sorted((p["offset"], bytes.fromhex(p["raw22"])) for p in track["patch_metadata"])
    out = bytearray(signature)
    out += struct.pack("<HH", 1, len(patches))
    for offset, raw in patches:
        if len(raw) != 22: raise ValueError("patch is not 22 bytes")
        out += struct.pack("<H", offset) + raw
    out += struct.pack("<H", 4)
    for channel in track["channels"]:
        events = channel.get("events", [])
        if not events:
            out += struct.pack("<HH", 0, 0)
            continue
        repeat_offset = channel["repeat_pointer"]
        repeat = next((i for i,e in enumerate(events) if e["offset"] == repeat_offset), None)
        if repeat is None: raise ValueError(f"resource {resource}: unresolved repeat pointer")
        out += struct.pack("<HH", len(events), repeat)
        out += b"".join(event_bytes(e) for e in events)
    if resource != 18:
        out += struct.pack("<H", resource)
    return bytes(out)

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--check", action="store_true", help="verify outputs without writing")
    args = ap.parse_args()
    audit = json.loads(AUDIT.read_text(encoding="utf-8"))
    tracks = {t["driver_resource_id"]: t for t in audit["tracks"]}
    OUT.mkdir(parents=True, exist_ok=True)
    for resource, name in LABELS.items():
        data = pack(tracks[resource]); path = OUT / name
        if args.check:
            if not path.exists() or path.read_bytes() != data: raise SystemExit(f"STALE {path}")
        else: path.write_bytes(data)
        print(f"{resource} {path.relative_to(ROOT)} {len(data)} {hashlib.sha256(data).hexdigest()}")
if __name__ == "__main__": main()
