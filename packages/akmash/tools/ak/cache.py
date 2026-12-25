"""Reads the game's large packages once, so that the other scripts find them ready in .research/re. Run from the project root."""
import os, defaults as D
for n in ('BmGame', 'Engine', 'GameFramework', 'Core', 'Startup'):
    if os.path.exists(D.C + n + '.upk'): print(n, len(D.pkg(n).exports))
