BATMAN: ARKHAM KNIGHT MADNESS for GTA V (Story Mode)                                       version @VERSION@
==========================================================================================================

Play as Batman or one of seven others in GTA V Story Mode, with the fights, the grapnel, the glide, the gadgets,
the Batmobile, the HUD and the sounds of Batman: Arkham Knight. The others: Red Hood, Nightwing, Robin, Catwoman,
Harley Quinn, Batgirl and Azrael.

THIS DOWNLOAD CONTAINS NO GAME FILES. Everything is built on your PC from YOUR OWN copy of Batman: Arkham Knight.
You need legitimate copies of both games.


INSTALL
-------
This port is installed with the Port Manager: https://github.com/GameMashUpMods/gta-port-manager
1. Keep this zip as it is, in any folder you like. Do not unzip it.
2. Start the Port Manager. It shows what is still missing and where to get it.
3. Click "Choose the zip" and pick this file. Then click "Install". This took 30 minutes on the PC
   it was made on. A slower one needs longer. "Stop" is safe.
4. Click "Put in the game", then start GTA V in Story Mode with BattlEye off (Rockstar's own
   option for story mode: -nobattleye).
5. The menu of all ports opens by itself when the story has loaded. Choose Batman, then switch the character on.
   F10 opens it later.

To take Batman out again: "Take out of the game" or "Uninstall" in the Port Manager.
Several ports can be in the game together, from Port Manager 0.9 on. F10 then lists them all: choose one, switch it on
in its own page, and the one that was on goes off first. Only one can be on at a time.


WITHOUT THE PORT MANAGER (by hand, for people who know OpenIV)
------------------------------------------------------------
1. Unzip this zip. Open codewalker.core.1.0.3.nupkg like a zip and take lib\netstandard2.0\CodeWalker.Core.dll out.
2. Open a Command Prompt in the folder "converter" and type these lines, with your own folders. About 30 minutes:
     set PORT_STEP=build
     set PORT_GAME=C:\Program Files (x86)\Steam\steamapps\common\Batman Arkham Knight
     set PORT_GTA=C:\Program Files\Epic Games\GTAV
     set PORT_CODEWALKER=C:\Mods\CodeWalker.Core.dll
     set PORT_OUT=C:\Mods\Batman files
     convert.cmd
3. Copy into your GTA V folder: everything in PORT_OUT, AKMash.asi from "gta" and PortMenu.asi from "menu".
4. In OpenIV copy update\update.rpf into the "mods" folder (if it is not there yet) and edit that copy, never GTA's own:
     common\data\dlclist.xml       add the line  <Item>dlcpacks:/akmash/</Item>
     common\data\gameconfig.xml    raise these, if they are lower:  MetaDataStore 3600, MaxExtraPedModelInfos 560
Several ports by hand work the same way. PortMenu.asi is the same file in each of them, so it is there once. F10 finds
every port in your GTA V folder by itself and lists it. Leave PortMenu.asi there as long as one port is in the game.
They need version 1.1.0 or newer. Do not mix both ways: take out by hand what you put in by hand before you use the
Port Manager.


NEW IN 1.2.0
------------
* Outfits: the menu has a row "Outfit" for each character, with a picture of every outfit beside it. Batman has 24,
  among them Bruce Wayne and, just for fun, the Joker with all of Batman's moves. Robin, Nightwing, Red Hood, Catwoman
  and Harley Quinn have theirs too. "Apply outfit" changes clothes in a quick scene.
* Batmobile skins: a row "Batmobile" with a picture of each. The car drives and fights the same with every skin.
* Capes blow about less when he stands. Menu, "Cape wind": Off, Light or Original.
* "Never wanted" also takes the stars away that are there already.
* Every move goes exactly the way of the original's own animation, on both sides of a fight: strikes, counters,
  takedowns and beatdowns.
* Line launcher: the line runs through the top of the launcher in Batman's hand from the shot to the end.
* Gadgets thrown at once show the right model in the hand. Each gadget works by the original's own numbers.
* Capes: both sides fold in at a wall, clean edges, the original's cape states for more moves.
* Gliding into a wall: feet on the wall, kick off, or glide on along it.
* The grapnel and the climb find narrow ledges and get stuck less often.
* Batmobile Remote in the gadget wheel: calls the car.
* Controller: the vibration was mostly missing and is there now.


REQUIREMENTS
------------
* Your own copy of Batman: Arkham Knight (PC) with the season pass (the Premium Edition has it): Red Hood, Batgirl
  and Harley Quinn come from it. Built and tested with the Steam version, in English.
* GTA V Legacy. GTA V Enhanced is NOT supported.
* Script Hook V with its dinput8.dll: dev-c.com/gtav/scripthookv
* OpenIV with "OpenIV.asi" installed (Tools > ASI Manager): openiv.com
* CodeWalker.Core 1.0.3, a library by dexyfex: the Port Manager has the link to it on nuget.org.
* Windows 10/11 64-bit, 16 GB of memory, about 45 GB of free space while it installs. About 5 GB stay in use.


CONTROLS (the buttons of Arkham Knight; keys can be changed in the menu, page "Controls")
----------------------------------------------------------------------------------------
                          Keyboard + mouse                              Controller
Menu                      F10                                           LB and RB held
Run                       Space held                                    A held
Evade                     Space twice                                   A twice
Glide, in a fall          Space held (Batman, Robin, Batgirl, Azrael)   A held
Dive in the glide         Left Ctrl held                                RT held
Crouch                    Left Ctrl held, or Caps Lock on and off       RT held
Grapnel                   F                                             RB
Launch on the grapnel     Space twice                                   A twice
Kick off a wall           Space again as his feet touch it              A again
Glide on along a wall     keep Space held                               keep A held
Detective Mode            X                                             D-pad up
Zoom                      Z                                             right stick pressed

Strike                    left mouse                                    X
Counter, at the marks     right mouse                                   Y
Stun                      Q or middle mouse                             B
Beatdown                  stun, then strike again and again             the same
Combo takedown            Alt + 1, or right mouse and Q together        Y and B together
Weapon destroy            Alt + 2, or both mouse buttons together       X and Y together
Group move                Alt + 3                                       A, then B
Strike a man on the floor Left Ctrl held and left mouse                 RT held and X
Silent takedown           right mouse, when the prompt shows            Y
Fear Multi-Takedown       Left Ctrl held and left mouse, when offered   RT held and X

Gadgets                   1 to 0, or the mouse wheel; G held: wheel     D-pad down held: wheel
Aim, use                  right mouse held, left mouse                  LT held, RT
Throw at once             the same number again                         LT tapped, LT + X, Y or B

Batmobile (Batman only)
Call it, get in, get out  E                                             LB
Gas, brake, steer         W, S, A, D                                    RT, X, left stick
Afterburner               left mouse held                               Y
Power slide               Space held                                    X with the gas on
Side swipe                F                                             A
Eject into the glide      F twice                                       A twice
Battle mode               right mouse held                              LT held

Another character: menu, row "Character", then Enter on "Apply character".
Other clothes: menu, row "Outfit", then Enter on "Apply outfit". Another Batmobile: menu, row "Batmobile".


GOOD TO KNOW
------------
* Story Mode only. Never go into GTA Online with it: press "Take out of the game" in the Port Manager first.
* Switch the character off in the menu before you save the story, or before you switch between Michael, Franklin and
  Trevor.
* After a GTA update, Script Hook V stops working until its author updates it. Wait for that update.
* Your Arkham Knight folder is only read. GTA's own files are never changed.
* Red Hood, Nightwing, Catwoman and Harley Quinn cannot glide, as in the original.
* The controller has not been played with a real one yet.
* Your choices are kept in GTA V\AKMash.ini.
* Bug reports: please attach GTA V\AKMash.log and %LOCALAPPDATA%\Port Manager\log.txt.


WHAT IS IN THIS ZIP
-------------------
* gta\AKMash.asi               the mod itself
* converter\convert.py, tools  the converters, as plain text you can read. They never go online
* converter\lists              which clip of the game is used for what: names and numbers only
* converter\cwtool             our small tool for GTA's files, with its source (Program.cs)
* converter\python             Python 3.12 from python.org with numpy and Pillow, unchanged apart from left-out parts
* converter\umodel             UE Viewer by Konstantin Nosov, reads your Arkham Knight files
* converter\texconv            Microsoft's texture converter (DirectXTex)
* converter\sndfile            libsndfile, reads and writes sound files


CREDITS
-------
* Rocksteady Studios and Warner Bros. Games: Batman: Arkham Knight. Rockstar Games: Grand Theft Auto V.
* Alexander Blade: Script Hook V. The OpenIV team: OpenIV.
* dexyfex: CodeWalker, with parts by Neodymium. It is not in this zip. Its package on nuget.org was made by Ancapo.
* Konstantin Nosov: UE Viewer. Erik de Castro Lopo and the libsndfile authors: libsndfile. Microsoft: DirectXTex.
  Python Software Foundation: Python. The numpy, Pillow, SDL and SharpDX authors. Their licences are in LICENSES.
* Made with Claude (Anthropic) as an AI coding assistant.

Free fan project. Not connected with or endorsed by Warner Bros., DC, Rocksteady Studios, Rockstar Games or Take-Two.
Batman and all related characters are trademarks of DC.
