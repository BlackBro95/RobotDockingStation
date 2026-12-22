#!/usr/bin/env python3
"""Extract only requested original R3 ECO strips and their metadata (no execution of incoming scripts)."""
import sys,zipfile,json
from generate_effects import ROOT,sha
IDS=['eco_pad_start','eco_pad_charge_loop','eco_pad_stop','eco_pad_particles','eco_pad_energy_rings','flydo_charge_aura']
zpath=__import__('pathlib').Path(sys.argv[1]);prefix='RDS_Folha_Sprites_R3/effects/'
out=ROOT/'source'/'eco_r3';out.mkdir(parents=True,exist_ok=True)
with zipfile.ZipFile(zpath) as z:
    doc=json.loads(z.read(prefix+'efeitos.json'))
    entries=[]
    for name in IDS:
        e=next(e for e in doc['effects'] if e['name']==name)
        f=out/(name+'.png');f.write_bytes(z.read(prefix+e['strip']))
        entries.append({**e,'local_file':str(f.relative_to(ROOT)),'sha256':sha(f)})
    (ROOT/'eco_r3_source_manifest.json').write_text(json.dumps({'archive_sha256':sha(zpath),'source_revision':doc['revision'],'effects':entries},indent=2,ensure_ascii=False)+'\n')
