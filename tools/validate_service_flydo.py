#!/usr/bin/env python3
"""Static checks for service-specific native animation routing, not an ONI test."""
from pathlib import Path
root=Path(__file__).resolve().parents[1]
pose=(root/'src/Systems/MaintenancePoseDriver.cs').read_text()
visual=(root/'src/Systems/MaintenanceVisual.cs').read_text()
storage=(root/'src/Systems/DockBoosterStorage.cs').read_text()
assert 'kind == "installation" || kind == "removal" || kind == "replacement"' in pose
assert 'data.GetAnim("battery_change_dead")' in pose
assert 'display.HasAnimation(candidate.name)' in pose
assert 'dismantle = kind == "dismantle"' in pose
assert 'float phase01 = Mathf.Repeat(elapsed, duration) / duration;' in pose
assert 'SetPose(cartridge, phase01);' in pose
assert 'if (contact && cartridge != null)' in pose
assert 'else { SetPose(downPost, 1f); weight = 0f; }' in pose
assert 'display.Play(anim.name, KAnim.PlayMode.Paused' in pose
assert 'service.VisualServiceKind);' in visual
assert 'repairing ? "repair" : removing ? "removal" : replacementFrom.IsValid ? "replacement" : "installation"' in storage
assert 'resetting ? "reset"' in storage
assert 'if (wakeStartRemaining > 0f)' in pose and '!dismantle && clear' in pose
assert 'ActiveVisualRecipient' in visual and 'Parking.IsParkedAtService' in visual
print('PASS: cartridge and recovery contact sequences with shutdown fallback; reset standby.')
print('PASS: existing dock phase and paused frame sampling, wake gate, authorized recipient guards present.')
