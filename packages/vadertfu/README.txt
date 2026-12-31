DARTH VADER - THE FORCE UNLEASHED for GTA V (Story Mode)                                   version 1.2.0
==========================================================================================================

Play as Darth Vader from Star Wars: The Force Unleashed in GTA V Story Mode: Force Grip, Force Push, Force
Repulse, Force Choke, saber combos, saber throw, Force Crush, The Force Unleashed's HUD and sounds.

THIS DOWNLOAD CONTAINS NO GAME FILES. Vader is built on your PC from YOUR OWN copy of Star Wars: The Force
Unleashed. You need legitimate copies of both games.


NEW IN 1.2.0
------------
- Anyone about to hit Vader is thrown back by a swing of the arm on that side: fists, knives, bats and cars, just
  before they connect, also while he holds something in the Force. He can no longer be knocked over.
- The attack in the air dives all the way to the ground, from any height.
- Long falls get faster and faster, and the shockwave of the landing grows with the speed.
- The cape no longer flies about in dashes, jumps and dash attacks, and no longer flashes up as a flat sheet.
- His walk is Vader's own in every step now: starts, stops, turns and slopes used to be GTA's.
Coming from an older version: the animations are new, so let the Port Manager install it again (a few minutes).


INSTALL
-------
This port is installed with the Port Manager: https://github.com/GameMashUpMods/gta-port-manager
1. Keep this zip as it is, in any folder you like. Do not unzip it.
2. Start the Port Manager. It shows what is still missing and where to get it.
3. Click "Choose the zip" and pick this file. Then click "Install". The conversion takes a few minutes.
4. Click "Put in the game", then start GTA V in Story Mode with BattlEye off (Rockstar's own
   option for story mode: -nobattleye).
5. Press F10 for the menu of all ports, choose Darth Vader and switch him on. The Controls page lists every move.

To take Vader out again: "Take out of the game" or "Uninstall" in the Port Manager.
Several ports can be in the game together, from Port Manager 0.9 on. F10 then lists them all: choose one, switch it on
in its own page, and the one that was on goes off first. Only one can be on at a time.
If you used the old installer (version 1.0.0): uninstall with it first.


WITHOUT THE PORT MANAGER (by hand, for people who know OpenIV)
------------------------------------------------------------
1. Unzip this zip. Open codewalker.core.1.0.3.nupkg like a zip and take lib\netstandard2.0\CodeWalker.Core.dll out.
2. Open a Command Prompt in the folder "converter" and type these lines, with your own folders. About 5 minutes:
     set PORT_STEP=build
     set PORT_GAME=C:\Program Files (x86)\Steam\steamapps\common\Star Wars The Force Unleashed
     set PORT_GTA=C:\Program Files\Epic Games\GTAV
     set PORT_CODEWALKER=C:\Mods\CodeWalker.Core.dll
     set PORT_OUT=C:\Mods\Vader files
     convert.cmd
3. Copy into your GTA V folder: everything in PORT_OUT, VaderTFU.asi from "gta" and PortMenu.asi from "menu".
4. In OpenIV copy update\update.rpf into the "mods" folder (if it is not there yet) and edit that copy, never GTA's own:
     common\data\dlclist.xml       add the line  <Item>dlcpacks:/vadertfu/</Item>
     common\data\gameconfig.xml    raise these, if they are lower:  MetaDataStore 3400 (3600 with Batman)
Several ports by hand work the same way. PortMenu.asi is the same file in each of them, so it is there once. F10 finds
every port in your GTA V folder by itself and lists it. Leave PortMenu.asi there as long as one port is in the game.
They need version 1.1.0 or newer. Do not mix both ways: take out by hand what you put in by hand before you use the
Port Manager.


REQUIREMENTS
------------
* Your own copy of Star Wars: The Force Unleashed - Ultimate Sith Edition (PC). Built and tested with the
  Steam version.
* GTA V Legacy. GTA V Enhanced is NOT supported.
* Script Hook V with its dinput8.dll: dev-c.com/gtav/scripthookv
* OpenIV with "OpenIV.asi" installed (Tools > ASI Manager): openiv.com
* CodeWalker.Core 1.0.3, a library by dexyfex: the Port Manager has the link to it on nuget.org.
* Windows 10/11 64-bit, about 3 GB of free temporary space.


CONTROLS (keyboard + mouse)
---------------------------
F10                 Menu (arrow keys or Num 8/2 up/down, Enter or Num 6 select, Backspace or Num 4 back)
LMB                 Saber attack (A, AA, AAA); LMB (LMB) then E = saber + push combos
Hold RMB            Force Grip: aim, then release to throw. While gripping: mouse = up/down/left/right,
                    W/S = in/out, A/D = left/right, LMB = grip + saber throw combo
RMB held + Q        Force Crush a gripped vehicle
E (hold)            Force Push (hold for Wave)
R + E               Force Repulse (hold E: charged)
Q                   Force Choke (works at range)
R + LMB             Saber throw (keep holding: charged impale)
R (hold)            Block (deflects blaster fire)
Space               Jump / Force jump (in the air)
Space, Space        Force jump near a wall (within 16 m): vault up onto its top, any height
                    Force jump off a roof: flip down onto the ground below
LMB in a jump       Saber plunge: Vader dives down and drives the saber into the ground (launches all
                    around him)
Left Shift          Dash (tap again to chain)
Left Shift in air   Air dash, twice per jump (Space / LMB out of it: Force jump / saber plunge)
LMB while dashing   Dash attack (a lunging slash; LMB again chains into the saber combo)
Left Ctrl           Lock-on toggle           C    Center camera


GOOD TO KNOW
------------
* Story Mode only. Never go into GTA Online with it: press "Take out of the game" in the Port Manager first.
* After a GTA update, Script Hook V stops working until its author updates it. Wait for that update.
* Your Force Unleashed folder is only read. GTA's own files are never changed.
* If Vader dies or gets busted, GTA's normal hospital / police station respawn plays (Story Mode needs
  Michael, Franklin or Trevor for that, so the mod hands your character back during the black screen),
  and Vader comes back by himself a few seconds after you respawn.
* Vader's menu > Invincible Vader: Vader takes no damage while he is on (off by default).
* Vader's menu > Vader taunts: Vader speaks lines from The Force Unleashed when he chokes, impales or cuts someone down and
  on his big Force powers, picked at random so they don't repeat (on by default).
* Vader's menu > Imperial March on switch-on: TFU's Imperial March plays once each time you switch Vader on (it doesn't
  loop; switching him off fades it out). On by default. Vader's menu > Loop the Imperial March: it plays over and over
  while Vader is on instead (off by default).
* An enemy impaled by the charged saber throw writhes on the ground for 5-10 seconds before going still.
* Jumping or walking off a high place: Vader falls with TFU's fall pose (steer with WASD, Space for a Force jump, LMB
  for the saber plunge) and takes no fall damage. From 6 m or more he lands hard and sends out a Force shockwave
  that knocks people over and shoves cars.
* Force Push and the held Wave go where Vader is facing; a locked target is only aimed at while it's in front of him.
* Settings live in GTA V\VaderTFU.ini: PushStrength (cars / objects hit by Force Push, default 4) and
  WaveStrength (extra for the held push, default 1.5), SoftLockRange (how far Vader picks targets, default 35 m),
  AirLockRange (helicopters and planes, default 100 m), GripVehicleSpeed (how fast a gripped vehicle moves, 1.5),
  ThrowStrength, reticle, voices, camera ...
* Known issues: the cape has no cloth physics.
* Bug reports: please attach GTA V\VaderTFU.log and %LOCALAPPDATA%\Port Manager\log.txt.


WHAT IS IN THIS ZIP
-------------------
* gta\VaderTFU.asi             the mod itself
* converter\convert.py, tools  the converters, as plain text you can read. They never go online
* converter\cwtool             our small tool for GTA's files, with its source (Program.cs)
* converter\python             Python 3.12 from python.org with numpy and Pillow, unchanged apart from left-out parts
* converter\texconv            Microsoft's texture converter (DirectXTex)


CREDITS
-------
* LucasArts and Krome Studios: Star Wars: The Force Unleashed. Rockstar Games: Grand Theft Auto V.
* Alexander Blade: Script Hook V. The OpenIV team: OpenIV.
* dexyfex: CodeWalker, with parts by Neodymium. It is not in this zip. Its package on nuget.org was made by Ancapo.
* Microsoft: DirectXTex. Python Software Foundation: Python. The numpy, Pillow and SharpDX authors.
  Their licences are in LICENSES.
* Made with Claude (Anthropic) as an AI coding assistant.

Free fan project. Not connected with or endorsed by Lucasfilm, Disney, LucasArts, Aspyr, Rockstar Games or Take-Two.
Star Wars is a trademark of Lucasfilm Ltd.
