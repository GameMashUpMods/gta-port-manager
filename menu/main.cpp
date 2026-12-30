// PortMenu.asi: the one menu of all port mods. F10, or LB and RB held, lists every port in the game; choosing one opens that mod's own page. It switches nothing itself (port_menu.h).
#include <algorithm>
#include <cstdio>
#include <cstring>
#include "natives.h"
#include "main.h"
#include "port_menu.h"
#define WAIT scriptWait

enum Key { Toggle, Up, Down, Ok, Leave, Keys }; static volatile LONG keys[Keys];
static void OnKey(DWORD vk, WORD, BYTE, BOOL, BOOL, BOOL before, BOOL up) { static const DWORD of[Keys] = {VK_F10, VK_UP, VK_DOWN, VK_RETURN, VK_BACK}; if (!up && !before) for (int i = 0; i < Keys; i++) if (of[i] == vk) InterlockedExchange(&keys[i], 1); }

static float slide; static bool open; static int row;
static void Text(float x, float y, float size, int bright, const char* s, int side = 1) {  // side: 1 left, 0 middle, 2 right
    HUD::SET_TEXT_FONT(4); HUD::SET_TEXT_SCALE(0, size); HUD::SET_TEXT_COLOUR(bright, bright, bright, int(255 * slide)); HUD::SET_TEXT_JUSTIFICATION(side); HUD::SET_TEXT_WRAP(0, side == 2 ? x : 1);
    HUD::BEGIN_TEXT_COMMAND_DISPLAY_TEXT("STRING"); HUD::ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME(s); HUD::END_TEXT_COMMAND_DISPLAY_TEXT(side == 2 ? 0 : x, y, 0);
}
static void Box(float x, float y, float w, float h, const unsigned char* c, float a) { GRAPHICS::DRAW_RECT(x + w / 2, y + h / 2, w, h, c[0], c[1], c[2], int(a * slide), FALSE); }

static void Tick() {
    const float dt = std::min(MISC::GET_FRAME_TIME(), .1f); bool k[Keys]; for (int i = 0; i < Keys; i++) k[i] = InterlockedExchange(&keys[i], 0) != 0;
    if (!PAD::IS_USING_KEYBOARD_AND_MOUSE(2)) {
        static float held; const bool both = PAD::IS_DISABLED_CONTROL_PRESSED(2, 205) && PAD::IS_DISABLED_CONTROL_PRESSED(2, 206); const float was = held; held = both ? held + dt : 0; k[Toggle] |= was < .5f && held >= .5f;
        static const int of[Keys] = {0, 188, 187, 201, 202}; if (open) for (int i = Up; i < Keys; i++) k[i] |= PAD::IS_DISABLED_CONTROL_JUST_PRESSED(2, of[i]) != 0;
    }
    auto all = port::All(); std::sort(all.begin(), all.end(), [](port::Link* a, port::Link* b) { return _stricmp(a->name, b->name) < 0; }); const int n = int(all.size()); const bool online = NETWORK::NETWORK_IS_SESSION_STARTED();
    static DWORD ready; static bool greeted;  // it shows itself once, when the story has loaded and the player is in control
    if (!greeted) { const Player pl = PLAYER::PLAYER_ID(); if (DLC::GET_IS_LOADING_SCREEN_ACTIVE() || !PLAYER::IS_PLAYER_CONTROL_ON(pl) || !PLAYER::IS_PLAYER_PLAYING(pl)) ready = 0; else if (!ready) ready = GetTickCount(); else if (GetTickCount() - ready > 4000) { greeted = true; if (n) open = true; } }
    bool page = false, back = false; for (auto* l : all) { page |= l->view == port::Open; if (l->view == port::Back) l->view = port::Shut, back = true; }
    if (k[Toggle]) { greeted = true; if (open || page) { open = false; for (auto* l : all) l->view = port::Shut; } else open = true, row = 0; }
    else if (back) open = true, k[Leave] = k[Ok] = false;  // the same press must not count here too
    if (online || !n) open = false; row = n ? std::min(row, n - 1) : 0;
    if (open) { if (k[Up]) row = (row + n - 1) % n; if (k[Down]) row = (row + 1) % n; if (k[Ok]) all[row]->view = port::Open, open = false; else if (k[Leave]) open = false; }
    for (auto* l : all) l->quiet = open || page;
    slide = std::clamp(slide + (open ? dt : -dt) / .18f, 0.f, 1.f); if (slide <= 0 || !n) return;
    if (open) for (int c : {27, 19, 20, 21, 22, 23, 37, 44, 45, 140, 141, 142, 143, 199, 200}) PAD::DISABLE_CONTROL_ACTION(0, c, TRUE);  // the phone and the buttons a controller shares with this menu
    static const unsigned char dark[] = {9, 11, 14}, black[] = {0, 0, 0}, white[] = {225, 229, 235};
    const float w = .235f, x = .98f - w + .05f * (1 - slide) * (1 - slide), y = .05f, in = x + .012f, right = x + w - .012f, step = .042f, top = y + .078f, h = .078f + step * n + .044f;
    Box(x, y, w, h, dark, 218); Box(x, y, w, .066f, black, 150); Box(x, y + .066f, w, .002f, white, 255); Text(x + w / 2, y + .010f, .86f, 245, "PORT MODS", 0);
    const char* note = "Choose one to switch it on and set it up";
    for (int i = 0; i < n; i++) {
        const port::Link& l = *all[i]; const float ty = top + step * i; const bool at = i == row; if (at) Box(x, ty, w, step, l.colour, 60); Box(x, ty, at ? .0024f : .0012f, step, l.colour, 255);
        Text(in, ty + .0065f, .44f, at ? 255 : 185, l.name); Text(right, ty + .0085f, .38f, l.on ? 255 : at ? 190 : 120, l.ask == port::On || (l.on && l.ask == port::Off) ? "Switching" : l.on ? "On" : "Off", 2);
        if (l.on) note = "Switching another one on puts this one away first";
    }
    Text(in, y + h - .036f, .32f, 160, note);
}
static void Main() { for (;; WAIT(0)) Tick(); }
BOOL APIENTRY DllMain(HMODULE h, DWORD reason, LPVOID) {
    if (reason == DLL_PROCESS_ATTACH) { DisableThreadLibraryCalls(h); scriptRegister(h, Main); keyboardHandlerRegister(OnKey); }
    if (reason == DLL_PROCESS_DETACH) { scriptUnregister(h); keyboardHandlerUnregister(OnKey); }
    return TRUE;
}
