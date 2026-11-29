"""Export only independently audited opening fragments for an EXPLICIT silent preview.

Not complete callback0/intro/music. Read only fixed originals through project
static audits; never execute original binaries or read saves/research scripts.
"""
import argparse
import importlib.util
import json
from pathlib import Path


def load(name):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(name + ".py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def export(root):
    project = Path(__file__).resolve().parent.parent
    output = project / "Builds/OriginalUiEvidence"
    display, credit, series = (load(n) for n in
        ("Trace-OriginalOpeningDisplay", "Trace-OriginalOpeningCredit", "Trace-OriginalOpeningSeries"))
    # These read pinned OPEN/OPGRAPH/FMDRV only. No subprocess/original execution.
    display.audit(root, output)
    credit.audit(root, output)
    series.audit(root, output)
    require, sha = display.require, display.sha
    manifests = [json.loads((output / ("opening-%s-manifest.json" % name)).read_text(encoding="utf-8"))
                 for name in ("display", "credit", "series")]
    expected = {}
    for manifest in manifests:
        for a in manifest["artifacts"]:
            expected[a["path"]] = a["sha256"]
    # Fixed ABI, independent of arbitrary manifest paths/dimensions.
    fields = (("opening-subpicture0.indices", 208 * 112),
              ("opening-subpicture1.indices", 208 * 24),
              ("opening-credit-subpicture3.indices", 400 * 24),
              ("opening-series-part0.indices", 144 * 56),
              ("opening-series-part1.indices", 384 * 40))
    payload = bytearray(b"S2OPV001")
    parts = []
    for name, size in fields:
        data = (output / name).read_bytes()
        require(len(data) == size and sha(data) == expected[name], "audited resource identity")
        parts.append({"name": name, "offset": len(payload), "length": size, "sha256": sha(data)})
        payload.extend(data)
    target = bytes.fromhex(manifests[1]["targetBrgHex"])
    require(len(target) == 48 and target.hex() == credit.TABLE_HEX, "credit FILE target")
    parts.append({"name": "conditional-credit-file-target", "offset": len(payload),
                  "length": 48, "sha256": sha(target)})
    payload.extend(target)
    destination = project / "Assets/Resources/OriginalUi/OpeningPreview.bytes"
    destination.write_bytes(payload)
    report = {"kind": "explicit-silent-partial-opening-preview-assets-not-whole-intro",
              "asset": "Assets/Resources/OriginalUi/OpeningPreview.bytes", "sha256": sha(payload),
              "length": len(payload), "fields": parts,
              "sliceIdealInterrupts": [1710, 815, 1700], "totalIdealInterrupts": 4225,
              "limits": ["Successful cleared-entry FILE-palette/NORMAL fragments, zero host costs.",
                         "Not full callback0 entry preparation/remaining callbacks or game title.",
                         "No audio; FM instrument/loop/OPL output semantics not yet reconstructed.",
                         "Explicit preview only; ordinary startup/menu unchanged. No original execution."]}
    (output / "opening-preview-assets.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS explicit silent preview export:%dbytes/%dfields/SHA%s;all source audits separate;not normal intro/music" %
          (len(payload), len(parts), sha(payload)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path("F:/test/DHH2"))
    export(parser.parse_args().root)
