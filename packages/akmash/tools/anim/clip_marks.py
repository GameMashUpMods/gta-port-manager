"""The marks of the clips in lists/clips.json -> .research/anim/clips.json, the part of make_clips.py that build_audio.py reads. Run from the project root."""
import json, sys; sys.path[:0] = ['tools/anim']
import make_jobs as MJ
C = json.load(open(sys.argv[1]))
for c in C: c['notifies'] = [{k: v for k, v in x.items() if k not in ('CharacterFilters', 'CookedAndBackUpEventName')} for x in MJ.N[c['set'], c['sequence']]]
json.dump(dict(clips=C), open('.research/anim/clips.json', 'w')); print(len(C), 'clips')
