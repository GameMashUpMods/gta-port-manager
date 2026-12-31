"""Makes the files of the Batman port from the player's own copy of Batman: Arkham Knight.

Started by the Port Manager (convert.cmd), which says everything through environment variables:
    PORT_STEP=build   PORT_GAME = Arkham Knight, PORT_GTA = GTA V (both are only read), PORT_OUT = where the finished files go
    PORT_STEP=open    PORT_FILE = a copy of GTA's update.rpf, to be opened for the mods folder
    PORT_CODEWALKER   CodeWalker.Core.dll, which the player got themselves
It never goes online and writes nothing to either game's folder.

The work is done by the scripts in tools, in a temporary folder that is removed afterwards. plan() below says which script needs which.
lists holds names of clips and numbers only: which clip of the game is used for what, and from when to when.
"""
import ctypes
import json
import os
import shutil
import subprocess
import sys
import tempfile
import threading
import time
from concurrent.futures import FIRST_COMPLETED, ThreadPoolExecutor, wait
from pathlib import Path

HERE = Path(__file__).resolve().parent
CWTOOL, TEXCONV, UMODEL, SNDFILE = HERE / "cwtool/cwtool.exe", HERE / "texconv/texconv.exe", HERE / "umodel/umodel_64.exe", HERE / "sndfile/sndfile.dll"
SPACE = 45   # GB on the drive of the temp folder
R = ".research/"
PED, BIN, YCD, JOBS, CH, EX = R + "ped/", R + "ped/bin/", R + "anim/ycd/", R + "anim/jobs/", R + "re/characters/", R + "export/"
MESH, GLTF = EX + "mesh/Playable_Batman_Std_SF", EX + "gltf/Playable_Batman_Std_SF"
HEAD = MESH + "/SkeletalMesh3/Batman_BM3_V2_Skin_Head.psk"
BODY = HEAD + "," + MESH + "/SkeletalMesh3/Batman_BM3_V2_Skin.pskx"
THUG = R + "anim/umodel/thug/*/SkeletalMesh3/Thug_Png_W_Fat_03.psk"
STOCK, KEY, HERO = R + "gta/a_m_y_business_01.yft.xml", R + "gta/aes.b64", PED + "xml/akmash_hero.yft.xml"
HEROES = "redhood nightwing robin catwoman harley batgirl azrael".split()
PAIRED = HEROES[:-1]   # Azrael fights with Batman's clips
FACES, HOLDS, CAPES = "robin nightwing catwoman harley batgirl".split(), "redhood nightwing robin harley".split(), "robin batgirl azrael".split()
VOICE = dict(robin="Playable_Robin0_SF BmGame:Robin", catwoman="Playable_Catwoman0_SF BmGame:Catwoman GSCatwomanDLC_02 GSCatwomanDLC_01", harley="Playable_DLCHarleyQuinn_SF",
             batgirl="Playable_DLCBatgirl_SF", redhood="Playable_DLCRedHood_SF", nightwing="Playable_Nightwing0_SF BmGame:Nightwing", azrael="Startup:Azrael+EMOTE_Azreal")
PACKAGES = [f"Playable_{p}_SF" for p in "DLCRedHood Nightwing0 Robin0 Catwoman0 DLCHarleyQuinn DLCBatgirl Azrael".split()]
INGAME = "enemy combat_enemy predator_enemy dazed_enemy frozen_enemy".split()
THUGS = [f"akmash_thug_0{i}" for i in range(1, 7)]
DATA = ["AKMash" + n + ".bin" for n in "Audio Bus Cams Cape Combat Engine Fear Flash Flip Gotham Hud Music Text Xray".split()] + [f"AKMash_{h}.bin" for h in HEROES] + \
       [f"AKMash{k}_{h}.bin" for k, hs in (("Audio", HEROES), ("Cape", CAPES), ("Face", FACES), ("Holds", HOLDS)) for h in hs]
DLC_REL = "mods/update/x64/dlcpacks/akmash/dlc.rpf"


class Fault(Exception):
    """Its text is the last line the player sees: a plain sentence."""


said = threading.Lock()


def log(msg):
    with said:
        print(msg.replace(os.environ.get("USERPROFILE") or "\0", "%USERPROFILE%"), flush=True)   # no account names in a shared log


def peak(p):
    """the most memory a finished program had, in MB"""
    b = (ctypes.c_size_t * 9)()
    return b[1] >> 20 if ctypes.windll.psapi.GetProcessMemoryInfo(ctypes.c_void_p(int(p._handle)), b, 72) else 0


class Runner:
    def __init__(self, work: Path, places):
        self.work, self.abort = work, False
        self.env = {k: v for k, v in os.environ.items() if not k.upper().startswith("PYTHON")}
        self.env.update({k: str(v) for k, v in places.items()}, PYTHONUTF8="1", PYTHONNOUSERSITE="1", PYTHONDONTWRITEBYTECODE="1", OPENBLAS_NUM_THREADS="2", OMP_NUM_THREADS="2")

    def run(self, cmd, cwd=None, to=None, env=None):
        what = " ".join(str(c).replace(str(self.work), "").replace("\\", "/") for c in cmd[1:3])[:110]
        for attempt in (1, 2):   # one retry: a step can be interrupted, for example by a virus scan
            if self.abort:
                raise Fault("Stopped, because another step failed.")
            t0 = time.time()
            with tempfile.TemporaryFile(dir=self.work) as err, open(self.work / to, "wb") if to else tempfile.TemporaryFile(dir=self.work) as out:
                # CREATE_NO_WINDOW | CREATE_NEW_PROCESS_GROUP | BELOW_NORMAL_PRIORITY_CLASS
                p = subprocess.Popen([str(c) for c in cmd], stdin=subprocess.DEVNULL, stdout=out, stderr=err, env=dict(self.env, **(env or {})), cwd=cwd or self.work, creationflags=0x08000000 | 0x200 | 0x4000)
                p.wait()
                if p.returncode == 0:
                    log(f"  {what} ({time.time() - t0:.0f} s, {peak(p)} MB)")
                    return
                text = b""
                for f in (err,) if to else (out, err):
                    f.seek(0)
                    text += f.read()
            log(f"FAILED (attempt {attempt}): {what}\n" + "\n".join(text.decode("utf-8", "replace").strip().splitlines()[-25:]))
        self.abort = True
        raise Fault(f'The step "{what}" failed.')

    def py(self, line, *more, **o):
        """'gta/x.py a b' runs tools/gta/x.py with a, b and more"""
        script, *a = line.split()
        self.run([sys.executable, (self.work / "tools" / script), *a, *more], **o)

    def cw(self, *a, **o):
        self.run([CWTOOL, *a], **o)

    def files(self, *patterns):
        got = [f for p in patterns for f in sorted(self.work.glob(p))]
        if not got:
            raise Fault(f"Nothing was made for {patterns[0]}.")
        return got

    def xml2bin(self, out, *patterns):
        (self.work / out).mkdir(parents=True, exist_ok=True)
        for f in self.files(*patterns):
            self.cw("xml2bin", f, out)

    def copy(self, out, *patterns, less=""):
        (self.work / out).mkdir(parents=True, exist_ok=True)
        for f in self.files(*patterns):
            shutil.copy2(f, self.work / out / (f.name.replace(less, "") if less else f.name))


def wardrobe():
    """keys of the outfits and of the other Batmobiles that this copy of the game has"""
    sys.path.insert(0, str(HERE / "tools/characters"))
    import outfits
    return {o[0]: o[1] for o in outfits.owned(outfits.OUTFITS)}, [c[0] for c in outfits.owned(outfits.CARS)], list(outfits.OWN)


def plan(r: Runner):
    """name: (names that must be finished before, memory in GB, the work)"""
    W = r.work
    T = {}

    def add(name, after, gb, *jobs):
        T[name] = (after.split(), gb, jobs)

    def py(line, more=(), **o):
        return lambda: r.py(line, *more, **o)

    def lists():
        """the finished lists, with the full path where a script starts from another folder"""
        for f in (HERE / "lists/jobs").glob("*.json"):
            (W / JOBS / f.name).write_text(f.read_text(encoding="utf-8").replace('"@/', json.dumps(W.as_posix() + "/")[:-1]), encoding="utf-8")
        shutil.copy2(HERE / "lists/cuts.json", W / R / "anim/cuts.json")

    def ycd(d):
        """clips -> game file"""
        def do():
            enemy = "enemy" in d
            who, ped = (r.files(THUG)[0], STOCK) if enemy else (BODY, HERO)
            r.py("gta/build_anim.py build", who, ped, f"{YCD}{d}.ycd.xml", f"{JOBS}{d}.json", to=f"{YCD}{d}.build.txt")
            r.cw("xml2bin", f"{YCD}{d}.ycd.xml", YCD)
        return do

    def cams():
        A, C = R + "anim/umodel/", PED + "AKMashCams"
        r.py("gta/build_cams.py", HEAD, C + ".bin", A + "cams/BmGame/AnimSet/BM_Combat_Cameras.psa=BM_Combat_Cameras=Anim_Batman_TG_Com", A + "cams/BmGame/AnimSet/PredAttack_Camera.psa=PredAttack_Camera=Anim_Batman_Thug_Pred",
             "--", JOBS + "akmash@combat.json", JOBS + "combat_extra.json", JOBS + "predator_extra.json")
        r.py("gta/build_cams.py", HEAD, C + "_fatal.bin", A + "Playable_JokerFPS_SF/AnimSet/BM_JK_Cameras.psa=BM_JK_Cameras=Playable_JokerFPS_SF", "--", JOBS + "jokerized_fatal.json")
        a, b = ((W / (C + x)).read_bytes() for x in (".bin", "_fatal.bin"))   # the finale's fatal takedowns, added behind the others
        n = sum(int.from_bytes(x[4:8], "little") for x in (a, b))
        (W / (C + ".bin")).write_bytes(a[:4] + n.to_bytes(4, "little") + a[8:] + b[8:])

    def thug(n):
        def do():
            D = f"{PED}thugs/{n}"
            r.py("gta/build_thugs.py", EX + "thugs", EX + "thugs_gltf", STOCK, PED + "thugs", TEXCONV, n)
            r.xml2bin(BIN, *(f"{D}/{n}.{e}.xml" for e in ("yft", "ydd", "ytd", "ymt")))
            (W / D / "back").mkdir(exist_ok=True)
            r.cw("bin2xml", f"{BIN}{n}.ydd", D + "/back")
            r.py("gta/build_thugs.py check", D, f"{D}/back/{n}.ydd.xml")
        return do

    def body(k):
        def do():
            D = f"{PED}chars/akmash_{k}"
            if k == "robin":   # the light under his hair is measured on his own mesh: made once without it
                from PIL import Image
                (W / D).mkdir(parents=True, exist_ok=True)
                Image.new("L", (256, 256), 255).save(W / PED / "chars/scalp_robin.png")
                r.py("gta/build_chars.py ped robin")
                r.py("gta/scalp_shade.py robin", EX + "chars_full/Playable_Robin_Std_SF/Texture2D/Robin_BM3_hair_R.png", 2)
            r.py(f"gta/build_chars.py ped {k}")
            r.xml2bin(BIN, *(f"{D}/akmash_{k}.{e}.xml" for e in ("yft", "ydd", "ytd", "ymt")))
            (W / D / "back").mkdir(exist_ok=True)
            r.cw("bin2xml", f"{BIN}akmash_{k}.ydd", D + "/back")
            r.py(f"gta/build_chars.py check {k}")
        return do

    def clips(k):
        def do():
            home, women = f"{CH}{k}", dict(batgirl="DLCBatgirl_Std_SF/SkeletalMesh3/DLC45_Batgirl_Head", catwoman="Catwoman_Std_SF/SkeletalMesh3/Catwoman_BM3_Head_Skin", harley="DLCHarleyQuinn_Std_SF/SkeletalMesh3/DLC0_HarleyQuinn_Head")
            full = lambda s: ",".join((W / x).as_posix() for x in s.split(","))   # the script starts from the hero's own folder
            who, ped = (f"{EX}chars_full/Playable_{women[k]}.psk", f"{PED}chars/akmash_{k}/akmash_{k}.yft.xml") if k in women else (BODY, HERO)
            r.py("anim/char_moves.py" if k == "batgirl" else "gta/build_moves.py", full(who), full(ped), full(f"{PED}AKMash_{k}.bin"), full(f"{JOBS}char_{k}.json"), cwd=W / home, env=dict(PYTHONPATH=str(W / "tools/gta")))
            if k == "catwoman":
                r.py("anim/whip.py", *[f"{PED}AKMash_{k}.bin"] * 2, "mod/src/whip_gen.h")   # build_moves.py leaves her whip at rest
        return do

    def sound(k):
        def do():
            r.py(f"characters/voice.py {k} {VOICE[k]}")
            r.py(f"characters/char_audio.py {k}")
            r.py("gta/build_sound.py", W / f"{PED}AKMashAudio_{k}.bin", "own.json", "akmash@combat_enemy.json", cwd=W / f"{CH}{k}/snd", env=dict(PYTHONPATH=str(W / "tools/gta")))
            if k in FACES:
                r.py(f"characters/char_face.py {k}")
        return do

    # ---- out of the two games
    add("export", "", 2, py("ak/export.py"))
    add("key", "", 1, py("gta/stock.py key"))
    add("stock", "key", 1, py("gta/stock_fast.py"))
    add("cache", "", 5, py("ak/cache.py"))
    # ---- marks, settings and effects of the clips
    add("marks", "cache", 5, py("anim/notifies.py build"), py("anim/notifies.py build Startup"), py("anim/meta.py"), lists, py("anim/enemy_notifies.py"), py("anim/joker_notifies.py"))
    add("notes", "cache", 5, py("characters/notes.py " + " ".join(PACKAGES)))
    add("chatter", "cache", 5, py("ak/chatter.py"))
    add("capes", "export cache", 5, py("ak/objects.py Startup ^RCape|^CapeSkeletalMesh1$|^RAnimNode_Cape", to=R + "re/cape_objects.json"), py("characters/capes.py"), py(f"gta/cape_moves.py {R}re/cape_moves.json"))
    add("roots", "export cache", 5, py("anim/root_motion.py build"))   # the way of the actor, stored beside the bones
    add("effects", "export cache", 5, py("ak/build_shake.py"), py("ak/build_fx.py"), py("ak/damage_mask.py"), py("ak/detective_tex.py"), py("ak/call_marker.py"),
        py("batmobile/notif.py Playable_Batmobile_SF Batmobile_V2_Pose_States", to=R + "re/bm_tools/notif_car.txt"))
    add("data", "export marks notes capes roots", 5, py("anim/catalogue.py"), py("anim/cape_export.py"), py("anim/joker_jobs.py"), py("anim/jokerboss_notifies.py"), py("anim/jokerboss_jobs.py"), py("anim/lay_down.py"), lists)
    add("hero_data", "data", 5, py("anim/hero_data.py"), py("anim/char_azrael.py"), lists)
    # ---- Batman
    add("batman", "export stock", 2, lambda: r.py("gta/build_ped.py", MESH, GLTF, STOCK, PED + "xml", TEXCONV), lambda: r.py("gta/build_joker.py", MESH, EX + "joker", PED + "xml", PED + "joker", TEXCONV),
        lambda: r.xml2bin(BIN, PED + "xml/akmash_hero.y[fd][td].xml", PED + "joker/akmash_hero.y[tm][dt].xml"))
    add("moves", "batman hero_data", 4, lambda: r.py("gta/build_moves.py", BODY, HERO, PED + "AKMashCombat.bin", *(f"{JOBS}{n}.json" for n in "akmash@glide akmash@grapnel akmash@move extra climb_extra akmash@combat combat_extra combat_joker gadget_extra predator_extra batmobile_extra grapnel_body".split())))
    add("cape", "batman hero_data", 4, lambda: r.py("gta/build_cape.py", MESH, HERO, R + "anim/cape_anims.npz", R + "re/cape_objects.json", PED + "AKMashCape.bin"), cams)
    add("carrier", "batman", 1, lambda: r.py("gta/build_carrier.py", HERO, YCD + "akmash@carrier.ycd.xml"), lambda: r.xml2bin(YCD, YCD + "akmash@carrier.ycd.xml"))
    for c in INGAME:
        add("ycd " + c, "batman hero_data stock", 2, ycd("akmash@" + c))
    add("sounds", "hero_data stock effects", 6, lambda: r.py("anim/clip_marks.py", HERE / "lists/clips.json"), py("ak/build_audio.py"), lambda: r.py("gta/build_sound.py", PED + "AKMashAudio.bin", *(f"{JOBS}{n}.json" for n in ("akmash@glide akmash@grapnel akmash@move extra ground_extra akmash@combat combat_extra combat_joker climb_extra "
        "gadget_extra predator_extra akmash@combat_enemy akmash@enemy akmash@predator_enemy akmash@dazed_enemy akmash@frozen_enemy").split())))
    add("engine", "cache", 5, py("ak/rev_engine.py"))
    add("hud", "export effects batman stock", 4, py("ak/ui_font.py"), py("ak/build_hud.py"), py("ak/build_car_hud.py"), py(f"gta/build_hero_hud.py {PED}AKMashHud.bin grapple={R}ui/HudModuleTargets_1454 fight boost panels car"), py(f"gta/build_flash.py {PED}AKMashFlash.bin"))
    add("xray", "export effects batman stock", 3, py("gta/build_xray.py build"))
    add("gotham", "export cache", 5, py("ak/build_gotham.py"))
    add("fear", "hero_data stock batman", 5, py("gta/build_fear.py"), py("ak/build_fear_voice.py"))
    add("music", "chatter", 5, py("ak/build_music.py 86400"))
    add("props", "batman hero_data effects", 2, lambda: r.py("gta/build_props.py", R + "props", HERO, BODY, R + "props/xml", TEXCONV, "mod/src/props_gen.h"), lambda: r.xml2bin(R + "props/bin", R + "props/xml/akmash_*.xml"),
        lambda: r.py("gta/build_fx_props.py", TEXCONV, CWTOOL), py(f"gta/build_flip.py {PED}AKMashFlip.bin"))
    add("car", "export effects", 3, lambda: r.py("gta/build_car.py", R + "batmobile", R + "batmobile/xml", TEXCONV, R + "re/bm_tools/notif_car.txt", R + "batmobile/parts/AKMashCar.bin"),
        lambda: r.xml2bin(R + "batmobile/bin", R + "batmobile/xml/*.ydr.xml", R + "batmobile/xml/akmash_bm.yt*.xml"))
    for n in THUGS:
        add(n, "export stock", 2, thug(n))
    # ---- the other heroes
    for k in HEROES:
        add("body " + k, "batman hero_data", 3, body(k))
        add("moves " + k, f"batman hero_data body_{k}", 4, clips(k))
        add("sound " + k, "sounds hero_data", 5, sound(k))
    for k in PAIRED:
        add("ycd " + k, "batman hero_data stock", 2, ycd(f"akmash@{k}_enemy"))
    done = lambda what, who: " ".join(f"{what}_{k}" for k in who)
    add("weapons", "batman hero_data", 3, py("gta/build_chars.py weapons"), lambda: r.xml2bin(BIN, PED + "chars/akmash_*.ydr.xml", PED + "chars/akmash_chars.yt*.xml"), lambda: r.py("gta/build_kit_props.py", TEXCONV, CWTOOL))
    add("details", f"weapons {done('body', HEROES)} {done('moves', HEROES)} {done('sound', FACES)}", 4, py("gta/build_chars.py ped " + ",".join(k + "_face" for k in FACES)),
        lambda: r.xml2bin(PED + "bin_face", *(f"{PED}chars/akmash_{k}_face/akmash_{k}_face.y[fd][td].xml" for k in FACES)), lambda: r.copy(BIN, PED + "bin_face/akmash_*_face.y[fd][td]", less="_face"),
        py("gta/build_chars.py holds " + ",".join(HOLDS)), py("gta/build_chars.py worn"), py("gta/build_chars.py staff"), *(py(f"gta/build_holds.py {k} {PED}AKMashHolds_{k}.bin") for k in HOLDS), py("gta/build_chars.py cape " + ",".join(CAPES)))
    add("bus", f"fear {done('sound', HEROES)}", 4, py("characters/char_barks.py"), py("ak/build_bus.py"))
    add("text", f"fear chatter {done('sound', HEROES)}", 5, py("ak/build_text.py"))

    # ---- outfits, the other Batmobiles and the menu's pictures
    outfits, cars, own = wardrobe()
    for k, hero in outfits.items():
        add("outfit " + k, "batman hero_data" if hero == "batman" else "details", 3, body(k))
    add("outfit_capes", "cape details", 3, py("gta/build_outfits.py capes"))
    for k in cars:
        X = f"{R}batmobile/skins/{k}/xml/"
        add("skin " + k, "car cache", 4, py(f"gta/build_carskins.py {k}", more=[TEXCONV]), lambda X=X: r.xml2bin(BIN, X + "*.ydr.xml", X + "*.yt*.xml"))
    seen, S = ["car_bm", *("car_" + k for k in cars), *own, *outfits], 6
    for i in range(S):
        add(f"pictures {i + 1}", f"details carrier car {done('outfit', outfits)} {done('skin', cars)}", 2, py(f"gta/portrait.py {PED}looks " + " ".join(seen[i::S])))
    add("looks", "outfit_capes " + " ".join(f"pictures_{i + 1}" for i in range(S)), 1, py("gta/pack_looks.py"))

    def pack():
        r.copy(BIN, *(f"{YCD}akmash@{c}.ycd" for c in ["carrier", "fear_enemy", *INGAME, *(k + "_enemy" for k in PAIRED)]), R + "props/bin/*", R + "props/fx/bin/*", R + "batmobile/bin/*.y*", PED + "kit/bin/*")
        r.py("gta/build_dlc.py", PED + "bin", PED + "stage", PED + "dlc.rpf", CWTOOL, KEY)
    add("pack", f"looks carrier fear props car gotham details {' '.join(THUGS)} {done('ycd', [*INGAME, *PAIRED])}", 2, pack)
    return {n.replace(" ", "_"): t for n, t in T.items()}


def build(r: Runner, out: Path, done=()):
    T = plan(r)
    assert all(d in T for t in T.values() for d in t[0]), [d for t in T.values() for d in t[0] if d not in T]
    mem = (ctypes.c_ulonglong * 8)()
    mem[0] = 64
    ctypes.windll.kernel32.GlobalMemoryStatusEx(mem)   # dwLength and dwMemoryLoad share the first number; the second is all memory
    room, seats = max(6, (mem[1] >> 30) * 0.7), max(2, min(8, (os.cpu_count() or 4) // 2))
    done, going, used, t0 = set(done), {}, 0, time.time()

    def work(jobs):
        for j in jobs:
            j()
    with ThreadPoolExecutor(seats) as ex:
        while len(done) < len(T):
            for n, (after, gb, jobs) in T.items():
                if n not in done and n not in going.values() and len(going) < seats and used + gb <= room and done.issuperset(after):
                    going[ex.submit(work, jobs)] = n
                    used += gb
            for f in wait(going, return_when=FIRST_COMPLETED).done:
                n = going.pop(f)
                used -= T[n][1]
                f.result()
                done.add(n)
                log(f"[{len(done)}/{len(T)}] {n.replace('_', ' ')} done, {(time.time() - t0) / 60:.0f} min")
    for n in DATA:
        src = r.work / PED / n
        src = src if src.exists() else src.with_name(n.replace(".bin", ".new.bin"))
        if not src.exists():
            raise Fault(f"{n} was not made.")
        shutil.move(src, out / n)
    shutil.move(r.work / R / "batmobile/parts/AKMashCar.bin", out / "AKMashCar.bin")
    rows = [x.split("|") for x in (r.work / PED / "AKMashLooks.bin").read_text(encoding="ascii").splitlines()]
    for n in ["AKMashLooks.bin", *sorted({f"AKMashCape_{x[2]}.bin" for x in rows if x[0] != "car" and x[2] != "-"})]:
        shutil.move(r.work / PED / n, out / n)
    (out / DLC_REL).parent.mkdir(parents=True, exist_ok=True)
    shutil.move(r.work / PED / "dlc.rpf", out / DLC_REL)


def main():
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    env = lambda name: Path(os.environ[name]).resolve()
    if not env("PORT_CODEWALKER").is_file():
        raise Fault("CodeWalker.Core.dll is missing.")
    work = Path(tempfile.mkdtemp(prefix="ak_"))   # short: some names inside are long
    r = Runner(work, {})
    try:
        if os.environ["PORT_STEP"] == "open":
            r.cw("open", env("PORT_GTA"), env("PORT_FILE"))
            return
        gta, game, out = env("PORT_GTA"), env("PORT_GAME"), env("PORT_OUT")
        for f in ("BmGame/CookedPCConsole/Startup.upk", "BmGame/CookedPCConsole/BmGame.upk", "Binaries/Win64/BatmanAK.exe"):
            if not (game / f).is_file():
                raise Fault(f"{f} is missing in your Arkham Knight folder. Let the launcher check the game's files.")
        need(game)
        if not (gta / "x64v.rpf").is_file():
            raise Fault("x64v.rpf is missing in your GTA V folder. Let the launcher check the game's files.")
        if shutil.disk_usage(work).free < SPACE << 30:
            raise Fault(f"About {SPACE} GB of free space are needed on the drive of the temp folder while the files are made.")
        os.environ["AK_DIR"] = str(game)   # for wardrobe()
        shutil.copytree(HERE / "tools", work / "tools")
        for d in ("mod/src", PED + "bin", R + "anim/ycd/back", JOBS, CH, R + "re/bm_tools", R + "ui/hud", R + "fx", R + "gta", R + "props/xml", R + "batmobile/xml", R + "batmobile/parts", *(f"{CH}{k}/snd" for k in HEROES)):
            (work / d).mkdir(parents=True, exist_ok=True)
        r = Runner(work, dict(AK_DIR=game, GTAV_DIR=gta, UMODEL=UMODEL, CWTOOL=CWTOOL, TEXCONV=TEXCONV, SNDFILE=SNDFILE, GTA_KEY=work / KEY, STOCK_PED=work / STOCK))
        build(r, out)
        log("Batman is ready.")
    finally:
        if not os.environ.get("AK_KEEP"):   # for our own checks
            shutil.rmtree("\\\\?\\" + str(work), ignore_errors=True)


def need(game: Path):
    """the characters' packs that the port reads"""
    gone = [p for p in PACKAGES + [f"Playable_{x}_Std_SF" for x in ("Batman", "DLCRedHood", "Nightwing", "Robin", "Catwoman", "DLCHarleyQuinn", "DLCBatgirl", "Azrael")]
            if not next(game.glob(f"BmGame/CookedPCConsole/{p}.upk"), None) and not next(game.glob(f"DLC/*/**/{p}.upk"), None)]
    if gone:
        raise Fault("Your Arkham Knight lacks these characters, which the port needs: " + ", ".join(sorted({g.replace("Playable_", "").replace("_Std_SF", "").replace("_SF", "").replace("DLC", "").rstrip("0") for g in gone})) + ". They come with the season pass (Premium Edition).")


if __name__ == "__main__":
    try:
        main()
    except Fault as x:
        log(str(x))
        sys.exit(1)
