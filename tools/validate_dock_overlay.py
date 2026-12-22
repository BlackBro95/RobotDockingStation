#!/usr/bin/env python3
"""Source contracts, not shader/runtime test."""
from pathlib import Path
root=Path(__file__).resolve().parents[1]/'src/Systems'
def read(name): return (root/(name+'.cs')).read_text()
m=read('DockOverlayMask');e=read('EcoCharging');v=read('MaintenanceVisual');h=read('HydraulicArmVisual');link=read('DockOverlayColour')
assert 'mode == OverlayModes.Temperature.ID || mode == OverlayModes.Disease.ID' in m
assert 'display.GetSymbolVisiblity(symbol.hash)' in m
assert 'display.BatchSetSymbolsVisiblity(masked, false)' in m and 'display.BatchSetSymbolsVisiblity(masked, true)' in m
for name in ['EcoPilotVisual','PipePulseVisual','WorkLightVisual','MaintenanceHaloVisual','ConsoleVisual']:
 assert read(name).count('DockOverlayMask.Attach(')==1,name
assert 'DockOverlayMask.Attach(' not in h and 'DockOverlayColour.Attach(template, d)' in h
assert 'if (!composite || diagnosticOverlay) return name;' in h
assert 'if (clip != null && frame >= 0) Pose(clip, frame);' in h
assert 'ShowBodyArmForOverlay' not in e and 'hydraulicArm?.SetDiagnosticOverlay(hide);' in e
a=e[e.index('private void OnOverlayChanged'):e.index('internal bool TryHydraulicContact')]
assert 'SetSymbolVisiblity' not in a and 'maintenanceVisual?.End' not in a
assert 'overlayScreen.OnOverlayChanged += OnOverlayChanged' in e and e.count('overlayScreen.OnOverlayChanged -= OnOverlayChanged')==2
assert 'GetComponentsInChildren<DockOverlayColour>(true)' in e
assert 'source.OnOverlayColourChanged += link.SourceChanged;' in link
assert 'source.OnOverlayColourChanged -= SourceChanged;' in link
assert 'applied = source.OverlayColour;' in link and 'display.OverlayColour = applied;' in link
assert 'if (display.OverlayColour == applied) display.OverlayColour = previous;' in link
assert 'DockOverlayColour.Attach(source, display)' in v
assert 'source.BatchSetSymbolsVisiblity(maskedSymbols, false)' in v
assert 'real.BatchSetSymbolsVisiblity(maskedSymbols, true)' in v
assert 'source.TintColour.a != 0' in v
assert 'DockOverlayMask.IsDiagnostic || failed' not in v
print('PASS: native overlay colour lease, same-frame structural arm, no legacy arm/forced proxy swap, decorative masks and cleanup (source only)')
