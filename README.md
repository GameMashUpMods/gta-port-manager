# Port Manager

A small Windows program for our GTA V story mode ports. It shows every port, says what is still missing, and installs, switches and
uninstalls them. Several ports can be installed. Only one is in the game at a time.

**[Download](https://github.com/GameMashUpMods/gta-port-manager/releases)** the program and the ports. Darth Vader (The Force Unleashed) is ready. Batman: Arkham Knight Madness follows.

**Story mode only. Never go into GTA Online while a port is active. Press "Switch off" first.**

It holds no files of any game. Each port builds its files on your PC from your own copy of the other game.

![The Port Manager window: Batman is active, Darth Vader is installed](docs/window.png)

## What you need

- GTA V **Legacy** on Windows 10 or 11. GTA V Enhanced does not work.
- [Script Hook V](http://www.dev-c.com/gtav/scripthookv/) with its `dinput8.dll`, and [OpenIV](https://openiv.com/) with OpenIV.asi. The program shows
  which of them is missing.
- [CodeWalker.Core 1.0.3](https://www.nuget.org/packages/CodeWalker.Core/1.0.3), a library by dexyfex that reads and writes GTA's files. Click "Download
  package" and leave the file in your Downloads folder. It is not ours to pass on, so it is not in the zips.
- For each port your own copy of the other game: Batman: Arkham Knight, or Star Wars: The Force Unleashed.

## Use

1. Download `PortManager_0.1.zip` and unzip it anywhere, but not into the GTA folder. Start `PortManager.exe`. Windows 10 and 11 have everything it needs.
2. Get what is marked with ✗. The links open the makers' own pages.
3. Download a port, for example `VaderTFU_1.0.1.zip`. Do not unzip it. The program sees the zip in your Downloads folder. You can also drop the zip on the window.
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
what is new, and says at a port when a newer version of it is out. The button opens the download page.

It downloads and replaces nothing by itself, and sends nothing about you. (Like every website, GitHub sees that somebody asked for the file.) Without a connection it only says so in the bottom line.

The file is [ports.json](ports.json) on this page.

## Build it yourself

The program is small and not packed. `build.cmd` makes the same `PortManager.exe` from this source with the C# compiler that is part of Windows; nothing
has to be installed. `test\run.cmd` runs the tests on a made-up GTA folder. `test\demo.cmd` opens the window on a pretend GTA folder, to look
around without touching your game.

[PACKAGE.md](PACKAGE.md) describes what is inside a port's zip.

## Note

Unofficial fan project, free, not connected with or endorsed by Rockstar Games, Take-Two, Warner Bros., DC, Lucasfilm or Disney.
