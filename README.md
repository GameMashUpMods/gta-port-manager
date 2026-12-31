# Port Manager

A small Windows program for our GTA V story mode ports. It shows every port, says what is still missing, and installs and
uninstalls them. Several ports can be in the game together. **F10** in the game lists them all: choose one and switch it on. The one that was on goes off first.

**[Download](https://github.com/GameMashUpMods/gta-port-manager/releases)** the program and the ports. Ready: Batman: Arkham Knight Madness and Darth Vader (The Force Unleashed).

**Story mode only. Never go into GTA Online while a port is in the game. Press "Take out of the game" first.**

It holds no files of any game. Each port builds its files on your PC from your own copy of the other game.

![The Port Manager window: everything that is needed is there, Batman and Darth Vader can be installed](docs/window.png)

## What you need

GTA V **Legacy** on Windows 10 or 11 (GTA V Enhanced does not work), and your own copy of the other game: Batman: Arkham Knight, or Star Wars: The Force
Unleashed. Then three free programs by other people. **The easy way: press "Install requirements" in the program.** It fetches CodeWalker.Core, opens the
right pages and tells you what to click, and puts Script Hook V into your GTA V folder.

![Install requirements: the green bar says what to click](docs/requirements.png)

By hand, if you like that better. The links always lead to the newest version:

| | Download | What to do with it |
|---|---|---|
| 1 | **[Script Hook V](https://www.dev-c.com/gtav/scripthookv/)** (click "Download" on that page) | Copy `ScriptHookV.dll` and `dinput8.dll` from the zip's `bin` folder into your GTA V folder, next to `GTA5.exe`. The HOW_TO_INSTALL note in the zip says more |
| 2 | **[OpenIV](https://openiv.com/WebIV/guest.php?get=1)** | Install and open it, choose GTA V, then Tools > ASI Manager, and press Install at OpenIV.ASI. [Step by step](#openiv-step-by-step) |
| 3 | **[CodeWalker.Core](https://www.nuget.org/api/v2/package/CodeWalker.Core/1.0.3)** | The file is called `codewalker.core.1.0.3.nupkg`. Save it in the folder "GTA5 Port Mods" on your desktop (see below), then press **choose the file** in the program and pick it |

They belong to their makers and are not ours to pass on, so they are not in our zips. After a GTA update get the newest Script Hook V: the old one stops
working then. The program tells you when yours is old.

### OpenIV step by step

Downloading OpenIV is not enough: install it, then press one button inside it.

1. Open `ovisetup.exe` in your Downloads folder. If Windows warns you, go on only if the file came from openiv.com or from the link above: "More info", then "Run anyway".
2. Click through until it is installed, then open OpenIV.
3. Choose **Grand Theft Auto V** for **Windows**. If it asks where the game is, press **Browse...**, pick the folder with `GTA5.exe` in it, and press **Continue**.
   The Port Manager shows that folder at the top of its window.
4. In the menu at the top click **Tools**, then **ASI Manager**.
5. Next to **OpenIV.ASI** press **Install**. It then says INSTALLED. Leave the other things in that list alone and close OpenIV.
6. Back in the Port Manager, OpenIV.asi has a green ✓.

## Use

1. Download `PortManager_0.9.zip` and unzip it anywhere, but not into the GTA folder. Start `PortManager.exe`. Windows 10 and 11 have everything it needs.
2. Press **Install requirements** and follow the green bar until every line has a ✓:
   - Script Hook V: click "Download" on the page that opens. The program sees the zip in your Downloads folder and does the rest.
   - OpenIV: open the downloaded `ovisetup.exe`. The program then opens OpenIV; there choose Tools > ASI Manager and press Install at OpenIV.ASI. [Step by step](#openiv-step-by-step)
3. Press **Download the mod** next to the port. The program gets the right file, for example `AKMash_1.2.0.zip` (Batman), saves it in the folder "GTA5 Port Mods" on your desktop and picks it for you.
   You would rather do it by hand? Make a folder on your desktop called **GTA5 Port Mods**. Save the port's zip in it (do not unzip it), and `codewalker.core.1.0.3.nupkg` too. Then press
   **choose the file** next to each of them in the list and pick it there. A zip can also be dropped on the window. Leave the files there until the port is installed.
   ![The list names the file each mod needs, with a link to download it and one to choose it](docs/download.png)
4. **Install** prepares the port. This can take long. The game itself is not touched yet, and **Stop** is safe.
5. **Put in the game** puts the port into the game, beside the ones that are in already. Your settings stay with each port.
6. In GTA V's story mode press **F10** (controller: hold LB and RB). Choose a port to get to its own page, and switch it on there. **Backspace** goes back to the list.
   When you choose another one, the first goes off, you are your GTA character again for a moment, and then the new one comes on.

**Without the Port Manager** it works the same way: every port's zip has the menu in it (`menu\PortMenu.asi`), and the menu finds every port in your GTA V folder by itself. The `README.txt` in the zip has the steps for an install by hand. They need OpenIV and a few typed commands.

Ports from before this menu (Batman 1.0.2, Darth Vader 1.0.1 and older) still work, but only one at a time. The program shows when a newer version is out.

A short film and photos of every port show what you can do with it: slide them, or press the arrows. The film has no sound.

![Two of the three themes: Hearth and Moss](docs/themes.png)

| Button | What it does |
|---|---|
| The gear, top right | choose a theme: Harbour (blue), Hearth (brown) or Moss (green) |
| Take out of the game | takes this port out, it stays installed. The others stay in the game |
| Uninstall | removes it. The GTA folder is then as it was before. Your settings are kept in case you install it again |

If Windows does not let it write to the GTA folder: right-click `PortManager.exe`, "Run as administrator". Windows then blocks dropping a zip
on the window; "Choose the zip" still works.

A port that was installed in another way (by hand, or by its old installer) must be removed that way first. The program says so and touches nothing.

## What it does to the GTA folder

- It never changes the game's own archives. Ports go into OpenIV's `mods` folder and next to `GTA5.exe`.
- It touches only files on a port's own list, and does nothing while GTA V or its launcher runs.
- "Install requirements" puts `ScriptHookV.dll` and `dinput8.dll` there, after asking you. A `dinput8.dll` that is there stays, an old `ScriptHookV.dll` is kept as
  `ScriptHookV.dll.old`. They stay when you uninstall a port, because other mods use them too.
- Everything it keeps is in `_port_manager` in the GTA folder: parked ports, a record of every file, backups. It goes away with the last port.
- Files that were in a port's way are kept and come back.
- After a crash or a power cut it puts everything back at the next start. No port is in the game then.
- Folders and zips you chose, kept settings and the log are in `%LOCALAPPDATA%\Port Manager`.

### The menu all ports share

`PortMenu.asi` is the list that F10 opens. It is in the GTA folder as long as a port is. Its source is in `menu`.

### The file all ports share

Every port needs a line in `dlclist.xml` and higher limits in `gameconfig.xml`, both inside `mods\update\update.rpf`. Only the lines of
the ports in the game are in there, and the highest limits any of them needs.

- Before the first change the whole archive is copied to `_port_manager\backup` (about 2 GB).
- New text is written behind the end of the archive. Taking it out again cuts the end off, so the archive is byte for byte as before.
- If another mod changed the archive meanwhile, its changes stay. Only the ports' own lines and numbers are taken out.
- Without a `mods\update\update.rpf`, or with an encrypted one, the port's converter prepares a copy.

## Updates

At the start and every hour while it is open, the program reads one small text file on the internet. It then shows its own version, the newest one and
what is new, and says at a port when a newer version of it is out. Press **Update now** and the program gets its new version,
replaces itself and starts again. Installed ports and settings stay. A newer version of a mod has its own button next to it. The links to Script Hook V and OpenIV are in that
file too, so a moved page is put right for everybody. After that it reads the page of Script Hook V, to see which version is the newest.

It downloads and replaces nothing without a click, and sends nothing about you. "Update now" gets the zip of the new version from the Releases of this page, and takes it only if it
is exactly the file that was published. If a file cannot be replaced, the old version stays. "Download the mod" does the same with a port's zip. CodeWalker.Core comes from nuget.org, and is taken
only if it is exactly the tested one. (Like every website, GitHub and dev-c.com see that somebody asked.) Without a connection it only says so in the bottom line.

The file is [ports.json](ports.json) on this page.

## Build it yourself

The program is small and not packed. `build.cmd` makes the same `PortManager.exe` from this source with the C# compiler that is part of Windows; nothing
has to be installed. `test\run.cmd` runs the tests on a made-up GTA folder, `test\look.cmd` the test of the window. `test\demo.cmd` opens the window on a pretend GTA folder, to look
around without touching your game.

`menu\build.cmd` makes `PortMenu.asi`; that one needs the free Visual Studio 2022 Build Tools and the Script Hook V SDK. `menu\build.cmd test` runs its tests without the game.

[PACKAGE.md](PACKAGE.md) describes what is inside a port's zip.

## Note

Unofficial fan project, free, not connected with or endorsed by Rockstar Games, Take-Two, Warner Bros., DC, Lucasfilm or Disney.
