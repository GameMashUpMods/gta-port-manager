# How a port's zip must look

A plain `.zip` (not 7z or rar), with this at the top, not inside another folder:

```
port.json          which port this is
gta\               files that go into the GTA folder as they are, laid out like the GTA folder
converter\         makes the other files from the player's own copy of the other game
README.txt, LICENSES\, source ...    allowed, not installed
```

`port.json`:

```json
{ "id": "akmash", "version": "0.1", "converter": "convert.cmd" }
```

- `id` is the one in the manager's `ports.json`. `version` is numbers with dots, so that a newer one is recognised.
- `converter` is the name of an `.exe` or `.cmd` directly in `converter\`. Leave it out if there is nothing to convert.

## Rules

- What ends up in `gta\` and what the converter makes must be on the port's `files` or `settings` list in `ports.json`. One file too many and nothing
  is installed. Every entry of `files` must have at least one file, or the package counts as not complete.
- Never put files of any game into the zip, nor Script Hook V, OpenIV or `CodeWalker.Core.dll`.
- Nothing in the zip goes online. What the converter needs is in the zip, or the player gets it before.
- Never put in an `update.rpf`, a `dlclist.xml` or a `gameconfig.xml`. The manager makes those changes, from `pack` and `limits` in `ports.json`.
- No packed .exe (PyInstaller and the like): virus scanners often take them for something bad.

## The menu in the game

All ports share one menu: F10, or LB and RB held, lists them. Every port must be in it.

- Copy `menu/port_menu.h` into the port's source unchanged and include it in one `.cpp`. Its beginning says what to call. Never write another way to open a menu or to switch a character on.
- Its switch only asks (`port::Want`). `port::Tick` says when the port may really come on: after every other one has gone off. Going off must give the player back their GTA character, weapons, clothes and health.
- A port without it still works, but the manager never puts it into the game beside another one.
- The zip has `menu/PortMenu.asi` in it and says in its README how to install by hand. The list works without the Port Manager too: it finds every port in the GTA folder by itself.
- Hooks: another port may have hooked the same function of GTA. Accept a function that begins with a jump and chain to it, as `builder.h` in the Batman port does.
- `limits` are measured with all other ports in the game, not alone. The manager uses the highest of each.
- Before a release: `menu\build.cmd test`, then in the game every switch between this port and each other one, in both directions, in a fight, in a vehicle and after dying.

## The film and the photos

They belong to the manager, not to the port's zip: `media\<id>\film.mp4` and `media\<id>\1.jpg`, `2.jpg` ... The same for every port:

- The film: 10 different moves, 3 seconds each, 30 seconds in all. No sound, no text, no map or bars of the game in the picture. 960 x 540, about 5 MB.
- 6 photos, 960 x 540. Their names are `shots` in `ports.json`, in the same order. The first one is also the small picture in lists.

## The download

`zip` in the port's entry of `ports.json` is the address of its zip in our releases on GitHub, `sha` the SHA-256 of that very file. "Download the mod" takes nothing else. A new version of a
port: change `version`, `zip` and `sha` together, after the release is public. Without them the program only opens the page. `bin\Tests.exe links` downloads and checks them all.

## The converter

It gets everything through environment variables, and is started in its own folder, without a window.

| `PORT_STEP` | When | What it must do |
|---|---|---|
| `build` | at every install and update | read the other game in `PORT_GAME` (and GTA in `PORT_GTA` if needed), write the finished files to `PORT_OUT`, laid out like the GTA folder |
| `open` | only if `mods\update\update.rpf` is missing or encrypted | `PORT_FILE` is a copy of `update.rpf`. Make it an unencrypted archive in which `common/data/dlclist.xml` and `common/data/gameconfig.xml` are not encrypted either. Change nothing else |

In both steps `PORT_CODEWALKER` is the player's own `CodeWalker.Core.dll`, version 1.0.3. `packages/cwtool` uses it.

- **Never write to `PORT_GTA` or `PORT_GAME`.** Temporary files go to the temp folder or its own folder.
- End with 0 if all went well, with another number if not. The last line it prints is then shown to the player, so make it a plain sentence.
- Every line it prints is shown in the window while it works (UTF-8). Print one now and then. A line like `[3/12] Building the model` also moves the Install button to that part of the way.
- Never wait for a key. It can be stopped at any time.

For `open` there is `cwtool open <PORT_GTA> <PORT_FILE>`. The manager checks the result and installs nothing if it cannot read it.

`packages/vadertfu` is a finished example: `make.py` makes the zip, `convert.py` is the converter.
