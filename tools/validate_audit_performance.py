#!/usr/bin/env python3
"""Source contracts only; not a runtime benchmark."""
from pathlib import Path
root = Path(__file__).resolve().parents[1] / "src/Systems"
s = (root / "BatteryReplacement.cs").read_text()
def part(source, start, end):
    i = source.index(start)
    return source[i:source.index(end, i + len(start))]
select = part(s, "private GameObject Select(", "internal GameObject FindRescueBattery(")
assert select.count("policy.Allowed()") == 1
assert select.index("if (policy == null) return null;") < select.index("policy.Allowed()") < select.index("foreach (var item")
assert "allowedTypes.Contains(item.PrefabID())" in select
assert "reserve.AcceptsType(item)" not in select
assert "RescueDetection.ReservedForOther" in select and "item == reserved" in select
assert "reserve.PreferRechargeable" in select and "ReserveBatteryEligibility.Units(bank)" in select
for call in ["AbortDelivery(\"Battery supplied", "AbortDelivery(\"Preventive battery"]:
    tail = s[s.index(call):]
    assert tail.index("reserve.AcceptsType(item)") < tail.index("reserve.Inventory.Transfer(item")
r = (root / "RescueDetection.cs").read_text()
method = part(r, "internal static bool ReservedForOther(", "internal static GameObject ReservedFor(")
assert method.count("reservedBattery.Get()") == 1
assert "r.gameObject == robot" in method and "r.rescueCell < 0" in method
assert "pickup != null && pickup.gameObject == item" in method
print("PASS: search-local snapshot, live transfer revalidation and single reservation lookup (source only)")
