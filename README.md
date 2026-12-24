# Port Manager

A small Windows program for our GTA V story mode ports. It shows every port, says what is still missing, and installs, switches and
uninstalls them. Several ports can be installed. Only one is in the game at a time.

**Story mode only. Never go into GTA Online while a port is active. Press "Switch off" first.**

It holds no files of any game. Each port builds its files on your PC from your own copy of the other game.

## Use

1. Unzip the folder anywhere, but not into the GTA folder. Start `PortManager.exe`. Windows 10 and 11 have everything it needs.
2. Get what is marked with ✗. The links open the makers' own pages.
3. Download a port from its Nexus page. The program sees the zip in your Downloads folder. You can also drop the zip on the window.
4. **Install** prepares the port. This can take long. The game itself is not touched yet, and **Stop** is safe.
5. **Play this one** puts the port into the game and takes the other one out. Your settings stay with each port.

| Button | What it does |
|---|---|
| Switch off | takes the port out of the game, it stays installed |
| Uninstall | removes it. The GTA folder is then as it was before. Your settings are kept in case you install it again |

If Windows does not let it write to the GTA folder: right-click `PortManager.exe`, "Run as administrator". Windows then blocks dropping a zip
on the window; the Downloads folder still works.

A port that was installed in another way (by hand, or by its old installer) must be removed that way first. The program says so and touches nothing.

## What it does to the GTA folder

- It never changes the game's own archives. Ports go into OpenIV's `mods` folder and next to `GTA5.exe`.
- It touches only files on a port's own list, and does nothing while GTA V or its launcher runs.
- Everything it keeps is in `_port_manager` in the GTA folder: parked ports, a record of every file, backups. It goes away with the last port.
- Files that were in a port's way are kept and come back.
- After a crash or a power cut it puts everything back at the next start. No port is active then.
- Folders you chose, kept settings and the log are in `%LOCALAPPDATA%\Port Manager`.

### The file all ports share

Every port needs a line in `dlclist.xml` and higher limits in `gameconfig.xml`, both inside `mods\update\update.rpf`. Only the active port's line and
limits are in there. Switching takes the old ones out first.

- Before the first change the whole archive is copied to `_port_manager\backup` (about 2 GB).
- New text is written behind the end of the archive. Taking it out again cuts the end off, so the archive is byte for byte as before.
- If another mod changed the archive meanwhile, its changes stay. Only the port's own line and numbers are taken out.
- Without a `mods\update\update.rpf`, or with an encrypted one, the port's converter prepares a copy.

## Updates

At the start and every hour while it is open, the program reads one small text file on the internet. It then shows its own version, the newest one and
what is new, and says at a port when a newer version of it is out. The button opens the Nexus page.

It downloads and replaces nothing by itself, and sends nothing about the player. (Like every website, the place that holds the file sees that
somebody asked.) Without a connection it only says so in the bottom line.

The online file is simply the newest `ports.json`, on GitHub. Its address is `updates` in the `ports.json` that players get.

### Publish an update, in this order

1. New version of the program: raise `Version` in `src\About.cs` and `manager` > `version` in `ports.json` (a test compares them), and write what is new in
   `news`, one short line each.
   Only a port is new: raise that port's `version` in `ports.json`. The program itself needs no new version.
2. Run `test\run.cmd` and `build.cmd`.
3. Upload to Nexus, and wait until the file can really be downloaded.
4. Only then replace the online file. This is the moment players get the message.

### The online home: GitHub

It is the repository `gta-port-manager` of the account `GameMashUpMods`, branch `main`:
<https://github.com/GameMashUpMods/gta-port-manager>. It holds everything here except `bin`, which is made from the rest. Never put files of a game
there, and no port's zip.

"Replace the online file" means: open `ports.json` there, press the pencil, change it, "Commit changes". Players see it after a few minutes.
`bin\Tests.exe ask <address>` says whether the online file works. Never rename the account, the repository or the branch: programs that are already
out look at the old address.

### Try the message

`test\demo.cmd` uses the pretend online file `bin\demo\online.json`. While the window is open, change `0.1` in it to `0.2`, save, and press "Check now".

## Add a port

1. Add one entry to `ports.json` and one picture (480 x 270) to `pictures`.
2. Make its zip as [PACKAGE.md](PACKAGE.md) says.
3. Publish a new version of the manager: players get a new port only with a new manager, never from the online file.

| Field | Meaning |
|---|---|
| `id` | short name, small letters and digits. The same as in the zip |
| `name`, `text`, `picture` | for the window |
| `version` | the newest version on Nexus. In the online file it makes players of an older one get the message |
| `nexus` | the page, `https://www.nexusmods.com/...`. Leave `""` until it exists: the window then says "Not published yet" |
| `game` | the other game's name, and one file that proves it is that game, seen from its folder |
| `files` | everything the port puts into the GTA folder. `*` is for part of a file name, `Folder/` means all in it |
| `settings` | the player's settings files. They survive switching, updating and uninstalling |
| `written` | logs and the like the port writes while playing |
| `pack` | the name of its folder in `dlcpacks`, `""` if it has none |
| `limits` | the least it needs in `gameconfig.xml`. Higher numbers stay |

## Build and test

```
build.cmd        makes bin\PortManager.exe with the C# compiler that is part of Windows
test\run.cmd     all tests, on a made-up GTA folder
test\demo.cmd    opens the window on a pretend GTA folder, to click around safely
```

The tests also end the program at every single point of installing, playing, switching off and uninstalling, and check that all comes back.

For Nexus: `PortManager.exe`, `ports.json` and `pictures` from `bin`, plus `README.md`, `PACKAGE.md`, `build.cmd`, `src` and `test`. No packed
.exe, nothing hidden: anyone can build the same program from the source.

## Not checked

- A real GTA V. All tests ran on pretend folders. A changed test archive was read correctly by `cwtool`, the tool both ports use.
- A real port package. The Batman and Vader packages do not have this layout yet.
- The update check against a real address on the internet. It was tested with a small web server on the same PC.
- Steam and Rockstar copies of GTA V, and another PC.
