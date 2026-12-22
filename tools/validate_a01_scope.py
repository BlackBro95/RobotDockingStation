#!/usr/bin/env python3
"""Verify A01 includes only instrumentation in gameplay files, against 1.0.0."""
from pathlib import Path
import re, sys, json
root = Path(__file__).resolve().parent.parent
base = Path(sys.argv[1]).resolve()
def norm(text):
    return re.sub(r"\s+", "", text)
allowed = {"src/Systems/PerformanceProbe.cs", "src/GlobalOptions.cs", "src/GlobalOptionsPanel.cs", "src/Mod.cs"}
for a in (base / "src").rglob("*.cs"):
    rel = a.relative_to(base).as_posix()
    if rel in allowed: continue
    orig = a.read_text()
    new = (root / rel).read_text()
    new = re.sub(r"^\s*using var (?:perfScope|rebuildScope) = PerformanceProbe\.Begin\(PerfMetric\.\w+\);\n", "\n", new, flags=re.M)
    if rel.endswith("/FleetMenu.cs"):
        new = new.replace("PerformanceProbe.ForceCanvasUpdate();", "Canvas.ForceUpdateCanvases();")
        pattern = r"string key;\s*bool debugLevel;\s*using \(PerformanceProbe.Begin\(PerfMetric.FleetSignature\)\)\s*\{(.*?)\n            \}"
        def unwrap(m):
            return m[1].replace("key = worldFilter", "string key = worldFilter", 1).replace("debugLevel = DebugCharge", "bool debugLevel = DebugCharge", 1)
        new, n = re.subn(pattern, unwrap, new, flags=re.S)
        assert n == 1
    assert norm(orig) == norm(new), rel
for area in ("anim", "src/Icons", "workshop"):
    for a in (base / area).rglob("*"):
        if a.is_file(): assert a.read_bytes() == (root / a.relative_to(base)).read_bytes(), a
for a in (base / "src/Translations").glob("*.json"):
    old = json.loads(a.read_text()); new = json.loads((root / a.relative_to(base)).read_text())
    assert set(new)-set(old) == {"options.performance_diagnostics", "options.performance_diagnostics_help"}
    assert all(new[k] == v for k,v in old.items())
assert (base/"build.sh").read_bytes() == (root/"build.sh").read_bytes()
assert (base/"mod.yaml").read_bytes() == (root/"mod.yaml").read_bytes()
print("A01: unchanged gameplay statements after removing scopes, unchanged assets, old translations, installer and mod.yaml")
