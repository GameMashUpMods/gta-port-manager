"""Makes Darth Vader's files from the player's own copy of Star Wars: The Force Unleashed.

Started by the Port Manager (convert.cmd), which says everything through environment variables:
    PORT_STEP=build   PORT_GAME = The Force Unleashed, PORT_GTA = GTA V (both are only read), PORT_OUT = where the finished files go
    PORT_STEP=open    PORT_FILE = a copy of GTA's update.rpf, to be opened for the mods folder
    PORT_CODEWALKER   CodeWalker.Core.dll, which the player got themselves
It never goes online and writes nothing to either game's folder.

  extract   The Force Unleashed's level packs                          tools/tfu/kapa.py
  key       GTA's archive key from the player's own GTA5.exe            cwtool key
  ped       Vader on GTA's skeleton                                     fit_skeleton.py, build_ped.py
  anims     his clips and the choke victim's                            build_ycd.py
  saber     the lightsaber                                              build_saber.py
  hud       HUD, reticle, Force effects                                 build_hud_ytd.py, build_target_ytd.py, build_vfx_ytd.py
  data      tables the plugin loads                                     vfx.py, vfx_table.py, bone_track.py, choke_table.py, tfudata_bin.py
  audio     sounds                                                      tfu_audio.py, build_audio.py
  dlc       all of it as one GTA pack                                   build_dlc.py, cwtool mkrpf
"""
import os
import shutil
import subprocess
import sys
import tempfile
import threading
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

HERE = Path(__file__).resolve().parent
TOOLS, DATA, CWTOOL, TEXCONV = HERE / "tools", HERE / "data", HERE / "cwtool" / "cwtool.exe", HERE / "texconv" / "texconv.exe"

TFU_PACKS = {"gp": "gp_pc.lp", "kashyyyk_prologue": "kashyyyk_prologue_pc.lp",
             "playerdarthvader": "playerdarthvader.actor.xml_pc.lp"}
# Single files from other packs: Starkiller's dash attack clip (Vader has no DashSweep block; DASH_AIR_ATK_RE §1.2).
TFU_PICKS = [("player", "player.actor.xml_pc.lp", "*player_ma_com_dash_saber.animations"),
             ("player", "player.actor.xml_pc.lp", "Scum/runtime/choreData/Player/player.ChoreSet.xml")]
# The TFU build this was made and tested with (Steam, Ultimate Sith Edition, build 6522).
TESTED_TFU = {"SWTFU.exe": 15421440}
VADER_GTO = "playerdarthvader/Scum/characters/PCDX/maleBrute/rigs/darthVader/mb_darthVader.gto"
TROOPER_GTO = "kashyyyk_prologue/Scum/characters/PCDX/maleAverage/rigs/trooperStormClassic/ma_trooperStormClassic.gto"
VICTIM_CLIP = "kashyyyk_prologue/Scum/animation/characters/PCDX/MaleAverage/common/combat/ma_com_grapple_vader_choke.animations"
CHOKE_CLIP = "playerdarthvader/Scum/animation/characters/PCDX/malebrute/darthvader/combat/darthVader_mb_com_grapple_choke.animations"
OSD_DIR = "kashyyyk_prologue/Scum/Assets/Anark/export/OSD_default"
TARGET_DDS = "kashyyyk_prologue/Scum/Assets/Anark/maps/targeting"
STOCK_PED = r"x64v.rpf\models\cdimages\streamedpeds_mp.rpf\mp_m_freemode_01.yft"
ANIM_DICTS = [("all", "vadertfu@base"), ("move", "move_vadertfu"), ("grip", "vadertfu@grip"),
              ("player", "vadertfu@player"), ("push", "vadertfu@push")]
DLC_REL = "mods/update/x64/dlcpacks/vadertfu/dlc.rpf"


class Fault(Exception):
    """Its text is the last line the player sees: a plain sentence."""


said = threading.Lock()


def log(msg):
    with said:
        print(msg.replace(os.environ.get("USERPROFILE") or "\0", "%USERPROFILE%"), flush=True)   # no account names in a shared log


class Runner:
    def __init__(self, work: Path):
        self.work, self.abort = work, False
        self.env = dict(os.environ, VT_WORK=str(work), TEXCONV=str(TEXCONV), PYTHONIOENCODING="utf-8")
        self.env.pop("PYTHONPATH", None)

    def _run(self, cmd, what, env=None, cwd=None):
        if self.abort:          # another step already failed: stop the remaining jobs quickly
            raise Fault("stopped after an earlier step failed")
        t0 = time.time()
        for attempt in (1, 2):   # one retry: a step can be interrupted (antivirus scan, a stray console event)
            # CREATE_NO_WINDOW | CREATE_NEW_PROCESS_GROUP: no console windows, and console Ctrl+C events never
            # reach the converters or the tools they start (texconv)
            p = subprocess.run([str(c) for c in cmd], capture_output=True, text=True, encoding="utf-8",
                               errors="replace", env=env or self.env, cwd=cwd or self.work,
                               creationflags=0x08000000 | 0x00000200)
            if p.returncode == 0:
                break
            tail = "\n".join((p.stdout + "\n" + p.stderr).strip().splitlines()[-25:])
            log(f"FAILED (attempt {attempt}): {what}\n{tail}")
        else:
            self.abort = True
            raise Fault(f"The step \"{what}\" failed")
        log(f"  {what} ({time.time() - t0:.0f} s)")
        return p.stdout

    def py(self, script: str, *args, what=None, env_extra=None):
        path = TOOLS / script
        cmd = [sys.executable, "-I", path, *args]
        env = dict(self.env, **(env_extra or {}))
        return self._run(cmd, what or Path(script).stem, env=env)

    def cw(self, *args, what=None):
        return self._run([CWTOOL, *args], what or f"cwtool {args[0]}")

    def texconv(self, *args, what="texconv"):
        return self._run([TEXCONV, "-nologo", *args], what)


def build(gta: Path, tfu: Path, work: Path, out: Path):
    """Runs every converter and writes the finished files to out, laid out like the GTA folder."""
    for d in ("extract", "gta", "vaderped/xml", "vaderanim", "choke", "bin", "saber", "hud", "softlock", "target",
              "force/vfx", "vfxbuild", "gen", "audio/wav", "audio/p5/wav", "dlcstage"):
        (work / d).mkdir(parents=True, exist_ok=True)
    X = work / "extract"
    run = Runner(work)
    key = work / "key.b64"
    steps = {"n": 0}
    TOTAL = 16

    def step(name):
        steps["n"] += 1
        log(f"[{steps['n']}/{TOTAL}] {name}")

    step("Reading your TFU level packs")
    with ThreadPoolExecutor(3) as ex:
        list(ex.map(lambda kv: run.py("tfu/kapa.py", "extract", tfu / "LevelPacks" / kv[1], X / kv[0],
                                      what=f"extract {kv[1]}"), TFU_PACKS.items()))
    for sub, pack, match in TFU_PICKS:
        run.py("tfu/kapa.py", "extract", tfu / "LevelPacks" / pack, X / sub, "--match", match, what=f"extract {match} from {pack}")
    gto = X / VADER_GTO
    if not gto.exists():
        raise Fault("Vader's model was not found in your TFU packs.")

    step("Reading GTA's archive key from your GTA5.exe")
    run.cw("key", gta, key, what="cwtool key")
    step("Exporting GTA's ped skeleton")
    run.cw("extract", gta, key, STOCK_PED, work / "gta", "--xml", what="cwtool extract mp_m_freemode_01.yft")

    VP = work / "vaderped"
    step("Fitting GTA's skeleton to Vader")
    run.py("gta/fit_skeleton.py", gto, work / "gta" / "mp_m_freemode_01.yft.xml", VP / "vadertfu.yft.xml",
           VP / "bone_map.json")

    def ped():
        run.py("gta/build_ped.py", gto, X, VP / "vadertfu.yft.xml", VP / "bone_map.json", VP / "xml")
        for e in ("ydd", "ytd", "ymt", "yft"):
            run.cw("xml2bin", VP / "xml" / f"vadertfu.{e}.xml", work / "bin", what=f"pack vadertfu.{e}")

    def lists():
        for n in ("all", "move", "grip", "griphold", "player", "push"):
            t = (DATA / "anim" / f"{n}.txt").read_text(encoding="utf-8").replace("$X/", X.as_posix() + "/")
            (work / "vaderanim" / f"{n}.txt").write_text(t, encoding="utf-8")

    # Clips retarget independently, so each dictionary is built in parts on all cores and the parts are joined in
    # list order: the result is byte-identical to one build_ycd run over the whole list.
    def anim_parts(lst, name, size=12):
        entries = [l for l in (work / "vaderanim" / f"{lst}.txt").read_text(encoding="utf-8").splitlines() if l.strip()]
        return [(name, i, entries[k:k + size]) for i, k in enumerate(range(0, len(entries), size))]

    def anim_part(job):
        name, i, entries = job
        lst = work / "vaderanim" / "parts" / f"{name}.{i:03d}.txt"
        lst.parent.mkdir(parents=True, exist_ok=True)
        lst.write_text("\n".join(entries) + "\n", encoding="utf-8")
        part = lst.with_suffix(".ycd.xml")
        run.py("gta/build_ycd.py", gto, VP / "xml" / "vadertfu.yft.xml", VP / "bone_map.json", part, f"@{lst}",
               what=f"animations {name} #{i + 1}")
        return part

    def anim_join(name, parts):
        clips, anims = [], []
        for p in parts:
            t = p.read_text(encoding="utf-8")
            clips.append(t[t.index(" <Clips>\n") + len(" <Clips>\n"):t.index(" </Clips>\n")])
            anims.append(t[t.index(" <Animations>\n") + len(" <Animations>\n"):t.index(" </Animations>\n")])
        xml = work / "vaderanim" / f"{name}.ycd.xml"
        xml.write_text('<?xml version="1.0" encoding="UTF-8"?>\n<ClipDictionary>\n <Clips>\n' + "".join(clips) +
                       " </Clips>\n <Animations>\n" + "".join(anims) + " </Animations>\n</ClipDictionary>\n",
                       encoding="utf-8")
        run.cw("xml2bin", xml, work / "bin", what=f"pack {name}.ycd")

    def victim():
        xml = work / "choke" / "vadertfu@victim.ycd.xml"
        run.py("gta/build_ycd.py", X / TROOPER_GTO, VP / "vadertfu.yft.xml", VP / "bone_map.json", xml, X / VICTIM_CLIP,
               what="animations vadertfu@victim", env_extra={"VT_ALIGN_RIG": str(gto)})
        run.cw("xml2bin", xml, work / "bin", what="pack vadertfu@victim.ycd")

    def saber():
        run.py("gta/build_saber.py", X, work / "saber")
        for e in ("ydr", "ytd", "ytyp"):
            run.cw("xml2bin", work / "saber" / f"vadertfu_saber.{e}.xml", work / "bin", what=f"pack vadertfu_saber.{e}")

    def hud():
        run.py("gta/build_hud_ytd.py", X / OSD_DIR, work / "hud")
        run.cw("xml2bin", work / "hud" / "vadertfu_hud.ytd.xml", work / "bin", what="pack vadertfu_hud.ytd")

    def target():
        dds = [X / TARGET_DDS / f"VFX_Misc_TargetingSmoke_{s}.dds" for s in ("02", "Back")]
        run.texconv("-ft", "png", "-y", "-o", work / "softlock", *dds, what="texconv reticle")
        run.py("gta/build_target_ytd.py", work / "softlock", work / "target")
        run.cw("xml2bin", work / "target" / "vadertfu_target.ytd.xml", work / "bin", what="pack vadertfu_target.ytd")

    effects = [l.strip() for l in (DATA / "vfx_effects.txt").read_text(encoding="utf-8").splitlines() if l.strip()]
    jsons = [work / "force" / "vfx" / f"{e}.json" for e in effects]

    def vfx_dumps():
        with ThreadPoolExecutor(4) as ex:
            list(ex.map(lambda e: run.py("tfu/vfx.py", e, "--root", X, "-o", work / "force" / "vfx" / f"{e}.json",
                                         what=f"effect {e}"), effects))

    def vfx_tex():
        run.py("gta/build_vfx_ytd.py", work / "vfxbuild", *jsons, what="Force effect textures")
        run.cw("xml2bin", work / "vfxbuild" / "vadertfu_vfx.ytd.xml", work / "bin", what="pack vadertfu_vfx.ytd")

    def tables():
        run.py("gta/vfx_table.py", work / "gen" / "vfx_data.h", *jsons, what="VFX table")
        run.py("tfu/bone_track.py", gto, VP / "bone_map.json", X / CHOKE_CLIP, "collision[2]", "lHand[0]", "hips[0]",
               "--json", work / "choke" / "choke.json", what="choke anchor track")
        run.py("gta/choke_table.py", work / "choke" / "choke.json", work / "gen" / "choke_table.h", what="choke table")
        run.py("gta/tfudata_bin.py", work / "gen" / "vfx_data.h", work / "gen" / "choke_table.h",
               out / "VaderTFU" / "data", what="pack VaderTFU/data")

    def audio_raw(pair):
        lst, dst = pair
        run.py("tfu/tfu_audio.py", "batch", DATA / "audio" / lst, work / dst, "--install", tfu, what=f"sounds {lst}")

    # independent groups in parallel (each converter is its own process)
    step("Building Vader: model, animations, saber, HUD, effects and sounds")
    lists()
    jobs = {}
    with ThreadPoolExecutor(max(2, min(8, (os.cpu_count() or 4) - 1))) as ex:
        jobs["ped"] = ex.submit(ped)
        jobs["audio1"] = ex.submit(audio_raw, ("vader_cues.txt", "audio/wav"))
        jobs["audio2"] = ex.submit(audio_raw, ("p5_cues.txt", "audio/p5/wav"))
        jobs["saber"] = ex.submit(saber)
        jobs["hud"] = ex.submit(hud)
        jobs["target"] = ex.submit(target)
        jobs["victim"] = ex.submit(victim)
        jobs["vfx"] = ex.submit(vfx_dumps)
        jobs["ped"].result(); step("Model done")              # anims need the draped skeleton build_ped writes
        anim_jobs = [(name, [ex.submit(anim_part, j) for j in anim_parts(lst, name)]) for lst, name in ANIM_DICTS]
        jobs["vfx"].result(); step("Effect dumps done")
        jobs["vfxtex"] = ex.submit(vfx_tex)
        jobs["tables"] = ex.submit(tables)
        for name, parts in anim_jobs:
            anim_join(name, [f.result() for f in parts])
        step("Animations done")
        for k in ("saber", "hud", "target", "victim", "vfxtex", "tables", "audio1", "audio2"):
            jobs[k].result()
            step(f"{k} done") if k in ("saber", "hud", "victim", "tables") else None
    step("Building the sound pack")
    run.py("gta/build_audio.py", f"{work / 'audio' / 'wav'};{work / 'audio' / 'p5' / 'wav'}", out / "VaderTFU" / "audio",
           what="sound pack")
    step("Packing the vadertfu DLC")
    dlc = out / Path(DLC_REL)
    dlc.parent.mkdir(parents=True, exist_ok=True)
    if dlc.exists():
        dlc.unlink()
    run.py("gta/build_dlc.py", work / "bin", work / "dlcstage", dlc, CWTOOL, key, what="dlc.rpf")


def main():
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    env = lambda name: Path(os.environ[name]).resolve()   # converters run in the work folder: every path must be absolute
    step = os.environ["PORT_STEP"]
    if not env("PORT_CODEWALKER").is_file():
        raise Fault("CodeWalker.Core.dll is missing.")
    work = Path(tempfile.mkdtemp(prefix="vadertfu_"))
    try:
        if step == "open":
            Runner(work).cw("open", env("PORT_GTA"), env("PORT_FILE"), what="opening the copy of update.rpf")
            return
        gta, tfu, out = env("PORT_GTA"), env("PORT_GAME"), env("PORT_OUT")
        for f in [TFU_PACKS[k] for k in TFU_PACKS] + [TFU_PICKS[0][1]]:
            if not (tfu / "LevelPacks" / f).is_file():
                raise Fault(f"LevelPacks\\{f} is missing in your Force Unleashed folder. Let Steam check the game's files.")
        if not (gta / "x64v.rpf").is_file():
            raise Fault("x64v.rpf is missing in your GTA V folder. Let the launcher check the game's files.")
        if (tfu / "SWTFU.exe").stat().st_size != TESTED_TFU["SWTFU.exe"]:
            log("Note: this is not the Steam version of The Force Unleashed this was tested with. It may still work.")
        if shutil.disk_usage(work).free < 3 << 30:
            raise Fault("About 3 GB of free space are needed on the drive of the temp folder.")
        build(gta, tfu, work, out)
        log("Vader is ready.")
    finally:
        shutil.rmtree(work, ignore_errors=True)


if __name__ == "__main__":
    try:
        main()
    except Fault as x:
        log(str(x))
        sys.exit(1)
