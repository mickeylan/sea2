"""Build the port-operation menu/glyph bank solely from its local evidence packet."""
from __future__ import annotations

import hashlib
import json
import struct
from pathlib import Path
from typing import Any

ROOT = Path(__file__).resolve().parents[1]
EVIDENCE = ROOT / "Builds" / "PortOperationEvidence"
MANIFEST = EVIDENCE / "manifest.json"
BANK = ROOT / "Assets" / "StreamingAssets" / "OriginalCity" / "port-operation-resources.bytes"
REPORT = EVIDENCE / "production-bank.json"
MENU_IDS = (0x1A, 0x1B, 0x1C, 0x1D, 0x2E, 0x14)
MAGIC = b"S2PORTOP"


def sha(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def require(condition: bool, message: str) -> None:
    if not condition:
        raise ValueError(message)


def local_read(base: Path, relative: str) -> bytes:
    """Read only a plain file strictly below base (also rejects symlink escapes)."""
    require(isinstance(relative, str) and relative != "", "malformed artifact path")
    rel = Path(relative)
    require(not rel.is_absolute() and ".." not in rel.parts, "refusing non-local artifact path")
    target = (base / rel).resolve()
    base_resolved = base.resolve()
    require(target.is_relative_to(base_resolved), "refusing artifact outside local evidence")
    require(target.is_file(), f"missing local artifact: {relative}")
    return target.read_bytes()


def integer(value: Any, field: str) -> int:
    require(isinstance(value, int) and not isinstance(value, bool), f"malformed {field}")
    return value


def checked_hex(value: Any, field: str) -> bytes:
    require(isinstance(value, str) and len(value) % 2 == 0, f"malformed {field}")
    try:
        return bytes.fromhex(value)
    except ValueError as exc:
        raise ValueError(f"malformed {field}") from exc


def load_and_validate() -> tuple[list[tuple[int, bytes]], list[tuple[int, bytes]]]:
    # MANIFEST is a fixed repository-local path; paths inside it pass local_read.
    manifest = json.loads(MANIFEST.read_bytes())
    require(isinstance(manifest, dict), "malformed manifest root")

    sources = manifest.get("sources")
    require(isinstance(sources, list), "malformed sources")
    source_by_name: dict[str, dict[str, Any]] = {}
    for item in sources:
        require(isinstance(item, dict), "malformed source entry")
        name = item.get("name")
        require(isinstance(name, str) and name not in source_by_name, "malformed/duplicate source name")
        require(isinstance(item.get("sha256"), str) and len(item["sha256"]) == 64, f"malformed source hash {name}")
        require(integer(item.get("bytes"), f"source bytes {name}") >= 0, f"negative source bytes {name}")
        source_by_name[name] = item

    assertions = manifest.get("assertions")
    require(isinstance(assertions, list) and assertions, "missing local audit assertions")
    seen_assertions: set[str] = set()
    for assertion in assertions:
        require(isinstance(assertion, dict), "malformed audit assertion")
        aid = assertion.get("id")
        require(isinstance(aid, str) and aid and aid not in seen_assertions, "malformed/duplicate audit assertion id")
        require(assertion.get("passed") is True, f"local audit refused: {aid}")
        seen_assertions.add(aid)
    for name, source in source_by_name.items():
        aid = f"source-sha-{name}"
        require(aid in seen_assertions, f"missing source audit: {name}")
        match = next(a for a in assertions if a["id"] == aid)["detail"]
        require(isinstance(match, dict), f"malformed source audit: {name}")
        require(match.get("bytes") == source["bytes"] and match.get("sha256") == source["sha256"],
                f"source audit mismatch: {name}")

    menu_entries = manifest.get("menus")
    require(isinstance(menu_entries, list), "malformed menus")
    by_id: dict[int, dict[str, Any]] = {}
    for entry in menu_entries:
        require(isinstance(entry, dict) and isinstance(entry.get("id"), str), "malformed menu")
        try:
            menu_id = int(entry["id"], 0)
        except ValueError as exc:
            raise ValueError("malformed menu id") from exc
        require(menu_id not in by_id, "duplicate menu id")
        by_id[menu_id] = entry
    require(set(by_id) == set(MENU_IDS), "unexpected/missing menu records")

    menus: list[tuple[int, bytes]] = []
    for menu_id in sorted(MENU_IDS):
        entry = by_id[menu_id]
        require(entry.get("source") == "MENU.DAT" and "MENU.DAT" in source_by_name, "bad menu source")
        raw = checked_hex(entry.get("rawHex"), f"menu {menu_id:#x} raw")
        header = checked_hex(entry.get("headerHex"), f"menu {menu_id:#x} header")
        rows_hex = entry.get("rowsHex")
        require(len(header) == 2 and isinstance(rows_hex, list), f"malformed menu {menu_id:#x}")
        rows = [checked_hex(row, f"menu {menu_id:#x} row") for row in rows_hex]
        require(rows and all(row and b"\0" not in row for row in rows), f"bad menu rows {menu_id:#x}")
        require(raw == header + b"\0".join(rows) + b"\0", f"menu record mismatch {menu_id:#x}")
        require(header[0] == max(map(len, rows)) and header[1] == len(rows), f"menu header mismatch {menu_id:#x}")
        start = int(entry.get("sourceOffset"), 0)
        pointer_offset = int(entry.get("pointerOffset"), 0)
        pointer = checked_hex(entry.get("pointerHex"), f"menu {menu_id:#x} pointer")
        require(len(pointer) == 4 and pointer_offset == menu_id * 2, f"menu pointer mismatch {menu_id:#x}")
        span_start, span_end = struct.unpack(">HH", pointer)
        require(span_start == start and span_end - span_start == len(raw), f"menu span mismatch {menu_id:#x}")
        artifact = entry.get("artifact")
        require(isinstance(artifact, dict), f"missing menu artifact {menu_id:#x}")
        actual = local_read(EVIDENCE, artifact.get("path"))
        require(artifact.get("bytes") == len(actual) == len(raw), f"menu artifact size mismatch {menu_id:#x}")
        require(artifact.get("sha256") == sha(actual) and actual == raw, f"menu artifact hash/raw mismatch {menu_id:#x}")
        menus.append((menu_id, raw))

    glyph_entries = manifest.get("glyphs")
    require(isinstance(glyph_entries, list) and glyph_entries, "malformed glyphs")
    glyphs: list[tuple[int, bytes]] = []
    seen_codes: set[int] = set()
    for entry in glyph_entries:
        require(isinstance(entry, dict) and entry.get("source") in ("1.PAT", "2.PAT"), "bad glyph source")
        require(entry["source"] in source_by_name, "missing glyph source audit")
        code_text = entry.get("code")
        require(isinstance(code_text, str) and len(code_text) == 4, "malformed glyph code")
        try:
            code = int(code_text, 16)
        except ValueError as exc:
            raise ValueError("malformed glyph code") from exc
        raw = checked_hex(entry.get("rawHex"), f"glyph {code_text} raw")
        require(code not in seen_codes and len(raw) == 28, f"duplicate/bad glyph {code_text}")
        require(entry.get("sha256") == sha(raw), f"glyph hash mismatch {code_text}")
        require(integer(entry.get("slot"), f"glyph slot {code_text}") >= 0, "negative glyph slot")
        require(integer(entry.get("sourceOffset"), f"glyph offset {code_text}") >= 0, "negative glyph offset")
        seen_codes.add(code)
        glyphs.append((code, raw))
    glyphs.sort()
    return menus, glyphs


def encode(menus: list[tuple[int, bytes]], glyphs: list[tuple[int, bytes]]) -> bytes:
    require(len(menus) == 6, "menu count must be six")
    bank = bytearray(MAGIC + struct.pack("<IH", 1, len(menus)))
    for menu_id, raw in menus:
        require(len(raw) <= 0xFFFF, "menu record too large")
        bank += struct.pack("<HH", menu_id, len(raw)) + raw
    bank += struct.pack("<H", len(glyphs))
    for code, raw in glyphs:
        bank += struct.pack("<H", code) + raw
    return bytes(bank)


def decode(bank: bytes) -> tuple[list[tuple[int, bytes]], list[tuple[int, bytes]]]:
    require(bank[:8] == MAGIC and len(bank) >= 14, "bad bank magic/length")
    version, menu_count = struct.unpack_from("<IH", bank, 8)
    require(version == 1 and menu_count == 6, "bad bank version/menu count")
    at = 14
    menus = []
    for _ in range(menu_count):
        require(at + 4 <= len(bank), "truncated menu header")
        menu_id, length = struct.unpack_from("<HH", bank, at); at += 4
        require(at + length <= len(bank), "truncated menu record")
        menus.append((menu_id, bank[at:at + length])); at += length
    require(at + 2 <= len(bank), "missing glyph count")
    glyph_count = struct.unpack_from("<H", bank, at)[0]; at += 2
    glyphs = []
    for _ in range(glyph_count):
        require(at + 30 <= len(bank), "truncated glyph")
        code = struct.unpack_from("<H", bank, at)[0]
        glyphs.append((code, bank[at + 2:at + 30])); at += 30
    require(at == len(bank), "trailing bank bytes")
    require([x[0] for x in menus] == sorted(x[0] for x in menus), "menus not sorted")
    require([x[0] for x in glyphs] == sorted(x[0] for x in glyphs), "glyphs not sorted")
    return menus, glyphs


def main() -> None:
    menus, glyphs = load_and_validate()
    bank = encode(menus, glyphs)
    require(decode(bank) == (menus, glyphs), "round-trip self-check failed")
    damaged = bytearray(bank); damaged[0] ^= 0xFF
    try:
        decode(bytes(damaged))
    except ValueError:
        pass
    else:
        raise ValueError("bad-bank self-check failed")
    try:
        local_read(EVIDENCE, "../manifest.json")
    except ValueError:
        pass
    else:
        raise ValueError("non-local read refusal self-check failed")

    BANK.parent.mkdir(parents=True, exist_ok=True)
    BANK.write_bytes(bank)
    report = {
        "schema": "sea2-port-operation-production-bank-v1",
        "sourceManifest": "manifest.json",
        "output": str(BANK.relative_to(ROOT)).replace("\\", "/"),
        "sha256": sha(bank),
        "bytes": len(bank),
        "menuCount": len(menus),
        "glyphCount": len(glyphs),
        "selfChecks": {"roundTrip": True, "badBankRefused": True, "nonLocalReadRefused": True},
    }
    REPORT.write_text(json.dumps(report, indent=2, sort_keys=True) + "\n", encoding="utf-8")
    print(f"PASS menus={len(menus)} glyphs={len(glyphs)} bytes={len(bank)} SHA={sha(bank)}")


if __name__ == "__main__":
    main()
