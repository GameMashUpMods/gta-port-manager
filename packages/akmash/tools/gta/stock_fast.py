"""stock.py, four files at a time. The key must be there. Run from the project root."""
import os, subprocess, sys; from concurrent.futures import ThreadPoolExecutor
import stock
def get(job):
    _, there, words = job
    if os.path.exists(there): return
    r = subprocess.run([stock.where.need('CWTOOL'), *words], capture_output=True, text=True, errors='replace')
    if not os.path.exists(there): return there + ': ' + (r.stdout + r.stderr)[-300:]
jobs = [s for s in stock.steps() if s[0] in ('ped', 'xray', 'materials')]
for _, there, _ in jobs: os.makedirs(os.path.dirname(there), exist_ok=True)
with ThreadPoolExecutor(4) as ex: bad = [b for b in ex.map(get, jobs) if b]
if bad: sys.exit('\n'.join(bad))
