#!/usr/bin/env python3
"""Isolated packaging test using placeholder DLLs and simulated dotnet.
Does not compile or validate the C# / ONI runtime."""
from pathlib import Path
from tempfile import TemporaryDirectory
from shutil import copytree, copy2
import os, subprocess
root=Path(__file__).resolve().parents[1]
libs="Assembly-CSharp Assembly-CSharp-firstpass FMODUnity 0Harmony UnityEngine UnityEngine.CoreModule UnityEngine.UIModule UnityEngine.TextRenderingModule Newtonsoft.Json UnityEngine.UI Unity.TextMeshPro".split()
with TemporaryDirectory(prefix='rds-installer-') as tmp:
 t=Path(tmp); project=t/'project'; project.mkdir()
 for d in ['anim','src','tools']: copytree(root/d,project/d)
 for f in ['build.sh','mod.yaml','mod_info.yaml','parking_capacity.txt','TRANSLATING.md','THIRD_PARTY_NOTICES.txt','LICENSE.txt','TRANSLATION_LICENSE.txt']: copy2(root/f,project/f)
 home=t/'home'; home.mkdir()
 managed=home/'.local/share/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data/Managed'; managed.mkdir(parents=True)
 for lib in libs: (managed/(lib+'.dll')).write_text('placeholder')
 bin=t/'bin';bin.mkdir();mock=bin/'dotnet'
 mock.write_text('''#!/usr/bin/env bash
set -eu
[[ -f "$ONI_MANAGED/Assembly-CSharp.dll" ]]
while [[ $# -gt 0 ]]; do
 if [[ "$1" == -o ]]; then shift; mkdir -p "$1"; printf MOCK_RDS > "$1/RobotDockingStation.dll"; printf THIRD_PARTY > "$1/0Harmony.dll"; exit 0; fi
 shift
done
exit 1
''');mock.chmod(0o755)
 env=dict(os.environ, HOME=str(home),PATH=str(bin)+':'+os.environ['PATH'])
 env.pop('ONI_MANAGED',None)
 def run(*args, ok=True, e=env):
  p=subprocess.run(['bash','build.sh',*map(str,args)],cwd=project,env=e,capture_output=True,text=True)
  assert (p.returncode==0)==ok,(p.returncode,p.stdout,p.stderr)
 mods=t/'mods';mods.mkdir()
 local=mods/'Local/RobotDockingStation';local.mkdir(parents=True)
 (local/'parking_capacity.txt').write_text('CUSTOM')
 (local/'config.json').write_text('USER_SETTINGS')
 # Old dist files are not included in the new payload.
 old=project/'dist/RobotDockingStation';old.mkdir(parents=True)
 (old/'obsolete.dll').write_text('OLD')
 run('--install-only',mods,ok=False)
 run(ok=False,e=dict(env,ONI_MANAGED=str(t/'missing')))
 run()
 assert not (local/'RobotDockingStation.dll').exists()
 assert not (old/'obsolete.dll').exists() and not (old/'0Harmony.dll').exists()
 assert (old/'RobotDockingStation.dll').read_text()=='MOCK_RDS'
 assert (old/'THIRD_PARTY_NOTICES.txt').read_bytes()==(root/'THIRD_PARTY_NOTICES.txt').read_bytes()
 assert len(list((old/'anim').rglob('*.*')))==len(list((root/'anim').rglob('*.*')))
 # Install-only works even when dotnet cannot run.
 mock.write_text('#!/bin/sh\nexit 99\n');mock.chmod(0o755)
 run('--install-only',mods)
 assert (local/'RobotDockingStation.dll').read_text()=='MOCK_RDS'
 assert (local/'parking_capacity.txt').read_text()=='CUSTOM'
 assert (local/'config.json').read_text()=='USER_SETTINGS'
 assert not (local/'0Harmony.dll').exists()
 assert (local/'THIRD_PARTY_NOTICES.txt').read_bytes()==(root/'THIRD_PARTY_NOTICES.txt').read_bytes()
 # Test absence and tampering of the required license notice.
 notice=old/'THIRD_PARTY_NOTICES.txt'; original=notice.read_bytes(); notice.unlink()
 run('--install-only',mods,ok=False)
 notice.write_text('CORRUPT')
 run('--install-only',mods,ok=False)
 notice.write_bytes(original)
 # Project and translation terms must match the source and survive install.
 for rel in ('LICENSE.txt','TRANSLATION_LICENSE.txt','translation_templates/TRANSLATION_LICENSE.txt'):
  expected=(root/Path(rel).name).read_bytes()
  assert (old/rel).read_bytes()==expected,rel
  assert (local/rel).read_bytes()==expected,rel
  f=old/rel; f.unlink()
  run('--install-only',mods,ok=False)
  f.write_text('CORRUPT')
  run('--install-only',mods,ok=False)
  f.write_bytes(expected)
  assert (local/rel).read_bytes()==expected,rel
 run('--install-only',mods)
 # Files not present in the manifest and symlinks must also be rejected.
 extra=old/'anim'/'unexpected.dll';extra.write_text('unexpected')
 run('--install-only',mods,ok=False)
 assert not (local/'anim'/'unexpected.dll').exists()
 extra.unlink()
 link=old/'anim'/'unexpected-link';link.symlink_to(old/'RobotDockingStation.dll')
 run('--install-only',mods,ok=False)
 assert not (local/'anim'/'unexpected-link').exists()
 link.unlink()
 # The valid payload can still install after extra files are removed.
 run('--install-only',mods)
 # Tampered staged binary rejected, target unchanged.
 (old/'RobotDockingStation.dll').write_text('CORRUPT')
 run('--install-only',mods,ok=False)
 assert (local/'RobotDockingStation.dll').read_text()=='MOCK_RDS'
 run('--install-only','',ok=False)
 print('PASS: simulated build, Steam discovery, explicit invalid override, clean distribution, install-only, config preservation, extra file/symlink rejection, project/translation/third-party notices inclusion/validation and tamper rejection (mock DLLs only)')
