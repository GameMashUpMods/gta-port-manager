#pragma once
// The link between a port mod and the shared menu in the game (PortMenu.asi of the Port Manager). STANDARD: every port includes this file, unchanged, in exactly one .cpp.
// It also keeps two ports from ever being on together, with or without the shared menu. All of it runs on GTA's script thread, so nothing needs a lock.
//
//   port::mine = {"myport", "My character", {208, 174, 56}};    once, before the first Tick
//   each frame, before the mod's own menu:
//     switch (port::Tick(on)) { case port::On: switch on; break; case port::Off: switch off; break; default: break; }    on: the player is not GTA's own character, or on the way there or back
//     port::Page(menuIsOpen, Show);                             opens and shuts the mod's own menu for the shared one
//   the mod's menu:  its switch (and a key for it) calls port::Want(true or false) and never switches by itself;
//                    F10 and LB + RB are its own only while port::Shared() is false;  Back on its first page calls port::Return() after shutting itself
//   while port::Quiet() a menu has the keys, the shared one or another mod's: a character who stands by for his own menu does it then too
//   a switch that was refused leaves its reason in port::mine.note (at most a line)
#include <windows.h>
#include <psapi.h>
#include <algorithm>
#include <vector>
namespace port {
enum Ask : long { Nothing, On, Off };
enum View : long { Shut, Open, Back };
struct Link {  // new fields only at the end: old and new versions meet in one game
    const char *id, *name; unsigned char colour[4];
    long on, ask, view, quiet;  // on: told by the mod. ask, quiet: told to it. view: its own page, set by both
    const char* note; long size = sizeof(Link);
};
inline Link mine;
inline const std::vector<Link*>& All() {  // every port in the game. Looked up again each second: a plugin can be loaded anew
    static std::vector<Link*> all; static ULONGLONG when; const ULONGLONG now = GetTickCount64(); if (when && now - when < 1000) return all; when = now; all.clear();
    HMODULE h[1024]; DWORD bytes = 0; if (!K32EnumProcessModules(GetCurrentProcess(), h, sizeof h, &bytes)) { when = 0; return all; }
    for (DWORD i = 0; i < (std::min<DWORD>)(bytes / sizeof *h, 1024); i++) if (auto f = reinterpret_cast<Link* (*)()>(GetProcAddress(h[i], "PortMenuLink"))) if (Link* l = f(); l && l->id && l->name && l->size >= long(sizeof(Link))) all.push_back(l);
    return all;
}
inline bool Shared() { return GetModuleHandleA("PortMenu.asi") != nullptr; }
inline bool Quiet() { return mine.quiet != 0; }
inline void Want(bool on) { if (on) for (Link* o : All()) if (o != &mine && o->ask == On) o->ask = Nothing; mine.ask = on ? On : Off; mine.note = ""; }  // the last choice counts
inline void Return() { if (Shared()) mine.view = Back; }
inline void Page(bool open, void (*show)(bool)) {
    if (!Shared()) return; static bool was; static int wait; const bool should = mine.view == Open;
    if (was && should && !open) mine.view = Shut;  // the mod shut its page itself
    else if (should && !open) { if (++wait < 4) return; show(true); }  // a moment later, so that the key that chose this mod does not press its first row too
    else if (!should && open) show(false);
    was = mine.view == Open; wait = 0;
}
inline Ask Tick(bool on) {
    static ULONGLONG since, told, clear; const ULONGLONG now = GetTickCount64(); mine.on = on; const long ask = mine.ask;
    if (ask != On) since = 0; if (ask == Nothing || (ask == On) == on) { mine.ask = Nothing; return Nothing; }
    if (ask == Off) { mine.ask = Nothing; return Off; }  // if he cannot leave now he stays on, and whoever waits for it asks again
    if (!since) since = now, told = clear = 0;
    bool other = false; for (Link* o : All()) if (o != &mine && o->on) { other = true; if (!told || now - told > 1000) o->ask = Off; }
    if (other) { mine.note = "One moment: the other character leaves first"; if (!told || now - told > 1000) told = now; clear = 0; if (now - since > 30000) mine.ask = Nothing, mine.note = "The other character could not leave. Try again on open ground"; return Nothing; }
    if (told) { if (!clear) clear = now; if (now - clear < 500) return Nothing; }  // GTA's own player stands there again, with all that is his
    mine.ask = Nothing; mine.on = 1; mine.note = ""; return On;  // on from here: switching on can take many frames, and nobody else may begin meanwhile
}
}
extern "C" __declspec(dllexport) port::Link* PortMenuLink() { return &port::mine; }
