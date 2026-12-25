"""The two files with settings and marks that build_moves.py reads in each hero's own folder, for the finished lists (the end of char_jobs.py's first part). Run from the project root."""
import json, os, sys; sys.path[:0] = ['tools/anim', 'tools/gta']
import make_jobs as MJ, char_jobs as C
for key in 'redhood nightwing robin catwoman harley batgirl'.split():
    pk = C.CHARS[key]['pkg']; full = C.one_copy(json.load(open(f'.research/re/characters/anims_{pk}.json'))); M = dict(MJ.M); W = f'.research/re/characters/{key}/.research/'
    for a in full: M[a['set'], a['name']] = {**a['x'], 'SequenceName': a['name'], 'SequenceLength': a['len'], 'path': [pk, a['set'], a['name']], 'RateScale': a['rate']}
    sets = {j['set'] for j in json.load(open(f'.research/anim/jobs/char_{key}.json'))}; [os.makedirs(W + d, exist_ok=True) for d in ('anim', 're')]
    json.dump([m for (st, _), m in M.items() if st in sets], open(W + 'anim/_meta.json', 'w'), default=str); json.dump([a for a in full if a['set'] in sets], open(W + 're/anim_notifies_Startup.json', 'w'), default=str)
