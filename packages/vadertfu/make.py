"""Makes the zip of the Darth Vader port for the Port Manager:  python packages/vadertfu/make.py   ->  bin/packages/VaderTFU_<version>.zip

Everything comes from the Vader project, which is only read, and from this folder. Nothing is packed into an .exe: the converters are plain
.py files, run by the Python Software Foundation's own signed python.exe. No file of a game and no CodeWalker.Core.dll goes in (checked below).
"""
import json
import re
import shutil
import subprocess
import sys
import zipfile
from pathlib import Path

VERSION = "1.2.0"
HERE = Path(__file__).resolve().parent
MANAGER = HERE.parents[1]
VADER = MANAGER.parents[1] / "Claude Game Ports" / "darth vader - gta 5 mash"
SITE = VADER / ".research" / "venv_inst" / "Lib" / "site-packages"
OUT = MANAGER / "bin" / "packages"
TOOLS = ["gta/build_audio.py", "gta/build_dlc.py", "gta/build_hud_ytd.py", "gta/build_ped.py", "gta/build_saber.py",
         "gta/build_target_ytd.py", "gta/build_vfx_ytd.py", "gta/build_ycd.py", "gta/cape_drape.py", "gta/cape_rig.py",
         "gta/choke_table.py", "gta/cwxml_geom.py", "gta/fit_skeleton.py", "gta/tfudata_bin.py", "gta/vfx_table.py",
         "gta/move_clipset.txt", "tfu/anim.py", "tfu/bone_track.py", "tfu/gto.py", "tfu/kapa.py", "tfu/tfu_audio.py", "tfu/vfx.py"]
# what the converters do not need of Python, numpy and Pillow
NO_LIB = {"site-packages", "test", "idlelib", "tkinter", "turtledemo", "ensurepip", "lib2to3", "venv", "pydoc_data", "__pycache__", "sqlite3", "msilib"}
DLLS = ["_bz2.pyd", "_ctypes.pyd", "_decimal.pyd", "_elementtree.pyd", "_hashlib.pyd", "_lzma.pyd", "pyexpat.pyd", "select.pyd", "unicodedata.pyd",
        "_queue.pyd", "libffi-8.dll", "libcrypto-3.dll"]


def python(to):
    base = Path(sys.base_prefix)
    if sys.version_info[:2] != (3, 12):
        sys.exit("run this with Python 3.12: numpy and Pillow in the Vader project are made for it")
    (to / "DLLs").mkdir(parents=True)
    for f in ("python.exe", "python3.dll", "python312.dll", "vcruntime140.dll", "vcruntime140_1.dll", "LICENSE.txt"):
        shutil.copy2(base / f, to / f)
    for f in DLLS:
        shutil.copy2(base / "DLLs" / f, to / "DLLs" / f)
    shutil.copytree(base / "Lib", to / "Lib", ignore=lambda d, names: NO_LIB & set(names))
    libs = to / "Lib" / "site-packages"
    skip = shutil.ignore_patterns("__pycache__", "tests", "*.pyi", "*.lib", "*.pxd", "f2py", "_pyinstaller", "_avif*.pyd", "_webp*.pyd", "_imagingft*.pyd", "_imagingtk*.pyd", "_imagingcms*.pyd")
    for d in ("numpy", "numpy.libs", "PIL"):
        shutil.copytree(SITE / d, libs / d, ignore=skip)
    (to / "python312._pth").write_text("Lib\nDLLs\nLib\\site-packages\n")   # only these: nothing of the player's own Python


def main():
    work = OUT / "vadertfu"
    if work.exists():
        shutil.rmtree(work)
    conv = work / "converter"
    conv.mkdir(parents=True)
    (work / "gta").mkdir()
    shutil.copy2(VADER / "mod" / "build" / "VaderTFU.asi", work / "gta")
    (work / "menu").mkdir()
    shutil.copy2(MANAGER / "bin" / "menu" / "PortMenu.asi", work / "menu")   # for an install by hand; the Port Manager uses its own
    (work / "port.json").write_text(json.dumps({"id": "vadertfu", "version": VERSION, "converter": "convert.cmd"}, indent=1), encoding="utf-8")
    shutil.copy2(HERE / "README.txt", work)
    for f in ("convert.cmd", "convert.py"):
        shutil.copy2(HERE / f, conv)
    for t in TOOLS:   # no addresses of the retail exe in what we publish
        d = conv / "tools" / t
        d.parent.mkdir(parents=True, exist_ok=True)
        d.write_text(re.sub(r"\bFUN_[0-9a-fA-F]{6,8}\b", "TFU's routine", (VADER / "tools" / t).read_text(encoding="utf-8")), encoding="utf-8", newline="\n")
    shutil.copytree(VADER / "installer" / "data", conv / "data")
    shutil.copytree(VADER / "third_party" / "texconv", conv / "texconv")
    python(conv / "python")

    cw = MANAGER / "packages" / "cwtool"
    build = MANAGER / "bin" / "cwtool"
    subprocess.run(["dotnet", "build", cw / "cwtool.csproj", "-c", "Release", "-o", build / "out", "-nologo", "-v", "q", f"-p:BaseIntermediateOutputPath={(build / 'obj').as_posix()}/"], check=True)
    (conv / "cwtool").mkdir()
    for f in ("cwtool.exe", "cwtool.exe.config", "SharpDX.dll", "SharpDX.Mathematics.dll"):   # not CodeWalker.Core.dll
        shutil.copy2(build / "out" / f, conv / "cwtool")
    shutil.copy2(cw / "Program.cs", conv / "cwtool")

    lic = work / "LICENSES"
    lic.mkdir()
    for f in ("numpy_BSD.txt", "Pillow_MIT-CMU.txt", "Python_PSF.txt", "SharpDX_MIT.txt"):
        shutil.copy2(VADER / "installer" / "LICENSES" / f, lic)
    shutil.copy2(conv / "texconv" / "LICENSE.txt", lic / "DirectXTex_texconv_MIT.txt")

    # what must never be in it
    files = [f for f in work.rglob("*") if f.is_file()]
    bad = [f for f in files if f.name.lower() in ("codewalker.core.dll", "update.rpf", "dlclist.xml", "gameconfig.xml") or f.suffix.lower() in
           (".rpf", ".lp", ".gto", ".dds", ".ydd", ".ytd", ".yft", ".ycd", ".ydr", ".ytyp", ".wav", ".ogg", ".b64", ".animations", ".ini", ".pdb")]
    text = [f for f in files if f.suffix.lower() in (".py", ".txt", ".json", ".cmd", ".cs") and "python" not in f.relative_to(work).parts and "LICENSES" not in f.parts]
    home = Path.home().name.lower()
    bad += [f for f in text if home in f.read_text(encoding="utf-8", errors="replace").lower()]
    bad += [f for f in files if f.suffix.lower() in (".exe", ".dll", ".asi") and "python" not in f.relative_to(work).parts and any(home.encode(e) in f.read_bytes().lower() for e in ("utf-8", "utf-16-le"))]
    if bad:
        sys.exit("must not be in the package:\n" + "\n".join(str(f) for f in bad))

    z = OUT / f"VaderTFU_{VERSION}.zip"
    with zipfile.ZipFile(z, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
        for f in sorted(files):
            zf.write(f, f.relative_to(work).as_posix())
    print(f"{z}: {len(files)} files, {z.stat().st_size / 2**20:.1f} MB")


if __name__ == "__main__":
    main()
