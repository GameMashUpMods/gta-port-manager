"""What the radio and the people in the original's open city say -> .research/re/chatter.json, for build_music.py and build_text.py. Run from the project root."""
import glob, json, os, sys; sys.path[:0] = ['tools/ak', 'tools/anim']
import build_audio as BA, objects as O, lz; D = BA.D
D.find(True, 'Object'); A = {}
for n in ('BARKSET_OW_CHOPPERS*', 'BARKSET_OW_THUG*', 'BARKSET_OW_MILITIA*', 'BARKSET_CARS-CopMale*CH1A*', 'BARKSET_CARS-CopMale*CH5B*'):
    for g in sorted(glob.glob(D.C + n)):
        b = os.path.basename(g)[:-4]; P = D.pkg(b); got = dict(AkDialogueEvent={}, AkDialogueLineSingle={}, AkDialogueConversationDynamic={})
        for e in P.exports:
            c = P.ref(e['cls'])
            if c in got: got[c][e['name']] = O.decode(P, e)
        E, L, C = got.values()
        for k, l in L.items():
            v = E.get(l.get('DialogueEvent'))
            if not v: continue
            q = A.setdefault(k, dict(sound=v['SoundEvent'], text=(v.get('DialogueText') or [''])[0], s=v.get('SourceLanguageDryDuration'), flags=l.get('RawBarkFlags', ''), voice=l.get('DialogueVoice'), type=l.get('DialogueType'), chapters=l.get('ChapterFlags'), packs=[]))
            if b not in q['packs']: q['packs'].append(b)
        for k, l in C.items(): A.setdefault('~' + k, [x['DynamicLine'] for x in l['DynamicConversationLines']])
json.dump(A, open('.research/re/chatter.json', 'w', encoding='utf-8'), indent=0); print(len(A), 'lines and talks')
