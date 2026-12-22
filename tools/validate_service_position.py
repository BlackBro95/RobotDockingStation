#!/usr/bin/env python3
"""Static checks for native waiting loop and service-only height calibration."""
from pathlib import Path
import re, math
root=Path(__file__).resolve().parents[1]
park=(root/'src/Systems/Parking.cs').read_text()
pose=(root/'src/Systems/MaintenancePoseDriver.cs').read_text()
vis=(root/'src/Systems/MaintenanceVisual.cs').read_text()
assert 'EcoVisualOffset = new Vector3(-1.38f, -0.94f, 0f)' in park
assert 'ServiceVisualOffset = new Vector3(0.73f, -1.11f, 0f)' in park
assert 'entry.ServiceSlot && !entry.GraceEco && entry.Target == BayCell(entry.Station, true)' in park
assert 'clip=idle_loop mode=Loop' in park
assert 'mode == KAnim.PlayMode.Loop || mode == KAnim.PlayMode.Paused' in vis
assert '!IsNativeIdle(real)' in vis and '!IsNativeIdle(source)' in vis
assert 'ActiveVisualRecipient' in vis and 'Parking.IsParkedAtService' in vis
lift=float(re.search(r'ServiceLift = (\.\d+)f;',pose).group(1))
assert lift==.28
assert 'y = (ServiceLift - .12f) * deploy;' in pose
assert 'y = ServiceLift - .12f - .035f * (1f - Mathf.Cos(phase)) * weight;' in pose
assert 'y = (ServiceLift - .12f) * (1f - Mathf.SmoothStep' in pose
for phase in (0,math.pi/2,math.pi,math.pi*1.5):
 old=-.12-.035*(1-math.cos(phase))
 new=lift-.12-.035*(1-math.cos(phase))
 assert math.isclose(new-old,.28)
print('PASS: ECO and service parking anchors unchanged; technical idle loop accepted.')
print('PASS: working height calibration +0.28 cell calibrated; contact weighting and smooth deploy/retract present.')
