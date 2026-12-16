"""Offline package checks only. Run using Python 3."""
import json,csv,hashlib
from pathlib import Path
root=Path(__file__).resolve().parents[1]
course=json.loads((root/'Design/Hara.json').read_text(encoding='utf8'))
t=0
for b in course['beats']:
    assert t==b['start']<b['end']
    assert b['safe']==(t<20 or t>=85)
    t=b['end']
assert t==course['duration']==90
assert [b['id'] for b in course['beats'][:4]]==['move','jump','slide','dodge']
assert {r['entry'] for r in course['routes']}=={0,2}
for r in course['routes']:
    assert len(r['actions'])==3 and set(r['actions'])<={'jump','slide','move'}
with (root/'Design/Voices.csv').open(encoding='utf8') as f:
    lines=list(csv.DictReader(f))
assert len(lines)==len({r['id'] for r in lines})==8
assert all(None not in r and all(r.values()) for r in lines)
for line in (root/'Reference/SHA256.txt').read_text().splitlines():
    digest,file=line.split('  ',1)
    assert hashlib.sha256((root/'Reference'/file).read_bytes()).hexdigest()==digest,file
print('PASS: reference hashes, timeline, branch data and voice table. Unity runtime not tested.')
