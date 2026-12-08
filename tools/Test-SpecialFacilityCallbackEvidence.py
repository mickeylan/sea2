"""Sealed local MAIN callback evidence; not runtime business acceptance."""
import hashlib
import json
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "Builds/PortEntryEvidence"

def require(ok, message):
    if not ok:
        raise AssertionError(message)


def run():
    tables = json.loads((ROOT / "special-menu-callback-tables.json").read_text())
    require(tables["dsFileBase"] == 0x3D350, "DS file domain")
    expected = {
        "MENU4": (0xB0C8, [(0x8E73, 0x1FD9), (0x8EC3, 0x1FD9), (0x8EB8, 0x1FD9)]),
        "MENU1": (0xB48A, [(0xD071, 0x1FD9), (0xD321, 0x1FD9)]),
    }
    require(len(tables["tables"]) == 2, "exact table count")
    for table in tables["tables"]:
        offset, pairs = expected[table["name"]]
        raw = bytes.fromhex(table["rawHex"])
        require(table["dsOffset"] == offset, "table offset")
        require(list(struct.iter_unpack("<HH", raw)) == pairs, "actual far targets; D480 is not MENU1")
        require(hashlib.sha256(raw).hexdigest() == table["sha256"], "table seal")
        require(len(table["rows"]) == len(pairs), "exact row count")
        for index, (row, (ip, cs)) in enumerate(zip(table["rows"], pairs)):
            require((row["row"], row["ip"], row["cs"]) == (index, ip, cs), "row identity")
            require(row["imageOffset"] == cs * 16 + ip, "image address")
            require(row["fileOffset"] == 0x5200 + cs * 16 + ip, "file address")
    service = (ROOT / "slot6-service-d321.bin").read_bytes()
    require(len(service) == 0xEE, "D321..D40F extent")
    require(service[:10] == bytes.fromhex("558bec83ec02b8a20050"), "entry MSGA2")
    require(bytes.fromhex("832eae1264831eb01200") in service, "source SUB/SBB100")
    require(service[-4:] == bytes.fromhex("8be55dcb"), "complete return")
    require(bytes.fromhex("b8de0850b83c00ba6800b3069aceb5ea0f") in service, "six country strings use B5CE MENU, not actor TABLE86")
    require((ROOT / "country-selector5bde.bin").read_bytes() == bytes.fromhex("2ae4b105d3e0057a11cb"), "country selector117A+32*u8")
    request = (ROOT / "slot6-service-d071.bin").read_bytes()
    require(len(request) == 0x11D, "D071..D18E extent")
    require(bytes.fromhex("b3039aceb5ea0f") in request, "three-row menu; not two")
    require(bytes.fromhex("a25f0d") in request and bytes.fromhex("a3780d") in request, "D5F/D78 source publication")
    info = (ROOT / "slot6-country-d18e.bin").read_bytes()
    require(len(info) == 0x193 and info[-5:] == bytes.fromhex("5e8be55dcb"), "complete D18E extent")
    require(info.count(bytes.fromhex("a33abb")) == 1, "BB3A pointer publication")
    for pc, raw, description in (
        (0xD1A7, "b81500ba9000", "header xByte21 y144"),
        (0xD1D2, "80780664", "affinity byte country+actor+6 threshold100"),
        (0xD1F7, "b864002bc1", "affinity100-minus-value"),
        (0xD20D, "b81500baa000", "section xByte21 y160"),
        (0xD221, "b82800bab000", "column xByte40 y176"),
        (0xD240, "b1048a46fe2ae4050c00d3e08bd0b81500", "rows (12+row)*16 xByte21"),
        (0xD27F, "80780b1e", "relation threshold30"),
        (0xD28E, "b81e00", "relation30-minus-value"),
        (0xD2B8, "f6401220", "first marker bit20"),
        (0xD2CC, "b82900", "first marker xByte41"),
        (0xD2E8, "f6401210", "second marker bit10"),
        (0xD2FC, "b82e00", "second marker xByte46"),
    ):
        expected_bytes = bytes.fromhex(raw)
        require(info[pc-0xD18E:pc-0xD18E+len(expected_bytes)] == expected_bytes, description)
    planar = (ROOT / "planar-address.bin").read_bytes()
    require(bytes.fromhex("83c028528bd0d1e0d1e003c2d1e0d1e0d1e0d1e05a03f8") in planar,
            "physicalY adds40 before80-byte plane stride; no baked bank offset")
    support = (ROOT / 'slot4-callbacks.bin').read_bytes()
    for pc, raw, description in (
        (0x8ECB, 'a0ae0c9aaa5c0000', 'current port detail selector5CAA'),
        (0x8ED5, 'a0ae0c9a9a5c0000', 'current port descriptor5C9A'),
        (0x8EE4, 'b82300ba9800', 'support header xByte35 y152'),
        (0x8EF8, 'b82b00ba9800', 'support owner header xByte43 y152'),
        (0x8F19, '8bd0050b00d3e08bca8bd0b81500', 'support row xByte21 y16*(11+country)'),
        (0x8F32, '8a41082ae450', 'unsigned support byte details+8+country'),
        (0x8F4A, '8a44152407', 'controlling country descriptor+21 low3bits'),
        (0x8F5F, 'b82d00', 'support controlling marker xByte45'),
        (0x8F79, '9a0b49ea0f', 'support490B wait'),
    ):
        raw = bytes.fromhex(raw)
        require(support[pc-0x8E73:pc-0x8E73+len(raw)] == raw, description)
    require(support[0x8E90-0x8E73:0x8EA3-0x8E73] == bytes.fromhex('d1e68a8438059a067f00008b8438050ee848fe'), 'chat selection538 ->actor7F06 ->actual8CEB, not adjacency inference')
    require(support[0x8EA8-0x8E73:0x8EB2-0x8E73] == bytes.fromhex('0ee8dafd8bf80bff75c8'), 'chat recalculate8C86 and loop original nonzero count')
    dispatch=(ROOT/'slot4-table-dispatch4e96.bin').read_bytes()
    require(dispatch[0x4F63-0x4E96:0x4F6D-0x4E96] == bytes.fromhex('8b87aa100520008946fa'), 'TABLE row logicalY=typeY+32')
    require(dispatch[0x4F89-0x4E96:0x4F96-0x4E96] == bytes.fromhex('8b87a810408b56fa9a3c440000'), 'TABLE row byteX=typeX+1 before original443C')
    require(dispatch[0x4FDC-0x4E96:0x4FE1-0x4E96] == bytes.fromhex('8346fa1047'), 'TABLE row pitch16, ordered nextitem')
    require(support[0x8E81-0x8E73:0x8E89-0x8E73] == bytes.fromhex('b886009ad05bea0f'), 'chatTABLE86 actual FEA domain')
    require((ROOT / 'slot4-table-type6-config.bin').read_bytes() == bytes.fromhex('320020001a000a000000'), 'TABLE6 x50/y32/width26/rows10/scroll0')
    require((ROOT / 'slot4-table-row-pointer.bin').read_bytes() == bytes.fromhex('b54bea0f'), 'TABLE6 row0FEA:4BB5 not shiprow')
    row = (ROOT / 'slot4-table-row.bin').read_bytes()
    require(row[:2] == bytes.fromhex('5756') and row[2:7] == bytes.fromhex('9af85b0000'), 'actor row5BF8 source')
    require(row[0x4BBE-0x4BB5:0x4BCC-0x4BB5] == bytes.fromhex('8d440d5056b9a6a1519aad4b0000'), 'actor name+surname source A1A6 format')
    table = (ROOT / 'slot4-table-fea5bd0.bin').read_bytes()
    require(table[:9] == bytes.fromhex('558bec83ec02505756') and table[0x5BE3-0x5BD0:0x5BE8-0x5BD0] == bytes.fromhex('243fa394bd'), 'FEA5BD0 real entry/mask86to6')
    require((ROOT / "slot6-abs4d76.bin").read_bytes()[:6] == bytes.fromhex("9933c22bc2cb"), "signed absolute, not RNG")
    print("PASS five original far-pointer targets/address domains; MENU1 D071 three-row request/D321 SUB-SBB100/D18E display/4D76 absolute seals; static evidence ONLY, not Player business certification")

if __name__ == "__main__":
    run()
