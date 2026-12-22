#!/usr/bin/env python3
"""Compare source to 112ao; only new diagnostic guards permitted."""
from pathlib import Path
import sys
from difflib import SequenceMatcher
base=Path(sys.argv[1]).resolve()
cur=Path(__file__).resolve().parents[1]
count=0
files=sorted((base/'src').rglob('*.cs'))
assert {p.relative_to(base) for p in files}=={p.relative_to(cur) for p in (cur/'src').rglob('*.cs')}
for p in files:
 q=cur/p.relative_to(base)
 a=p.read_text().splitlines()
 b=q.read_text().splitlines()
 aa=[x.strip() for x in a];bb=[x.strip() for x in b]
 for op,i,j,k,l in SequenceMatcher(None,aa,bb,autojunk=False).get_opcodes():
  if op=='equal': continue
  assert op=='insert' and bb[k:l]==['if (GlobalOptions.Current.VerboseDiagnostics)'] and aa[i].startswith('Debug.Log('),(p,op,aa[i:j],bb[k:l])
  count+=1
 for kind in ['Debug.Log(', 'Debug.LogWarning(', 'Debug.LogError(']:
  assert [x.strip() for x in a if kind in x] == [x.strip() for x in b if kind in x],(p,kind)
assert count==21,count
print(f'PASS: {count} added guards, all existing log statements and other C# statements preserved (source only)')
