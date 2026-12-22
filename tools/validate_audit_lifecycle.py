#!/usr/bin/env python3
"""Source-contract checks for the Fleet UI teardown change (not a Unity test)."""
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
SOURCE = (ROOT / "src/Systems/FleetMenu.cs").read_text()

def body(start, next_method):
    a = SOURCE.index(start)
    b = SOURCE.index(next_method, a + len(start))
    return SOURCE[a:b]

def main():
    acquire = body("private void AcquireCameraControl()", "private void ReleaseCameraControl()")
    release = body("private void ReleaseCameraControl()", "private int worldFilter")
    show = body("protected override void OnShow(bool show)", "internal void RequestImmediateRefresh()")
    cleanup = body("protected override void OnCleanUp()", "private static Sprite RenameSprite()")
    forget = body("internal static void ForgetScreen(", "[HarmonyPatch(typeof(ManagementMenu)")
    close = body("private void CloseRename()", "private static void Label(")
    assert "lockedCamera = camera;" in acquire
    assert "previousCameraLock = camera.DisableUserCameraControl;" in acquire
    assert "var camera = lockedCamera;" in release
    assert "CameraController.Instance" not in release
    assert "camera != null && camera.DisableUserCameraControl" in release
    assert "camera.DisableUserCameraControl = previous;" in release
    assert release.index("cameraControlSaved = false;") < release.index("camera.DisableUserCameraControl = previous;")
    assert "if (show) ReleaseCameraControl();" in show and "if (!show) ReleaseCameraControl();" in show
    assert "finally" in cleanup and "ReleaseCameraControl();" in cleanup and "base.OnCleanUp();" in cleanup
    assert "FleetMenu.ForgetScreen(this);" in cleanup
    assert "if (!ReferenceEquals(screen, destroyed)) return;" in forget
    assert all(x in forget for x in ("screen = null;", "data = null;", "owner = null;"))
    assert close.index("renameOverlay = null;") < close.index("overlay.SetActive(false);")
    assert "if (wasEditing && KScreenManager.Instance != null) SetIsEditing(false);" in close
    assert "if (renameEditing && renameOverlay == null) CloseRename();" in SOURCE
    assert not re.search(r'\bCameraController.Instance.DisableUserCameraControl\s*=', SOURCE)
    print("PASS: captured camera, conditional restore, hide/cleanup, identity guard and editor teardown (source only).")

if __name__ == "__main__":
    main()
