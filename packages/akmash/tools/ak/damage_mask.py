"""The mask of the red picture when he is hurt, which tools/gta/build_hud.py reads -> .research/fx/tex. Run from the project root."""
import build_fx as F
F.open_all(); k = F.PK['Startup']; print(F.texture(k, next(e['i'] for e in k.exports if e['name'] == 'luminolFlashMask' and k.ref(e['cls']) == 'Texture2D') + 1))
