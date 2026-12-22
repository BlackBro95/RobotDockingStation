#!/usr/bin/env python3
"""Export only the verified build.sh payload; no install or publish action."""
from pathlib import Path
import hashlib
import re
import zipfile

ROOT = Path(__file__).resolve().parents[1]
DIST = ROOT / "dist"
PAYLOAD = DIST / "RobotDockingStation"
MANIFEST = DIST / "RDS_DIST_SHA256.txt"

def sha(data):
    return hashlib.sha256(data).hexdigest()

def inventory(folder):
    if not folder.is_dir() or folder.is_symlink():
        raise ValueError(f"Invalid folder: {folder}")
    files = {}
    for path in folder.rglob("*"):
        if path.is_symlink() or not (path.is_file() or path.is_dir()):
            raise ValueError(f"Unexpected file type: {path}")
        if path.is_file():
            files[path.relative_to(folder).as_posix()] = path
    return files

def package():
    fixed = ("mod.yaml", "mod_info.yaml", "parking_capacity.txt",
             "THIRD_PARTY_NOTICES.txt", "LICENSE.txt", "TRANSLATION_LICENSE.txt")
    expected = {name: ROOT / name for name in fixed}
    expected.update({"anim/" + name: path for name, path in inventory(ROOT / "anim").items()})
    expected.update({"translation_templates/" + path.name: path
                     for path in (ROOT / "src/Translations").glob("*.json")})
    expected.update({"translation_templates/" + name: ROOT / name
                     for name in ("TRANSLATING.md", "TRANSLATION_LICENSE.txt")})
    expected["translation_templates/validate_translation.py"] = ROOT / "tools/validate_translation.py"
    files = inventory(PAYLOAD)
    if set(files) != set(expected) | {"RobotDockingStation.dll"}:
        raise ValueError("Distribution has missing or extra files. Rebuild with build.sh.")
    if DIST.is_symlink() or MANIFEST.is_symlink() or not MANIFEST.is_file():
        raise ValueError("Invalid distribution manifest")
    blobs = {name: path.read_bytes() for name, path in files.items()}
    if not blobs["RobotDockingStation.dll"]:
        raise ValueError("Empty DLL")
    for name, source in expected.items():
        if blobs[name] != source.read_bytes():
            raise ValueError(f"Payload differs from current source: {name}. Rebuild.")
    # Exact path and hash comparison (build.sh uses LC-dependent sort order).
    entries = {}
    for line in MANIFEST.read_text().splitlines():
        match = re.fullmatch(r"([0-9a-f]{64})  \./(.+)", line)
        if not match or match[2] in entries:
            raise ValueError("Invalid or duplicate manifest entry")
        entries[match[2]] = match[1]
    if entries != {name: sha(data) for name, data in blobs.items()}:
        raise ValueError("Payload integrity check failed. Rebuild.")
    version = re.search(r"^version:[ \t]*([0-9A-Za-z][0-9A-Za-z.-]*)[ \t]*$", blobs["mod_info.yaml"].decode(), re.M)
    if not version:
        raise ValueError("Invalid mod version")
    output = DIST / f"RobotDockingStation_{version[1]}.zip"
    # Exclusive creation; never overwrite an existing export.
    with output.open("xb") as stream:
        try:
            with zipfile.ZipFile(stream, "w", compression=zipfile.ZIP_DEFLATED) as archive:
                for name, data in sorted(blobs.items()):
                    archive.writestr("RobotDockingStation/" + name, data)
            with zipfile.ZipFile(output) as archive:
                if archive.testzip() is not None or set(archive.namelist()) != {"RobotDockingStation/" + n for n in blobs}:
                    raise ValueError("ZIP validation failed")
                for name, data in blobs.items():
                    if sha(archive.read("RobotDockingStation/" + name)) != sha(data):
                        raise ValueError("ZIP content mismatch")
        except BaseException:
            stream.close()
            output.unlink()
            raise
    print(f"Verified distribution: {output}")
    print(f"SHA256: {sha(output.read_bytes())}")
    print("Local archive only. No upload or publication performed.")

if __name__ == "__main__":
    try:
        package()
    except (OSError, ValueError, zipfile.BadZipFile) as error:
        raise SystemExit(f"Distribution not created: {error}")
