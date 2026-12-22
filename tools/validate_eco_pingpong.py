#!/usr/bin/env python3
"""Static check of the ECO range and triangular phase map, not an ONI runtime test."""
from pathlib import Path
import re
src=(Path(__file__).resolve().parents[1]/'src/Systems/Parking.cs').read_text()
first=int(re.search(r'EcoLoopFirstFrame = (\d+);',src).group(1))
span=int(re.search(r'EcoLoopSpan = (\d+);',src).group(1))
fps=float(re.search(r'EcoLoopInterval = 1f / (\d+)f;',src).group(1))
assert 'EcoLoopSteps = EcoLoopSpan * 2;' in src
assert 'EcoLoopFirstFrame + (phase <= EcoLoopSpan ? phase : EcoLoopSteps - phase)' in src
assert 'entry.EcoLoopPhase = (entry.EcoLoopPhase + 1) % EcoLoopSteps;' in src
seq=[1+first+(p if p<=span else 2*span-p) for p in range(2*span)]
assert seq==[26,27,28,29,30,31,32,31,30,29,28,27]
assert fps==8 and 2*span/fps==1.5
assert 'real.SetPositionPercent((frame + .5f) / entry.EcoLoopClipFrames)' in src
assert 'if (generation != entry.EcoLoopGeneration) return;' in src
assert 'entry.EcoLoopHandle.ClearScheduler()' in src
assert 'private static void ClearRestPose' in src and 'CancelEcoLoop(entry);' in src.split('private static void ClearRestPose',1)[1].split('private static void ClearDockVisual',1)[0]
print('PASS: 26..32..27 then 26, 12 distinct phase steps, nominal period 1.5 s at 8 FPS.')
print('PASS: callback cancellation and generation guard present. Native scheduler and rendering require ONI test.')
