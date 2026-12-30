"""Makes the zip of the Batman port for the Port Manager:  python packages/akmash/make.py   ->  bin/packages/AKMash_<version>.zip
(make.py converter <folder>: only the converter, for a try)

Everything comes from the release candidate in the Batman project, which is only read, and from this folder. Nothing is packed into an .exe: the converters are
plain .py files, run by the Python Software Foundation's own signed python.exe. No file of a game and no CodeWalker.Core.dll goes in (checked below).
"""
import ast, json
import os
import re
import shutil
import subprocess
import sys
import zipfile
from pathlib import Path

VERSION = "1.1.0"
HERE = Path(__file__).resolve().parent
MANAGER = HERE.parents[1]
MODS = MANAGER.parents[1] / "Claude Game Ports"
BATMAN, VADER = MODS / "Arkham Knight - GTA 5 Mash", MODS / "darth vader - gta 5 mash"
CANDIDATE = BATMAN / ".research" / "release_candidate_2026-12-24"
PLUGIN = BATMAN / ".research" / "release_1.1.0" / "AKMash.asi"   # 1.0.2 and the menu all ports share
OUT = MANAGER / "bin" / "packages"
SNDFILE = Path(os.environ.get("AK_SNDFILE", MANAGER / "bin/sndfile"))   # the official build of libsndfile: sndfile.dll and its licence
UMODEL = Path(os.environ.get("AK_UMODEL", MANAGER / "bin/umodel"))      # Gildor's umodel, as downloaded

sys.path.insert(0, str(MANAGER / "packages" / "vadertfu"))
from make import python   # the same Python as in the Vader package

# (file, text, what stands there instead). Every text must be there exactly once.
EDITS = [
    # the caches: two scripts may ask for the same one at the same time
    ("ak/defaults.py", "    if not os.path.exists(f): pickle.dump(Pkg(C + n + '.upk').load(), open(f, 'wb'), 4)\n",
     "    if not os.path.exists(f):\n        with open(f'{f}.{os.getpid()}', 'wb') as o: pickle.dump(Pkg(C + n + '.upk').load(), o, 4)\n        try: os.replace(o.name, f)\n        except PermissionError: os.remove(o.name)  # another script was first\n"),
    ("characters/chars.py", "    if not os.path.exists(f): pickle.dump(Pkg(IDX[n]).load(),open(f,'wb'),4)\n",
     "    if not os.path.exists(f):\n        with open(f'{f}.{os.getpid()}','wb') as o: pickle.dump(Pkg(IDX[n]).load(),o,4)\n        try: os.replace(o.name,f)\n        except PermissionError: os.remove(o.name)  # another script was first\n"),
    # the package holds this set several times, small ones for single scenes too: the one with the most clips is needed
    ("ak/export.py", "    if have(fixed + 'Takedown_Cape_Anims.*'): return\n",
     "    k, o, tg = 'Anim_Scarecrow_SF', 'Stagg_B3_Anim_TG_BM', '.research/anim/tg'\n    if not have(tg):\n        run(('/BmGame/CookedPCConsole', '-uncook -groups', tg, k, o, 'AnimSet', tg + '/**/' + o + '.psa'), False)\n"
     "        big = max(glob.glob(tg + '/**/' + o + '.psa', recursive=True), key=os.path.getsize)\n        for e in ('.psa', '.config', '.props.txt'): shutil.copy(big[:-4] + e, '.research/anim/umodel/' + k + '/AnimSet/')\n    if have(fixed + 'Takedown_Cape_Anims.*'): return\n"),
    # three pictures of the grapnel gun are in another package
    ("ak/export.py", "    if group == 'car':\n", "        for x in 'DNS': add('.research/props/mat', 'BmGame', png, 'Equipment_GrappleGun_' + x, 'Texture2D')\n    if group == 'car':\n"),
    # Azrael's sword is in a package of its own
    ("ak/export.py", "        add(E + 'chars', 'Playable_DLCRedHood_Std_SF', d=DLC)\n", "        add(E + 'chars', 'Playable_DLCRedHood_Std_SF', d=DLC)\n        add(E + 'chars_gltf', 'Showcase_Players_Azrael', '-gltf -png')\n"),
    # without Blender
    ("gta/build_thugs.py", "[where.need('BLENDER'), '-b', '--factory-startup', '-P', str(Path(__file__).with_name('lod_blender.py')), '--', ", "[sys.executable, str(Path(__file__).with_name('lod.py')), "),
    # without numba
    ("gta/scalp_shade.py", "import numba as nb, numpy as np\n", "import numpy as np; from scalp_raster import raster\n"),
    # without ffmpeg
    ("ak/build_audio.py", "p = subprocess.run(['ffmpeg', '-v', 'warning', '-threads', '1', '-i', '-', '-f', 'f32le', '-c:a', 'pcm_f32le', '-'], input=ogg, capture_output=True); x = np.frombuffer(p.stdout, '<f4')", "x = snd.vorbis(ogg)"),
    ("ak/build_audio.py", "        if p.stderr: m['warning'] = p.stderr.decode(errors='replace').strip()[:200]\n", ""),
    ("ak/build_audio.py", "x = x.reshape(-1, m['channels'])[:, ORDER.get(m['channels'], slice(None))]; ", ""),
    ("ak/build_audio.py", "import defaults as D\n", "import defaults as D, snd\n"),
    # 1.0.1: the deep bass layers came out silent
    ("ak/build_audio.py", "        y=int.from_bytes(x,'little'); m=y&((1<<mb)-1)", "        if b0==b1: assert not x or not x[0]&1; out.append(page([x],min(g,total) if i+1==len(pk) else g,seq,4 if i+1==len(pk) else 0)); seq+=1; continue  # files with one block size (deep bass, 6 kHz) keep whole Vorbis packets\n        y=int.from_bytes(x,'little'); m=y&((1<<mb)-1)"),
    ("ak/build_music.py", "p = subprocess.run(['ffmpeg', '-v', 'error', '-threads', '1', '-i', '-', '-f', 'f32le', '-'], input=ogg, capture_output=True); assert not p.stderr, (i, p.stderr[:200])\n    x = np.frombuffer(p.stdout, '<f4').reshape(-1, m['channels']); ", "x = snd.vorbis(ogg); "),
    ("ak/build_music.py", "    if how == 'loop': x =", "    if m['mask'] == 8: x = x * 0  # subwoofer only (thunder): the original leaves it out of its stereo mix, and score.h mixes in stereo\n    if how == 'loop': x ="),
    ("ak/build_music.py", "import numpy as np, build_audio as BA, ", "import numpy as np, snd, build_audio as BA, "),
]


def tools(to):
    skip = {"lab", "__pycache__", "cwtool"}
    for f in (CANDIDATE / "tools").rglob("*.py"):
        rel = f.relative_to(CANDIDATE / "tools")
        if not skip & set(rel.parts) and not f.name.startswith("_") and rel.as_posix() not in ("build_all.py", "install.py", "gta/lod_blender.py"):
            s = f.read_text(encoding="utf-8")
            for name, a, b in EDITS:
                if name == rel.as_posix():
                    if s.count(a) != 1:
                        sys.exit(f"{name} has changed, look at EDITS: {a[:80]}")
                    s = s.replace(a, b)
            s = music(s) if rel.as_posix() == "ak/build_music.py" else s
            s = re.sub(r"(?s)@nb\.njit\ndef raster.*?\n\n", "", s) if rel.as_posix() == "gta/scalp_shade.py" else s
            (to / rel).parent.mkdir(parents=True, exist_ok=True)
            (to / rel).write_text(s, encoding="utf-8", newline="\n")
    shutil.copytree(HERE / "tools", to, dirs_exist_ok=True, ignore=shutil.ignore_patterns("__pycache__"))


def music(s):
    """the program call that packs a sound"""
    s, n = re.subn(r"p = subprocess\.run\(\['ffmpeg'[^\n]*?'adpcm_ima_wav'[^\n]*?capture_output=True\); w = p\.stdout; ", "w = snd.adpcm(x * k); ", s)
    if n != 1:
        sys.exit("ak/build_music.py has changed, look at music()")
    return s


def lists(to):
    """which clip is used for what: names and numbers. '@/' stands for the folder the converter works in"""
    (to / "jobs").mkdir(parents=True)
    home = BATMAN.as_posix() + "/"
    for f in sorted((BATMAN / ".research/anim/jobs").glob("*.json")):
        s = json.dumps(json.loads(f.read_text(encoding="utf-8")), separators=(",", ":")).replace("\\\\", "/")
        (to / "jobs" / f.name).write_text(s.replace('"' + home, '"@/'), encoding="utf-8")
    shutil.copy2(BATMAN / ".research/anim/cuts.json", to)
    clips = json.loads((BATMAN / ".research/anim/clips.json").read_text(encoding="utf-8"))["clips"]
    (to / "clips.json").write_text(json.dumps([{k: c[k] for k in ("set", "sequence")} for c in clips], separators=(",", ":")), encoding="utf-8")


def converter(conv):
    tools(conv / "tools")
    only_used(conv / "tools")
    lists(conv / "lists")
    for f in ("convert.cmd", "convert.py"):
        shutil.copy2(HERE / f, conv)
    shutil.copytree(VADER / "third_party" / "texconv", conv / "texconv")
    shutil.copytree(UMODEL, conv / "umodel")
    shutil.copytree(SNDFILE, conv / "sndfile")
    python(conv / "python")
    for f in ("_socket.pyd", "_multiprocessing.pyd"):   # the clips are made by several processes, and Python's own module for that asks for both
        shutil.copy2(Path(sys.base_prefix) / "DLLs" / f, conv / "python" / "DLLs" / f)
    (conv / "python" / "python312._pth").unlink()   # the scripts find each other by their own folder; convert.py keeps the player's own Python out
    cw, build = MANAGER / "packages" / "cwtool", MANAGER / "bin" / "cwtool"
    subprocess.run(["dotnet", "build", cw / "cwtool.csproj", "-c", "Release", "-o", build / "out", "-nologo", "-v", "q", f"-p:BaseIntermediateOutputPath={(build / 'obj').as_posix()}/"], check=True)
    (conv / "cwtool").mkdir()
    for f in ("cwtool.exe", "cwtool.exe.config", "SharpDX.dll", "SharpDX.Mathematics.dll"):   # not CodeWalker.Core.dll
        shutil.copy2(build / "out" / f, conv / "cwtool")
    shutil.copy2(cw / "Program.cs", conv / "cwtool")


def only_used(to):
    """away with the scripts that no step calls or imports; no addresses of the retail exe in what we publish"""
    files = {}   # one name can stand in two folders
    for f in to.rglob("*.py"):
        files.setdefault(f.stem, []).append(f)
    seen, todo = set(), set(re.findall(r"(\w+)\.py\b", (HERE / "convert.py").read_text(encoding="utf-8"))) & set(files)
    while todo:
        seen.add(n := todo.pop())
        s = "\n".join(f.read_text(encoding="utf-8") for f in files[n])
        names = set(re.findall(r"[/'\"](\w+)\.py\b", s))
        for line in re.findall(r"(?m)(?:^|;|:)[ \t]*(?:import|from)[ \t]+([^\n;#]+)", s):
            names |= set(re.findall(r"\w+", line))
        todo |= names & set(files) - seen
    for f in to.rglob("*.py"):
        if f.stem not in seen:
            f.unlink()
        else:
            f.write_text(re.sub(r" ?\b0x14[0-9a-fA-F]{7}\b", "", f.read_text(encoding="utf-8")), encoding="utf-8", newline="\n")
    left = {f.stem for f in to.rglob("*.py")}
    lost = {m for f in to.rglob("*.py") for m in imports(f)} & {f.stem for f in (CANDIDATE / "tools").rglob("*.py")} - left
    if lost:
        sys.exit(f"left out, but imported: {lost}")


def imports(f):
    for n in ast.walk(ast.parse(f.read_text(encoding="utf-8"))):
        if isinstance(n, ast.Import):
            yield from (a.name for a in n.names)
        elif isinstance(n, ast.ImportFrom) and n.module:
            yield n.module


def main():
    work = OUT / "akmash"
    if work.exists():
        shutil.rmtree(work)
    conv = work / "converter"
    conv.mkdir(parents=True)
    (work / "gta").mkdir()
    shutil.copy2(PLUGIN, work / "gta")
    (work / "menu").mkdir()
    shutil.copy2(MANAGER / "bin" / "menu" / "PortMenu.asi", work / "menu")   # for an install by hand; the Port Manager uses its own
    (work / "port.json").write_text(json.dumps({"id": "akmash", "version": VERSION, "converter": "convert.cmd"}, indent=1), encoding="utf-8")
    (work / "README.txt").write_text((HERE / "README.txt").read_text(encoding="utf-8").replace("@VERSION@", VERSION), encoding="utf-8")
    converter(conv)

    lic = work / "LICENSES"
    lic.mkdir()
    for f in ("numpy_BSD.txt", "Pillow_MIT-CMU.txt", "Python_PSF.txt", "SharpDX_MIT.txt"):
        shutil.copy2(VADER / "installer" / "LICENSES" / f, lic)
    shutil.copy2(conv / "texconv" / "LICENSE.txt", lic / "DirectXTex_texconv_MIT.txt")
    shutil.copy2(conv / "umodel" / "LICENSE.txt", lic / "UE_Viewer_MIT.txt")
    shutil.copytree(HERE / "LICENSES", lic, dirs_exist_ok=True)   # SDL2, libsndfile and the libraries inside it

    # what must never be in it
    files = [f for f in work.rglob("*") if f.is_file()]
    bad = [f for f in files if f.name.lower() in ("codewalker.core.dll", "update.rpf", "dlclist.xml", "gameconfig.xml") or f.suffix.lower() in
           (".rpf", ".upk", ".wad", ".psa", ".psk", ".gltf", ".pkl", ".npz", ".dds", ".ydd", ".ytd", ".yft", ".ycd", ".ydr", ".ytyp", ".wav", ".ogg", ".b64", ".bin", ".ini", ".pdb", ".zip", ".7z")]
    text = [f for f in files if f.suffix.lower() in (".py", ".txt", ".json", ".cmd", ".cs") and "python" not in f.relative_to(work).parts and "LICENSES" not in f.parts]
    home = Path.home().name.lower()
    bad += [f for f in text if home in f.read_text(encoding="utf-8", errors="replace").lower()]
    bad += [f for f in files if f.suffix.lower() in (".exe", ".dll", ".asi") and "python" not in f.relative_to(work).parts and any(home.encode(e) in f.read_bytes().lower() for e in ("utf-8", "utf-16-le"))]
    if bad:
        sys.exit("must not be in the package:\n" + "\n".join(str(f) for f in bad))

    z = OUT / f"AKMash_{VERSION}.zip"
    with zipfile.ZipFile(z, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
        for f in sorted(files):
            zf.write(f, f.relative_to(work).as_posix())
    print(f"{z}: {len(files)} files, {z.stat().st_size / 2**20:.1f} MB")


if __name__ == "__main__":
    if sys.argv[1:2] == ["converter"]:
        converter(Path(sys.argv[2]))
    else:
        main()
